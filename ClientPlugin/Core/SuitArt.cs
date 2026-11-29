using System;
using System.IO;
using System.IO.Compression;

namespace ProtogenSuitHud;

/// <summary>
/// The panel's pictures, made in code as white masks (tinted when drawn): the state icons and a few frames of
/// static for the bars. Written as PNG files the first time, where the game can read them as textures.
/// </summary>
public static class SuitArt
{
    /// <summary>Bump when the art changes, so new files are written.</summary>
    private const string Version = "2";
    public const int IconSize = 96, NoiseW = 256, NoiseH = 32, NoiseFrames = 3;
    public static readonly string[] IconNames = { "dot", "person", "chat", "signal", "helmet", "jetpack", "dampers", "boots", "air", "gravity", "lamp", "med" };

    public static string Noise(int frame) => "noise" + frame;
    public static string FileName(string name) => "SuitHud_" + name + Version + ".png";

    /// <summary>Writes any missing picture into the folder.</summary>
    public static void Write(string folder)
    {
        Directory.CreateDirectory(folder);
        foreach (var n in IconNames) Put(folder, n, () => Png(IconSize, IconSize, Icon(n)));
        for (int i = 0; i < NoiseFrames; i++) { int f = i; Put(folder, Noise(f), () => Png(NoiseW, NoiseH, NoiseMask(f))); }
        for (int i = 0; i < GaugePanel.Segments; i++) { int seg = i; Put(folder, GaugePanel.SegmentName(seg), () => Png(GaugePanel.SegPx, GaugePanel.SegPx, GaugePanel.Segment(seg))); }
        foreach (var n in ReticlePanel.ArtNames()) { string pic = n; Put(folder, pic, () => { var m = ReticlePanel.Art(pic, out int px); return Png(px, px, m); }); }
        foreach (var n in RedPanel.Layers) Put(folder, n, () => { RedPanel.Size(n, out int w, out int h); return Png(w, h, RedPanel.Layer(n)); });
    }

    private static void Put(string folder, string name, Func<byte[]> make)
    {
        string file = Path.Combine(folder, FileName(name));
        if (!File.Exists(file)) File.WriteAllBytes(file, make());
    }

    // ---- icons: shapes in the mock-up's units (the picture spans -16..16), 4x4 samples a pixel

    public static byte[] Icon(string name)
    {
        var drawn = Drawn(name);
        if (drawn != null) return drawn;
        var a = new byte[IconSize * IconSize];
        const int ss = 4;
        float step = 32f / IconSize;
        for (int py = 0; py < IconSize; py++)
            for (int px = 0; px < IconSize; px++)
            {
                int hit = 0;
                for (int sy = 0; sy < ss; sy++)
                    for (int sx = 0; sx < ss; sx++)
                        if (Inside(name, -16 + (px + (sx + 0.5f) / ss) * step, -16 + (py + (sy + 0.5f) / ss) * step)) hit++;
                a[py * IconSize + px] = (byte)(hit * 255 / (ss * ss));
            }
        return a;
    }

    /// <summary>The icons painted as shapes (the picture spans 0..32): helmet, jetpack, the dampeners sign, boots, air and gravity.</summary>
    private static byte[] Drawn(string name)
    {
        var r = new Raster(32, 32, IconSize / 32, 4);
        switch (name)
        {
            case "helmet":
            {
                // a suit helmet from the front: the dome, the visor in it, the neck ring
                var dome = new System.Collections.Generic.List<float>(Raster.Arc(16, 15, 10.5f, 180, 360, 24));
                dome.AddRange(new[] { 26.5f, 20, 23.5f, 23, 8.5f, 23, 5.5f, 20 });
                r.Stroke(2.2f, dome.ToArray());
                r.Fill(Raster.Round(9.5f, 11, 22.5f, 19, 3.5f));
                r.Fill(Raster.Round(7, 25, 25, 28, 1.2f));
                break;
            }
            case "jetpack":
                // the pack, a tank on each side, two nozzles and their flames
                r.Stroke(2.2f, Raster.Round(10.5f, 4.5f, 21.5f, 18.5f, 3));
                r.Rect(13.5f, 8, 18.5f, 10).Rect(13.5f, 12.5f, 18.5f, 14.5f);
                r.Fill(Raster.Round(4.5f, 7, 8, 18.5f, 1.6f)).Fill(Raster.Round(24, 7, 27.5f, 18.5f, 1.6f));
                r.Fill(11.2f, 20.5f, 15, 20.5f, 16, 24, 10.2f, 24).Fill(17, 20.5f, 20.8f, 20.5f, 21.8f, 24, 16, 24);
                r.Fill(10.8f, 25.5f, 15.4f, 25.5f, 13.1f, 31).Fill(16.6f, 25.5f, 21.2f, 25.5f, 18.9f, 31);
                break;
            case "dampers":
                // the game's dampeners sign: a triangle with an exclamation mark
                r.Stroke(2.4f, 16, 4.5f, 28.5f, 26.5f, 3.5f, 26.5f);
                r.Fill(14.7f, 11.5f, 17.3f, 11.5f, 16.8f, 19.5f, 15.2f, 19.5f).Disc(16, 22.6f, 1.5f);
                break;
            case "boots":
                // a magnetic boot from the side, on its sole plate
                r.Stroke(2.2f, 11, 4.5f, 18, 4.5f, 18, 14.5f, 25.5f, 18, 27.5f, 22.5f, 11, 22.5f);
                r.Rect(8, 25, 29.5f, 28.5f);
                break;
            case "air":
            {
                // O2: the ring, and a small 2 at its foot
                r.Stroke(2.4f, Raster.Arc(12.5f, 14.5f, 7.5f, 0, 360, 32));
                var top = Raster.Arc(26, 20.5f, 3, 190, 380, 10);
                for (int i = 0; i + 3 < top.Length; i += 2) r.Line(top[i], top[i + 1], top[i + 2], top[i + 3], 1.8f);
                r.Line(top[top.Length - 2], top[top.Length - 1], 22.8f, 28, 1.8f).Line(22.8f, 28, 29.6f, 28, 1.8f);
                break;
            }
            case "gravity":
                // an arrow down onto the ground
                r.Line(16, 4, 16, 16, 3.2f).Fill(9, 14.5f, 23, 14.5f, 16, 23.5f).Rect(5, 26, 27, 29);
                break;
            case "lamp":
                // a flashlight from the side: grip, flared head, three beams
                r.Fill(Raster.Round(3, 13, 15, 19.5f, 1.5f)).Rect(6, 11.6f, 10, 13.2f);
                r.Fill(14.5f, 13, 20.5f, 9.5f, 20.5f, 23, 14.5f, 19.5f);
                r.Line(23.5f, 16.25f, 30, 16.25f, 2).Line(23, 11.5f, 28.8f, 7.6f, 2).Line(23, 21, 28.8f, 24.9f, 2);
                break;
            case "med":
                // a medical cross
                r.Rect(12, 4.5f, 20, 27.5f).Rect(4.5f, 12, 27.5f, 20);
                break;
            default: return null;
        }
        return r.Mask();
    }

    private static bool Inside(string name, float u, float v)
    {
        switch (name)
        {
            case "down": return Tri(u, v, -7, -4, 7, -4, 0, 6);
            case "up": return Tri(u, v, -7, 4, 7, 4, 0, -6);
            case "right": return Tri(u, v, -4, -7, -4, 7, 6, 0);
            case "left": return Tri(u, v, 4, -7, 4, 7, -6, 0);
            case "dot": return u * u + v * v <= 64;
            case "person":
                return u * u + (v + 5) * (v + 5) <= 16
                    || (v >= 0 && v <= 7 && u * u / 64f + (v - 7) * (v - 7) / 49f <= 1);
            case "return":
                return Seg(u, v, 6, -7, 6, 3) <= 1.5f || Seg(u, v, 6, 3, -6, 3) <= 1.5f || Tri(u, v, -8, 3, -3, -1, -3, 7);
            case "chat":
                return RoundRect(u, v, -8, -7, 8, 4, 2) || Tri(u, v, -2, 4, 3, 4, -3, 9);
            case "signal":
            {
                float du = u + 8, dv = v - 6;
                if (du < 0 || dv > 0) return false;
                float r = (float)Math.Sqrt(du * du + dv * dv);
                return (r >= 2 && r <= 4) || (r >= 6 && r <= 8) || (r >= 10 && r <= 12);
            }
            case "reload":
            {
                float r = (float)Math.Sqrt(u * u + v * v);
                if (r < 5 || r > 8) return false;
                double ang = Math.Atan2(v, u) * 180 / Math.PI;
                if (ang < 0) ang += 360;
                return ang < 240 || ang > 300;   // open at the top
            }
        }
        return false;
    }

    private static bool Tri(float px, float py, float ax, float ay, float bx, float by, float cx, float cy)
    {
        float d1 = (px - bx) * (ay - by) - (ax - bx) * (py - by);
        float d2 = (px - cx) * (by - cy) - (bx - cx) * (py - cy);
        float d3 = (px - ax) * (cy - ay) - (cx - ax) * (py - ay);
        bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
        return !(neg && pos);
    }

    private static float Seg(float px, float py, float ax, float ay, float bx, float by)
    {
        float dx = bx - ax, dy = by - ay, t = ((px - ax) * dx + (py - ay) * dy) / (dx * dx + dy * dy);
        t = Math.Max(0, Math.Min(1, t));
        float qx = ax + t * dx - px, qy = ay + t * dy - py;
        return (float)Math.Sqrt(qx * qx + qy * qy);
    }

    private static bool RoundRect(float u, float v, float x0, float y0, float x1, float y1, float r)
    {
        if (u < x0 || u > x1 || v < y0 || v > y1) return false;
        float cx = Math.Max(x0 + r, Math.Min(x1 - r, u)), cy = Math.Max(y0 + r, Math.Min(y1 - r, v));
        return (u - cx) * (u - cx) + (v - cy) * (v - cy) <= r * r;
    }

    // ---- bar static: fine grain, every other row brighter (the mock-up's scan lines)

    public static byte[] NoiseMask(int frame)
    {
        var rnd = new Random(5 + frame * 977);
        var a = new byte[NoiseW * NoiseH];
        for (int y = 0; y < NoiseH; y++)
            for (int x = 0; x < NoiseW; x++)
            {
                double g = rnd.NextDouble();
                int v = rnd.NextDouble() < 0.85 ? 40 + (int)(g * 150) : 0;
                if (y % 2 == 1) v = v * 2 / 3;
                a[y * NoiseW + x] = (byte)v;
            }
        return a;
    }

    // ---- PNG (8-bit grey + alpha: white, with the mask as alpha)

    public static byte[] Png(int w, int h, byte[] alpha)
    {
        var raw = new byte[(w * 2 + 1) * h];
        for (int y = 0; y < h; y++)
        {
            int row = y * (w * 2 + 1);
            for (int x = 0; x < w; x++) { raw[row + 1 + x * 2] = 255; raw[row + 2 + x * 2] = alpha[y * w + x]; }
        }
        using (var ms = new MemoryStream())
        {
            ms.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, 0, 8);
            var ihdr = new byte[13];
            BE(ihdr, 0, w); BE(ihdr, 4, h); ihdr[8] = 8; ihdr[9] = 4;
            Chunk(ms, "IHDR", ihdr);
            Chunk(ms, "IDAT", Zlib(raw));
            Chunk(ms, "IEND", new byte[0]);
            return ms.ToArray();
        }
    }

    private static void BE(byte[] b, int at, int v) { b[at] = (byte)(v >> 24); b[at + 1] = (byte)(v >> 16); b[at + 2] = (byte)(v >> 8); b[at + 3] = (byte)v; }

    private static byte[] Zlib(byte[] data)
    {
        using (var ms = new MemoryStream())
        {
            ms.WriteByte(0x78); ms.WriteByte(0x9C);
            using (var d = new DeflateStream(ms, CompressionLevel.Optimal, true)) d.Write(data, 0, data.Length);
            uint a = 1, b = 0;
            foreach (var x in data) { a = (a + x) % 65521; b = (b + a) % 65521; }
            var ad = new byte[4]; BE(ad, 0, (int)((b << 16) | a));
            ms.Write(ad, 0, 4);
            return ms.ToArray();
        }
    }

    private static void Chunk(Stream s, string type, byte[] data)
    {
        var len = new byte[4]; BE(len, 0, data.Length); s.Write(len, 0, 4);
        var t = System.Text.Encoding.ASCII.GetBytes(type); s.Write(t, 0, 4); s.Write(data, 0, data.Length);
        uint c = Crc(Crc(0xFFFFFFFF, t), data) ^ 0xFFFFFFFF;
        var cb = new byte[4]; BE(cb, 0, (int)c); s.Write(cb, 0, 4);
    }

    private static uint[] crcTable;
    private static uint Crc(uint c, byte[] data)
    {
        if (crcTable == null)
        {
            var tb = new uint[256];
            for (uint n = 0; n < 256; n++) { uint x = n; for (int k = 0; k < 8; k++) x = (x & 1) != 0 ? 0xEDB88320 ^ (x >> 1) : x >> 1; tb[n] = x; }
            crcTable = tb;
        }
        foreach (var b in data) c = crcTable[(c ^ b) & 0xFF] ^ (c >> 8);
        return c;
    }
}
