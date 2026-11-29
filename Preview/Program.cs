using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;

namespace ProtogenSuitHud;

/// <summary>The panel drawn with GDI+ (the game's font is replaced by Bahnschrift, as in the mock-up).</summary>
internal sealed class GdiCanvas : IHudCanvas
{
    private readonly Graphics g;
    private readonly string art;
    private readonly Dictionary<string, Image> images = new Dictionary<string, Image>();
    private readonly Stack<GraphicsState> clips = new Stack<GraphicsState>();
    private readonly StringFormat format = (StringFormat)StringFormat.GenericTypographic.Clone();

    public GdiCanvas(Graphics graphics, string artFolder)
    {
        g = graphics; art = artFolder;
        g.SmoothingMode = SmoothingMode.None;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.InterpolationMode = InterpolationMode.HighQualityBilinear;
    }

    private static Color C(Col c) => Color.FromArgb(c.A, c.R, c.G, c.B);

    public void Rect(float x, float y, float w, float h, Col c)
    {
        if (w <= 0 || h <= 0) return;
        using (var b = new SolidBrush(C(c))) g.FillRectangle(b, x, y, w, h);
    }

    private Font F(float px) => new Font("Bahnschrift", Math.Max(1, px * 0.74f), GraphicsUnit.Pixel);

    public void Text(string text, float x, float cy, float px, Col c, Align align)
    {
        using (var f = F(px))
        using (var b = new SolidBrush(C(c)))
        {
            var size = g.MeasureString(text, f, 9999, format);
            if (align != Align.Left) x -= align == Align.Center ? size.Width / 2 : size.Width;
            g.DrawString(text, f, b, x, cy - size.Height / 2, format);
        }
    }

    public float TextWidth(string text, float px) { using (var f = F(px)) return g.MeasureString(text, f, 9999, format).Width; }

    public void Image(string name, float x, float y, float w, float h, Col tint)
    {
        if (!images.TryGetValue(name, out var img)) images[name] = img = System.Drawing.Image.FromFile(Path.Combine(art, SuitArt.FileName(name)));
        using (var attr = new ImageAttributes())
        {
            attr.SetColorMatrix(new ColorMatrix { Matrix00 = tint.R / 255f, Matrix11 = tint.G / 255f, Matrix22 = tint.B / 255f, Matrix33 = tint.A / 255f, Matrix44 = 1 });
            g.DrawImage(img, new[] { new PointF(x, y), new PointF(x + w, y), new PointF(x, y + h) }, new RectangleF(0, 0, img.Width, img.Height), GraphicsUnit.Pixel, attr);
        }
    }

    public void PushClip(float x, float y, float w, float h) { clips.Push(g.Save()); g.SetClip(new RectangleF(x, y, w, h), CombineMode.Intersect); }
    public void PopClip() { if (clips.Count > 0) g.Restore(clips.Pop()); }
}

internal static class Program
{
    /// <summary>Usage: SuitHudPreview [output folder] [backdrop picture]. Writes one PNG per case.</summary>
    private static int Main(string[] args)
    {
        string outDir = args.Length > 0 ? args[0] : "preview-out";
        string backdrop = args.Length > 1 ? args[1] : null;
        Directory.CreateDirectory(outDir);
        string art = Path.Combine(outDir, "art");
        SuitArt.Write(art);

        var low = new SuitState
        {
            Oxygen = 0.03f, Fuel = 0.89f, Power = 0.26f, Health = 0.72f, Water = true, Helmet = true, Jetpack = true, Dampeners = true,
            Lights = true, KeyHelmet = "J", KeyJetpack = "X", KeyDampers = "Z", KeyAntenna = "O", KeyLights = "L", Speed = 42, Gravity = 0.38f, GravX = 0.35f, GravY = 0.94f, GravFill = 0.62f, AntennaRange = 200, Broadcasting = true, MoveY = 1, Food = 0.6f, Radiation = 0.1f,
        };
        var ok = new SuitState
        {
            Oxygen = 0.94f, Fuel = 0.61f, Power = 0.83f, Health = 1f, Water = true, Helmet = true, Lights = false, Speed = 3, Gravity = 1f,
            EnvOxygen = 0, Magboots = true, AntennaRange = 0, TempValue = 0.1f, Temp = "FREEZE",
        };

        // the panel alone, at the mock-up's size, with and without its background
        foreach (bool back in new[] { true, false })
            foreach (var kv in new[] { new KeyValuePair<string, SuitState>("low", low), new KeyValuePair<string, SuitState>("ok", ok) })
                Save(Path.Combine(outDir, "panel-" + kv.Key + (back ? "-background" : "-transparent") + ".png"), 600, 300, backdrop, (c, w, h) =>
                    SuitPanel.Draw(c, 20, 20, 1, kv.Value, 0, back, 1, 0), art, back ? Color.Black : Color.FromArgb(70, 80, 95));

        // the red style: with and without its plate, fine and critical
        foreach (bool back in new[] { true, false })
            foreach (var kv in new[] { new KeyValuePair<string, SuitState>("low", low), new KeyValuePair<string, SuitState>("ok", ok) })
                Save(Path.Combine(outDir, "red-" + kv.Key + (back ? "-background" : "-transparent") + ".png"), 640, 320, backdrop, (c, w, h) =>
                    RedPanel.Draw(c, 20, 20, 1, kv.Value, back, 1, 0), art, back ? Color.Black : Color.FromArgb(70, 80, 95));
        Save(Path.Combine(outDir, "red-screen-transparent.png"), 1920, 1080, backdrop, (c, w, h) =>
        {
            float k = h / 1000f;
            RedPanel.Draw(c, w * 0.985f - RedPanel.W * k, h * 0.965f - RedPanel.H * k, k, ok, false, 1, 0);
        }, art, Color.FromArgb(14, 18, 24));

        // the systems style: fine and critical, every tab, and in the corner of a screen
        foreach (var kv in new[] { new KeyValuePair<string, SuitState>("low", low), new KeyValuePair<string, SuitState>("ok", ok) })
            Save(Path.Combine(outDir, "deck-" + kv.Key + "-background.png"), 488, 320, backdrop, (c, w, h) =>
                DeckPanel.Draw(c, 20, 20, 1, kv.Value, 0, true, 1, 0), art, Color.Black);
        Save(Path.Combine(outDir, "deck-tabs.png"), 1396, 600, null, (c, w, h) =>
        {
            for (int t = 0; t < 5; t++) DeckPanel.Draw(c, 10 + t % 3 * 462, 10 + t / 3 * 295, 1, t == 3 ? ok : low, t, true, 1, 0);
            DeckPanel.Draw(c, 10 + 2 * 462, 305, 1, ok, 0, false, 1, 0);
        }, art, Color.FromArgb(40, 46, 54));
        Save(Path.Combine(outDir, "deck-screen.png"), 1920, 1080, backdrop, (c, w, h) =>
        {
            float k = h / 1000f;
            DeckPanel.Draw(c, w * 0.985f - DeckPanel.W * k, h * 0.965f - DeckPanel.H * k, k, low, 0, true, 1, 0);
        }, art, Color.FromArgb(14, 18, 24));

        // the gauge style: fine and critical, every tab, without its plate
        foreach (var kv in new[] { new KeyValuePair<string, SuitState>("low", low), new KeyValuePair<string, SuitState>("ok", ok) })
            Save(Path.Combine(outDir, "gauge-" + kv.Key + "-background.png"), 488, 320, backdrop, (c, w, h) =>
                GaugePanel.Draw(c, 20, 20, 1, kv.Value, 0, true, 1, 0), art, Color.Black);
        Save(Path.Combine(outDir, "gauge-large.png"), 936, 600, backdrop, (c, w, h) =>
            GaugePanel.Draw(c, 20, 20, 2, low, 0, true, 1, 0), art, Color.Black);
        Save(Path.Combine(outDir, "gauge-tabs.png"), 1396, 600, null, (c, w, h) =>
        {
            for (int t = 0; t < 5; t++) GaugePanel.Draw(c, 10 + t % 3 * 462, 10 + t / 3 * 295, 1, t == 3 ? ok : low, t, true, 1, 0);
            GaugePanel.Draw(c, 10 + 2 * 462, 305, 1, ok, 0, false, 1, 0);
        }, art, Color.FromArgb(40, 46, 54));

        // the reticle style: fine and critical, every tab, without its plate
        foreach (var kv in new[] { new KeyValuePair<string, SuitState>("low", low), new KeyValuePair<string, SuitState>("ok", ok) })
            Save(Path.Combine(outDir, "reticle-" + kv.Key + "-background.png"), 488, 320, backdrop, (c, w, h) =>
                ReticlePanel.Draw(c, 20, 20, 1, kv.Value, 0, true, 1, 0), art, Color.Black);
        Save(Path.Combine(outDir, "reticle-large.png"), 936, 600, backdrop, (c, w, h) =>
            ReticlePanel.Draw(c, 20, 20, 2, low, 0, true, 1, 0), art, Color.Black);
        Save(Path.Combine(outDir, "reticle-tabs.png"), 1396, 600, null, (c, w, h) =>
        {
            for (int t = 0; t < 5; t++) ReticlePanel.Draw(c, 10 + t % 3 * 462, 10 + t / 3 * 295, 1, t == 3 ? ok : low, t, true, 1, 0);
            ReticlePanel.Draw(c, 10 + 2 * 462, 305, 1, ok, 0, false, 1, 0);
        }, art, Color.FromArgb(40, 46, 54));

        // the strip style: fine and critical, every tab, without its plate
        foreach (var kv in new[] { new KeyValuePair<string, SuitState>("low", low), new KeyValuePair<string, SuitState>("ok", ok) })
            Save(Path.Combine(outDir, "strip-" + kv.Key + "-background.png"), 488, 194, backdrop, (c, w, h) =>
                StripPanel.Draw(c, 20, 20, 1, kv.Value, 0, true, 1, 0), art, Color.Black);
        Save(Path.Combine(outDir, "strip-large.png"), 936, 348, backdrop, (c, w, h) =>
            StripPanel.Draw(c, 20, 20, 2, low, 0, true, 1, 0), art, Color.Black);
        Save(Path.Combine(outDir, "strip-tabs.png"), 934, 500, null, (c, w, h) =>
        {
            for (int t = 0; t < 5; t++) StripPanel.Draw(c, 10 + t % 2 * 462, 10 + t / 2 * 162, 1, t == 3 ? ok : low, t, true, 1, 0);
            StripPanel.Draw(c, 10 + 462, 10 + 2 * 162, 1, ok, 0, false, 1, 0);
        }, art, Color.FromArgb(40, 46, 54));

        // every tab, stacked
        Save(Path.Combine(outDir, "tabs.png"), 1160, 840, null, (c, w, h) =>
        {
            for (int t = 0; t < 5; t++) SuitPanel.Draw(c, 10 + t % 2 * 580, 10 + t / 2 * 275, 1, t == 3 ? ok : low, t, true, 1, 0);
            SuitPanel.Draw(c, 590, 560, 1, low, 0, true, 1, 0.5);
        }, art, Color.Black);

        // in the corner of a 1920 x 1080 screen, both versions
        foreach (bool back in new[] { true, false })
            Save(Path.Combine(outDir, "screen-" + (back ? "background" : "transparent") + ".png"), 1920, 1080, backdrop, (c, w, h) =>
            {
                float k = h / 1000f;
                SuitPanel.Draw(c, w * 0.985f - SuitPanel.W * k, h * 0.965f - SuitPanel.H * k, k, low, 0, back, 1, 0);
            }, art, Color.FromArgb(14, 18, 24));
        Console.WriteLine("ok: " + Path.GetFullPath(outDir));
        return 0;
    }

    private static void Save(string file, int w, int h, string backdrop, Action<GdiCanvas, int, int> draw, string art, Color clear)
    {
        using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(clear);
            if (backdrop != null && File.Exists(backdrop))
                using (var img = Image.FromFile(backdrop)) g.DrawImage(img, 0, 0, w, h);
            draw(new GdiCanvas(g, art), w, h);
            bmp.Save(file, ImageFormat.Png);
        }
    }
}
