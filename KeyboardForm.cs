using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace OnScreenKeyboard;

// Active = latched modifier, Special = function keys (Esc, Tab, Shift…); *Text = their label colours; DarkTitle = dark title bar.
record Theme(Color Window, Color Key, Color KeyHover, Color KeyDown, Color Border, Color Text, Color Active, Color ActiveText,
    Color Special, Color SpecialText, bool DarkTitle)
{
    static Color C(int rgb) => Color.FromArgb(rgb >> 16, (rgb >> 8) & 0xFF, rgb & 0xFF);
    public static readonly Theme Dark = new(C(0x1E1E1E), C(0x2D2D30), C(0x3E3E42), C(0x55555A), C(0x45454A), C(0xF0F0F0), C(0x0078D4), Color.White, C(0x2D2D30), C(0xF0F0F0), true);
    public static readonly Theme Light = new(C(0xF3F3F3), C(0xFFFFFF), C(0xE5F1FB), C(0xCCE4F7), C(0xC8C8C8), C(0x1B1B1B), C(0x0078D4), Color.White, C(0xFFFFFF), C(0x1B1B1B), false);
    public static readonly Theme Contrast = new(Color.Black, Color.Black, C(0x333300), C(0x666600), Color.Yellow, Color.Yellow, Color.Yellow, Color.Black, Color.Black, Color.Yellow, true);

    // Hex colours from a Coolors URL ("https://coolors.co/264653-2a9d8f-...") or any text containing 6-digit hex codes.
    public static List<Color> ParsePalette(string text) =>
        System.Text.RegularExpressions.Regex.Matches(text, @"(?<![0-9A-Fa-f])[0-9A-Fa-f]{6}(?![0-9A-Fa-f])")
            .Select(m => C(Convert.ToInt32(m.Value, 16))).ToList();

    // Darkest colour = background, lightest = text, most saturated of the rest = latched-key highlight;
    // keys are a tint of the background. Text falls back to black/white when it would be hard to read.
    public static Theme FromPalette(List<Color> p)
    {
        var byLum = p.OrderBy(Lum).ToList();
        Color window = byLum[0], lightest = byLum[^1];
        var middle = byLum.Skip(1).SkipLast(1).ToList();
        Color active = (middle.Count > 0 ? middle : byLum).OrderByDescending(c => c.GetSaturation()).First();
        Color key = Blend(window, lightest, 0.15);
        Color text = ContrastRatio(lightest, key) >= 4.5 ? lightest : Readable(key);
        Color special = Blend(key, active, 0.45); // shows the palette's accent on Esc/Tab/Shift… all the time
        Color specialText = ContrastRatio(text, special) >= 4.5 ? text : Readable(special);
        var t = new Theme(window, key, Blend(key, text, 0.12), Blend(key, text, 0.25), Blend(key, text, 0.3), text, active, Readable(active),
            special, specialText, Lum(window) < 0.2);
        Debug.Assert(ContrastRatio(t.Text, t.Key) >= 4.5, "key text not readable"); // black or white always reaches 4.5 on any colour
        return t;
    }

    static Color Blend(Color a, Color b, double t) =>
        Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));

    static Color Readable(Color bg) => ContrastRatio(Color.White, bg) >= ContrastRatio(Color.Black, bg) ? Color.White : Color.Black;

    // WCAG relative luminance and contrast ratio.
    static double Lum(Color c)
    {
        static double Ch(int v) { double s = v / 255.0; return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4); }
        return 0.2126 * Ch(c.R) + 0.7152 * Ch(c.G) + 0.0722 * Ch(c.B);
    }

    static double ContrastRatio(Color a, Color b)
    {
        double la = Lum(a), lb = Lum(b);
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }
}

// Clicking must never take focus away from the window the user is typing into.
class KeyButton : Button
{
    public KeyButton()
    {
        SetStyle(ControlStyles.Selectable, false); // otherwise WinForms calls SetFocus, which activates our window
        TabStop = false;
        UseMnemonic = false; // otherwise "&" is eaten as an accelerator prefix
        FlatStyle = FlatStyle.Flat; // the system button style ignores BackColor, so themed keys need Flat
    }
}

enum Mod { None, Shift, Ctrl, Alt, Win }

// W is the width in key units; Vk == 0 with an empty label is a blank gap.
record K(string Label, ushort Vk, double W = 1, string? Shifted = null, bool Ext = false, Mod Mod = Mod.None);

public class KeyboardForm : Form
{
    const int WS_EX_NOACTIVATE = 0x08000000, WS_EX_TOPMOST = 0x8;
    const int WM_MOUSEACTIVATE = 0x21, MA_NOACTIVATE = 3;

    // Default key size and gap in 96-DPI units; LogicalToDeviceUnits scales them to the monitor.
    const int U = 40, Gap = 4;

    static K E(string l, ushort vk, double w = 1) => new(l, vk, w, Ext: true); // extended keys: arrows, nav, right mods
    static K S(string l, string s, ushort vk) => new(l, vk, Shifted: s);
    static K M(string l, Mod m, double w, bool ext = false) => new(l, ModVk(m), w, Ext: ext, Mod: m);
    static IEnumerable<K> Letters(string s) => s.Select(c => new K(c.ToString().ToLower(), c, Shifted: c.ToString()));
    static IEnumerable<K> Fn(int from, int to) => Enumerable.Range(from, to - from + 1).Select(i => new K($"F{i}", (ushort)(0x6F + i)));

    // 96-key layout plus Ins/Home/End: 19 + 18 + 18 + 16 + 17 + 11 = 99.
    // No gaps in the top row: Ins/Del sit at the end of the main block, Home..PgDn line up over the numpad.
    static readonly K[][] Rows =
    {
        new[] { new K("Esc", 0x1B) }.Concat(Fn(1, 12))
            .Concat(new[] { E("Ins", 0x2D), E("Del", 0x2E), E("Home", 0x24), E("End", 0x23), E("PgUp", 0x21), E("PgDn", 0x22) }).ToArray(),

        new[] { S("`", "~", 0xC0), S("1", "!", 0x31), S("2", "@", 0x32), S("3", "#", 0x33), S("4", "$", 0x34), S("5", "%", 0x35),
            S("6", "^", 0x36), S("7", "&", 0x37), S("8", "*", 0x38), S("9", "(", 0x39), S("0", ")", 0x30), S("-", "_", 0xBD),
            S("=", "+", 0xBB), new K("Back", 0x08, 2),
            new K("Num", 0x90), E("/", 0x6F), new K("*", 0x6A), new K("-", 0x6D) },

        new[] { new K("Tab", 0x09, 1.5) }.Concat(Letters("QWERTYUIOP"))
            .Concat(new[] { S("[", "{", 0xDB), S("]", "}", 0xDD), new K("\\", 0xDC, 1.5, "|"),
                new K("7", 0x67), new K("8", 0x68), new K("9", 0x69), new K("+", 0x6B) }).ToArray(),

        new[] { new K("Caps", 0x14, 1.75) }.Concat(Letters("ASDFGHJKL"))
            .Concat(new[] { S(";", ":", 0xBA), S("'", "\"", 0xDE), new K("Enter", 0x0D, 2.25),
                new K("4", 0x64), new K("5", 0x65), new K("6", 0x66) }).ToArray(),

        new[] { M("Shift", Mod.Shift, 2.25) }.Concat(Letters("ZXCVBNM"))
            .Concat(new[] { S(",", "<", 0xBC), S(".", ">", 0xBE), S("/", "?", 0xBF), M("Shift", Mod.Shift, 1.75), E("↑", 0x26),
                new K("1", 0x61), new K("2", 0x62), new K("3", 0x63), E("Ent", 0x0D) }).ToArray(),

        new[] { M("Ctrl", Mod.Ctrl, 1.25), M("Win", Mod.Win, 1.25, true), M("Alt", Mod.Alt, 1.25), new K("Space", 0x20, 7.25),
            M("Alt", Mod.Alt, 1, true), M("Ctrl", Mod.Ctrl, 1, true), E("←", 0x25), E("↓", 0x28), E("→", 0x27),
            new K("0", 0x60), new K(".", 0x6E) },
    };

    readonly HashSet<Mod> mods = new();
    readonly List<(KeyButton Button, K Key, double X, int Row)> keys = new(); // X and Row in key units
    readonly double widthUnits;

    // Standard (Dachen) Bopomofo layout, keyed by VK. Labels only: the Windows Bopomofo IME turns the keystrokes into 注音.
    static readonly Dictionary<ushort, string> Zhuyin = new()
    {
        [0x31] = "ㄅ", [0x32] = "ㄉ", [0x33] = "ˇ", [0x34] = "ˋ", [0x35] = "ㄓ", [0x36] = "ˊ", [0x37] = "˙", [0x38] = "ㄚ", [0x39] = "ㄞ", [0x30] = "ㄢ", [0xBD] = "ㄦ",
        ['Q'] = "ㄆ", ['W'] = "ㄊ", ['E'] = "ㄍ", ['R'] = "ㄐ", ['T'] = "ㄔ", ['Y'] = "ㄗ", ['U'] = "ㄧ", ['I'] = "ㄛ", ['O'] = "ㄟ", ['P'] = "ㄣ",
        ['A'] = "ㄇ", ['S'] = "ㄋ", ['D'] = "ㄎ", ['F'] = "ㄑ", ['G'] = "ㄕ", ['H'] = "ㄘ", ['J'] = "ㄨ", ['K'] = "ㄜ", ['L'] = "ㄠ", [0xBA] = "ㄤ",
        ['Z'] = "ㄈ", ['X'] = "ㄌ", ['C'] = "ㄏ", ['V'] = "ㄒ", ['B'] = "ㄖ", ['N'] = "ㄙ", ['M'] = "ㄩ", [0xBC] = "ㄝ", [0xBE] = "ㄡ", [0xBF] = "ㄥ",
    };

    static ushort ModVk(Mod m) => m switch { Mod.Shift => 0x10, Mod.Ctrl => 0x11, Mod.Alt => 0x12, Mod.Win => 0x5B, _ => 0 };

    public KeyboardForm()
    {
        // Keys are laid out by hand from ClientSize (see LayoutKeys), so WinForms auto-scaling stays off.
        AutoScaleMode = AutoScaleMode.None;
        Text = "螢幕鍵盤";
        FormBorderStyle = FormBorderStyle.Sizable; // keeps the minimize button, which hides to the tray
        MaximizeBox = false;
        ShowInTaskbar = false; // lives in the system tray instead
        StartPosition = FormStartPosition.Manual;
        Location = new Point(100, 100);
        TopMost = true;

        for (int r = 0; r < Rows.Length; r++)
        {
            double xu = 0;
            foreach (var k in Rows[r])
            {
                if (k.Vk != 0) AddKey(k, xu, r);
                xu += k.W;
            }
            widthUnits = Math.Max(widthUnits, xu);
        }
        Debug.Assert(keys.Count == 99, $"layout has {keys.Count} keys, expected 99");

        SetDpiSizes();
        ClientSize = LogicalToDeviceUnits(new Size((int)(widthUnits * (U + Gap)) + Gap, Rows.Length * (U + Gap) + Gap));
        UpdateLabels();

        var menu = new ContextMenuStrip();
        menu.Items.Add("顯示/隱藏", null, (_, _) => ToggleVisible());
        var themeMenu = new ToolStripMenuItem("配色");
        foreach (var (name, label) in ThemeNames)
        {
            if (name == "coolors:264653-2a9d8f-e9c46a-f4a261-e76f51") themeMenu.DropDownItems.Add(new ToolStripSeparator()); // presets below
            themeMenu.DropDownItems.Add(new ToolStripMenuItem(label, null, (_, _) => SetTheme(name)) { Tag = name });
        }
        themeMenu.DropDownItems.Add(new ToolStripSeparator());
        themeMenu.DropDownItems.Add(new ToolStripMenuItem("從 Coolors 匯入…", null, (_, _) => ImportCoolors()) { Tag = "import" });
        themeMenu.DropDownItems.Add("開啟 Coolors 產生器", null, (_, _) =>
            Process.Start(new ProcessStartInfo("https://coolors.co/generate") { UseShellExecute = true }));
        menu.Items.Add(themeMenu);
        var opacityMenu = new ToolStripMenuItem("透明度");
        foreach (int pct in new[] { 100, 90, 80, 70, 60, 50, 40, 30, 20, 10 }) // the hovered key stays opaque, so even 10% is usable
            opacityMenu.DropDownItems.Add(new ToolStripMenuItem($"{pct}%", null, (_, _) => SetOpacity(pct)) { Tag = pct });
        menu.Items.Add(opacityMenu);
        menu.Items.Add("結束", null, (_, _) => Close());
        menu.Opening += (_, _) =>
        {
            bool custom = !ThemeNames.Any(t => t.Name == themeName); // an imported palette
            foreach (var i in themeMenu.DropDownItems.OfType<ToolStripMenuItem>())
                i.Checked = i.Tag is string tag && (tag == themeName || (tag == "import" && custom));
            foreach (var i in opacityMenu.DropDownItems.OfType<ToolStripMenuItem>())
                i.Checked = (int)i.Tag! == (int)Math.Round(Opacity * 100);
        };
        ContextMenuStrip = menu; // right-click on the keyboard too, in case the tray icon is tucked away
        foreach (var (b, _, _, _) in keys) b.ContextMenuStrip = menu;

        themeName = LoadThemeName();
        Opacity = int.TryParse(ReadSetting(OpacityFile), out int saved) && saved is >= 10 and <= 100 ? saved / 100.0 : 1;
        ApplyTheme();
        SystemEvents.UserPreferenceChanged += OnSystemThemeChanged;
        Icon = LoadIcon(SystemInformation.IconSize);
        tray = new NotifyIcon { Icon = LoadIcon(SystemInformation.SmallIconSize), Text = Text, ContextMenuStrip = menu, Visible = true };
        tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) ToggleVisible(); };
    }

    readonly NotifyIcon tray;

    // Picks the frame matching the size, so the tray icon is drawn sharp instead of shrunk from 32px.
    static Icon LoadIcon(Size size)
    {
        using var s = typeof(KeyboardForm).Assembly.GetManifestResourceStream("keyboard.ico")!;
        return new Icon(s, size);
    }

    void ToggleVisible()
    {
        if (Visible && WindowState != FormWindowState.Minimized) { Hide(); return; }
        Show();
        WindowState = FormWindowState.Normal;
    }

    // Built-in themes, then popular Coolors palettes ("coolors:" + their hex codes, the same form an import is saved in).
    static readonly (string Name, string Label)[] ThemeNames =
    {
        ("dark", "深色"), ("light", "淺色"), ("contrast", "高對比"), ("system", "跟隨系統"),
        ("coolors:264653-2a9d8f-e9c46a-f4a261-e76f51", "海岸"),
        ("coolors:000000-14213d-fca311-e5e5e5-ffffff", "午夜橘"),
        ("coolors:606c38-283618-fefae0-dda15e-bc6c25", "森林"),
        ("coolors:003049-d62828-f77f00-fcbf49-eae2b7", "復古"),
        ("coolors:cdb4db-ffc8dd-ffafcc-bde0fe-a2d2ff", "粉彩"),
    };

    static bool IsValidTheme(string name) =>
        ThemeNames.Any(t => t.Name == name) || (name.StartsWith("coolors:") && Theme.ParsePalette(name).Count >= 3);

    void ImportCoolors()
    {
        string clip = Clipboard.ContainsText() ? Clipboard.GetText() : "";
        string input = Microsoft.VisualBasic.Interaction.InputBox(
            "貼上 Coolors 配色網址或色碼，例如：\nhttps://coolors.co/264653-2a9d8f-e9c46a-f4a261-e76f51\n\n（在 Coolors 按 Export → Copy URL）",
            "從 Coolors 匯入", Theme.ParsePalette(clip).Count >= 3 ? clip.Trim() : "");
        if (input.Length == 0) return; // cancelled
        var colors = Theme.ParsePalette(input);
        if (colors.Count < 3)
        {
            MessageBox.Show("找不到配色：至少需要 3 個 6 位數的色碼。", "從 Coolors 匯入", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        SetTheme("coolors:" + string.Join("-", colors.Select(c => $"{c.R:x2}{c.G:x2}{c.B:x2}")));
    }
    static readonly string SettingsDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "OnScreenKeyboard");
    static readonly string SettingsFile = Path.Combine(SettingsDir, "theme.txt");
    static readonly string OpacityFile = Path.Combine(SettingsDir, "opacity.txt");
    string themeName = "dark";
    Theme theme = Theme.Dark;

    static string LoadThemeName()
    {
        var s = ReadSetting(SettingsFile);
        return IsValidTheme(s) ? s : "dark";
    }

    void SetTheme(string name)
    {
        themeName = name;
        ApplyTheme();
        WriteSetting(SettingsFile, name);
    }

    void SetOpacity(int pct)
    {
        Opacity = pct / 100.0;
        RefreshHighlight();
        WriteSetting(OpacityFile, pct.ToString());
    }

    static string ReadSetting(string file)
    {
        try { return File.ReadAllText(file).Trim(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return ""; } // first run: no file yet
    }

    static void WriteSetting(string file, string value)
    {
        try
        {
            Directory.CreateDirectory(SettingsDir);
            File.WriteAllText(file, value);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine($"Could not save setting: {ex.Message}"); // the change still applies, it just won't be remembered
        }
    }

    // Windows keeps "apps use light theme" here; missing (older Windows) counts as light.
    static bool SystemUsesDark() =>
        Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) is 0;

    void OnSystemThemeChanged(object? sender, UserPreferenceChangedEventArgs e)
    {
        if (themeName == "system" && e.Category == UserPreferenceCategory.General) ApplyTheme();
    }

    void ApplyTheme()
    {
        theme = themeName switch
        {
            "light" => Theme.Light,
            "contrast" => Theme.Contrast,
            "system" => SystemUsesDark() ? Theme.Dark : Theme.Light,
            var n when n.StartsWith("coolors:") => Theme.FromPalette(Theme.ParsePalette(n)),
            _ => Theme.Dark,
        };
        BackColor = theme.Window;
        foreach (var (b, _, _, _) in keys)
        {
            b.FlatAppearance.BorderColor = theme.Border;
            b.FlatAppearance.MouseDownBackColor = theme.KeyDown;
        }
        UpdateLabels(); // sets the per-key colours that depend on modifier state
        if (IsHandleCreated) ApplyTitleBar();
    }

    void ApplyTitleBar()
    {
        int dark = theme.DarkTitle ? 1 : 0; // DWMWA_USE_IMMERSIVE_DARK_MODE (20): Windows 10 20H1+ / 11; ignored on older
        Native.DwmSetWindowAttribute(Handle, 20, ref dark, sizeof(int));
        // The title bar only repaints on its own when the window activates, which this window never does.
        Native.SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0004 | 0x0010 | 0x0020); // NOSIZE|NOMOVE|NOZORDER|NOACTIVATE|FRAMECHANGED
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        tray.Dispose(); // otherwise a dead icon lingers in the tray until hovered
        SystemEvents.UserPreferenceChanged -= OnSystemThemeChanged; // static event: would keep the form alive
        base.OnFormClosed(e);
    }

    void AddKey(K k, double x, int row)
    {
        var b = new KeyButton();
        b.Click += (_, _) => { if (k.Mod != Mod.None) ToggleMod(k.Mod); else Press(k); };
        b.MouseEnter += (_, _) => { hovered = b; RefreshHighlight(); };
        b.MouseLeave += (_, _) => { if (hovered == b) { hovered = null; highlight.Hide(); } };
        // Hover, press, label and theme changes all repaint the key; copy it again after each (not during: DrawToBitmap paints too).
        b.Paint += (_, _) => { if (b == hovered && !capturing) BeginInvoke(RefreshHighlight); };
        keys.Add((b, k, x, row));
        Controls.Add(b);
    }

    readonly KeyHighlight highlight = new();
    KeyButton? hovered;
    bool capturing;

    void RefreshHighlight()
    {
        if (hovered == null || Opacity >= 1 || !Visible || WindowState == FormWindowState.Minimized) { highlight.Hide(); return; }
        highlight.Owner ??= this; // an owned window always stays above its owner
        capturing = true;
        try { highlight.ShowOver(hovered); }
        finally { capturing = false; }
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (!Visible) highlight.Hide(); // hiding the owner does not hide owned windows
    }

    void SetDpiSizes() => MinimumSize = LogicalToDeviceUnits(new Size(500, 180)); // narrower than this and 1-unit labels wrap

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (WindowState == FormWindowState.Minimized) { Hide(); return; } // minimize goes to the tray
        LayoutKeys();
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        SetDpiSizes();
        Bounds = e.SuggestedRectangle; // AutoScaleMode.None means WinForms won't resize for us; Resize then relays the keys
    }

    const string FontName = "Microsoft JhengHei UI"; // has the 注音 glyphs
    const int RefSize = 100;
    static readonly Font RefFont = new(FontName, RefSize, GraphicsUnit.Pixel);
    static readonly int RefHeight1 = TextRenderer.MeasureText("Ag", RefFont).Height, RefHeight2 = TextRenderer.MeasureText("Ag\nㄅ", RefFont).Height;
    Dictionary<int, Font> fonts = new(); // by pixel size, shared between keys
    double[]? refWidths; // widest label line of each key at RefSize; font sizes scale from it

    // Like a printed keycap: Shift symbol on top, normal character (and 注音) below, e.g. "{" over "[", "!" over "1 ㄅ".
    // Letters skip the top line (their Shift is just uppercase). While Shift is on, only what it types is shown.
    static string KeyText(K k, bool shift)
    {
        if (shift && k.Shifted != null) return k.Shifted;
        string bottom = Zhuyin.TryGetValue(k.Vk, out var zy) ? (char.IsLetter(k.Label[0]) ? $"{k.Label}\n{zy}" : $"{k.Label} {zy}") : k.Label;
        return k.Shifted != null && !char.IsLetter(k.Label[0]) ? $"{k.Shifted}\n{bottom}" : bottom;
    }

    static IEnumerable<string> Lines(K k) => KeyText(k, false).Split('\n').Concat(KeyText(k, true).Split('\n'));

    // Stretch every key to fill the client area; the gap stays a fixed (DPI-scaled) size.
    void LayoutKeys()
    {
        if (keys.Count == 0 || ClientSize.Width <= 0) return; // Resize also fires during construction and on minimize
        int g = LogicalToDeviceUnits(Gap);
        double uw = (ClientSize.Width - g) / widthUnits, uh = (ClientSize.Height - g) / (double)Rows.Length;
        int Px(double v, double unit) => (int)Math.Round(v * unit);

        refWidths ??= keys.Select(t => Lines(t.Key).Max(s => (double)TextRenderer.MeasureText(s, RefFont).Width)).ToArray(); // with padding, as Button draws it

        int chrome = LogicalToDeviceUnits(8); // Button border + text inset

        SuspendLayout();
        var used = new Dictionary<int, Font>();
        for (int i = 0; i < keys.Count; i++)
        {
            var (b, k, x, row) = keys[i];
            int left = Px(x, uw) + g, top = Px(row, uh) + g;
            b.Bounds = new Rectangle(left, top, Math.Max(1, Px(x + k.W, uw) - left), Math.Max(1, Px(row + 1, uh) - top));

            // Each key gets the largest font that fits: its longest line inside the button border, its lines in the height.
            bool twoLines = KeyText(k, false).Contains('\n');
            double textWidth = (b.Width - chrome) * 0.9;
            double heightFit = (b.Height - chrome) * RefSize / (twoLines ? RefHeight2 : RefHeight1);
            int size = (int)Math.Max(6, Math.Min(Math.Min(textWidth * RefSize / refWidths[i], heightFit), b.Height * 0.4));
            b.Font = used.TryGetValue(size, out var f) ? f
                : used[size] = fonts.Remove(size, out f) ? f : new Font(FontName, size, GraphicsUnit.Pixel);
        }
        foreach (var f in fonts.Values) f.Dispose(); // sizes no key uses any more
        fonts = used;
        ResumeLayout();
    }

    void Press(K k)
    {
        // Held modifiers wrap the key: down in order, key, up in reverse.
        var held = mods.Select(m => Native.Key(ModVk(m), false, m == Mod.Win)).ToList();
        var inputs = held
            .Append(Native.Key(k.Vk, false, k.Ext))
            .Append(Native.Key(k.Vk, true, k.Ext))
            .Concat(mods.Reverse().Select(m => Native.Key(ModVk(m), true, m == Mod.Win)))
            .ToArray();
        Send(inputs);

        if (mods.Count > 0) { mods.Clear(); UpdateLabels(); } // one-shot modifiers, like a phone keyboard
    }

    static void Send(Native.INPUT[] inputs)
    {
        // Returns fewer than sent when blocked, e.g. by UIPI when the target runs as administrator.
        if (Native.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Native.INPUT>()) != inputs.Length)
            Debug.WriteLine($"SendInput failed: {Marshal.GetLastWin32Error()}");
    }

    long lastShiftClick;

    void ToggleMod(Mod m)
    {
        long now = Environment.TickCount64;
        if (m == Mod.Shift && now - lastShiftClick <= SystemInformation.DoubleClickTime)
        {
            // Double-click Shift = a lone Shift tap, which the IME uses to switch 中/英.
            mods.Remove(Mod.Shift);
            Send(new[] { Native.Key(0x10, false, false), Native.Key(0x10, true, false) });
            lastShiftClick = 0;
            UpdateLabels();
            return;
        }
        if (m == Mod.Shift) lastShiftClick = now;
        if (!mods.Remove(m)) mods.Add(m);
        UpdateLabels();
    }

    void UpdateLabels()
    {
        bool shift = mods.Contains(Mod.Shift);
        foreach (var (b, k, _, _) in keys)
        {
            b.Text = KeyText(k, shift);
            bool on = mods.Contains(k.Mod);
            bool special = k.Label.Length > 1 && k.Vk != 0x20; // named keys (Esc, F1, Shift…), not Space
            b.BackColor = on ? theme.Active : special ? theme.Special : theme.Key;
            b.ForeColor = on ? theme.ActiveText : special ? theme.SpecialText : theme.Text;
            b.FlatAppearance.MouseOverBackColor = on ? theme.Active : theme.KeyHover; // keep a latched key highlighted under the mouse
        }
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= WS_EX_NOACTIVATE | WS_EX_TOPMOST;
            return cp;
        }
    }

    protected override bool ShowWithoutActivation => true;

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyTitleBar();
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_MOUSEACTIVATE) { m.Result = MA_NOACTIVATE; return; }
        base.WndProc(ref m);
    }
}

// An opaque copy of the hovered key, laid over the see-through keyboard. Click-through, so the real key underneath still gets the mouse.
sealed class KeyHighlight : Form
{
    public KeyHighlight()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        BackgroundImageLayout = ImageLayout.None;
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x80000 | 0x20 | 0x08000000 | 0x80; // LAYERED + TRANSPARENT = click-through; NOACTIVATE; TOOLWINDOW
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Native.SetLayeredWindowAttributes(Handle, 0, 255, 2); // LWA_ALPHA 255: a layered window is invisible until this is set
    }

    public void ShowOver(Control c)
    {
        var bmp = new Bitmap(c.Width, c.Height);
        c.DrawToBitmap(bmp, new Rectangle(Point.Empty, c.Size));
        var old = BackgroundImage;
        BackgroundImage = bmp;
        old?.Dispose();
        Bounds = c.RectangleToScreen(c.ClientRectangle);
        if (!Visible) Show();
        Native.SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010); // HWND_TOPMOST, NOSIZE|NOMOVE|NOACTIVATE: the keyboard is topmost too
    }
}

static class Native
{
    const uint INPUT_KEYBOARD = 1, KEYEVENTF_EXTENDEDKEY = 0x1, KEYEVENTF_KEYUP = 0x2;

    static Native()
    {
        // The union must be as large as MOUSEINPUT, or SendInput rejects every call.
        Debug.Assert(Marshal.SizeOf<INPUT>() == (IntPtr.Size == 8 ? 40 : 28), "INPUT struct size is wrong");
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct INPUT { public uint type; public InputUnion u; }

    [StructLayout(LayoutKind.Explicit)]
    public struct InputUnion
    {
        [FieldOffset(0)] public MOUSEINPUT mi;
        [FieldOffset(0)] public KEYBDINPUT ki;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MOUSEINPUT { public int dx, dy; public uint mouseData, dwFlags, time; public IntPtr dwExtraInfo; }

    [StructLayout(LayoutKind.Sequential)]
    public struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public IntPtr dwExtraInfo; }

    public static INPUT Key(ushort vk, bool up, bool ext) => new()
    {
        type = INPUT_KEYBOARD,
        u = new InputUnion { ki = new KEYBDINPUT { wVk = vk, wScan = (ushort)MapVirtualKey(vk, 0), dwFlags = (up ? KEYEVENTF_KEYUP : 0) | (ext ? KEYEVENTF_EXTENDEDKEY : 0) } }
    };

    [DllImport("user32.dll", SetLastError = true)]
    public static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    // Real scan codes too: some IMEs and apps read the scan code, not the VK.
    [DllImport("user32.dll")]
    static extern uint MapVirtualKey(uint code, uint mapType);

    [DllImport("user32.dll")]
    public static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);

    [DllImport("dwmapi.dll")]
    public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    [DllImport("user32.dll")]
    public static extern bool SetLayeredWindowAttributes(IntPtr hwnd, uint key, byte alpha, uint flags);
}

