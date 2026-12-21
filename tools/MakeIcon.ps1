param([string]$Out)
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing @'
using System; using System.IO; using System.Drawing; using System.Drawing.Drawing2D; using System.Drawing.Imaging;
public static class IconMaker {
    // Designed on a 16x16 grid so the 16px icon lands on whole pixels; larger sizes scale it.
    static Bitmap Draw(int s) {
        var bmp = new Bitmap(s, s, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp)) {
            float u = s / 16f;
            g.SmoothingMode = s >= 24 ? SmoothingMode.AntiAlias : SmoothingMode.None;
            Fill(g, new SolidBrush(Color.FromArgb(0x45, 0x5A, 0x64)), 0, 2, 16, 12, u, 2.0f);   // body
            var key = Brushes.White;
            foreach (int y in new[] { 4, 7 })
                for (int x = 1; x <= 13; x += 3) Fill(g, key, x, y, 2, 2, u, 0.5f);       // two rows of 5 keys
            Fill(g, key, 4, 10, 8, 2, u, 0.5f);                                            // space bar
        }
        return bmp;
    }
    static void Fill(Graphics g, Brush b, float x, float y, float w, float h, float u, float r) {
        var rect = new RectangleF(x * u, y * u, w * u, h * u);
        float d = r * u * 2;
        if (u < 1.5f) { g.FillRectangle(b, rect); return; }  // too small for rounded corners
        using (var p = new GraphicsPath()) {
            p.AddArc(rect.X, rect.Y, d, d, 180, 90); p.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            p.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90); p.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            p.CloseFigure(); g.FillPath(b, p);
        }
    }
    // Sizes under 256 as classic 32bpp DIBs (every loader reads them), 256 as PNG (what Explorer expects).
    static byte[] Entry(Bitmap bmp) {
        var ms = new MemoryStream();
        if (bmp.Width == 256) { bmp.Save(ms, ImageFormat.Png); return ms.ToArray(); }
        int s = bmp.Width, maskRow = ((s + 31) / 32) * 4;
        var w = new BinaryWriter(ms);
        w.Write(40); w.Write(s); w.Write(s * 2); w.Write((short)1); w.Write((short)32);
        w.Write(0); w.Write(0); w.Write(0); w.Write(0); w.Write(0); w.Write(0);
        for (int y = s - 1; y >= 0; y--)                     // bottom-up BGRA
            for (int x = 0; x < s; x++) { var c = bmp.GetPixel(x, y); w.Write(c.B); w.Write(c.G); w.Write(c.R); w.Write(c.A); }
        w.Write(new byte[maskRow * s]);                      // AND mask unused with alpha
        return ms.ToArray();
    }
    public static void Save(string path, int[] sizes) {
        var images = new byte[sizes.Length][];
        for (int i = 0; i < sizes.Length; i++) using (var b = Draw(sizes[i])) images[i] = Entry(b);
        using (var w = new BinaryWriter(File.Create(path))) {
            w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
            int offset = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++) {
                w.Write((byte)(sizes[i] % 256)); w.Write((byte)(sizes[i] % 256)); w.Write((byte)0); w.Write((byte)0);
                w.Write((short)1); w.Write((short)32); w.Write(images[i].Length); w.Write(offset);
                offset += images[i].Length;
            }
            foreach (var img in images) w.Write(img);
        }
    }
}
'@
[IconMaker]::Save($Out, [int[]](16, 24, 32, 48, 64, 256))
# Self-check: every size loads back as the size asked for.
foreach ($s in 16, 32, 48) { $i = New-Object System.Drawing.Icon $Out, $s, $s; if ($i.Width -ne $s) { throw "size $s loaded as $($i.Width)" }; $i.Dispose() }
"ok: $Out ($((Get-Item $Out).Length) bytes)"
