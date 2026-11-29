using System;
using System.Collections.Generic;

namespace ProtogenSuitHud;

/// <summary>
/// A small shape painter for the baked art: filled polygons, strokes and discs into a one-bit picture several times
/// finer than the mask it becomes, then averaged down (and blurred, for a glow). Coordinates are panel units.
/// </summary>
public sealed class Raster
{
    private readonly int w, h, ss;
    private readonly float scale;      // fine pixels per unit
    private readonly byte[] bits;
    private readonly List<float> hits = new List<float>();

    /// <summary>A picture of unitsW x unitsH units, perUnit mask pixels a unit, ss x ss samples a mask pixel.</summary>
    public Raster(float unitsW, float unitsH, int perUnit, int ss = 3)
    {
        this.ss = ss;
        scale = perUnit * ss;
        w = (int)Math.Ceiling(unitsW * scale); h = (int)Math.Ceiling(unitsH * scale);
        bits = new byte[w * h];
    }

    public int Width => w / ss;
    public int Height => h / ss;

    /// <summary>Fills a polygon (points as x0, y0, x1, y1, ...).</summary>
    public Raster Fill(params float[] p)
    {
        int n = p.Length / 2;
        if (n < 3) return this;
        float minY = float.MaxValue, maxY = float.MinValue;
        for (int i = 0; i < n; i++) { minY = Math.Min(minY, p[i * 2 + 1]); maxY = Math.Max(maxY, p[i * 2 + 1]); }
        int y0 = Math.Max(0, (int)Math.Floor(minY * scale)), y1 = Math.Min(h - 1, (int)Math.Ceiling(maxY * scale));
        for (int y = y0; y <= y1; y++)
        {
            float sy = (y + 0.5f) / scale;
            hits.Clear();
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                float ay = p[i * 2 + 1], by = p[j * 2 + 1];
                if ((ay <= sy && by > sy) || (by <= sy && ay > sy))
                    hits.Add((p[i * 2] + (sy - ay) / (by - ay) * (p[j * 2] - p[i * 2])) * scale);
            }
            hits.Sort();
            for (int k = 0; k + 1 < hits.Count; k += 2)
            {
                int xa = Math.Max(0, (int)Math.Ceiling(hits[k] - 0.5f)), xb = Math.Min(w - 1, (int)Math.Floor(hits[k + 1] - 0.5f));
                for (int x = xa; x <= xb; x++) bits[y * w + x] = 1;
            }
        }
        return this;
    }

    public Raster Rect(float x0, float y0, float x1, float y1) => Fill(x0, y0, x1, y0, x1, y1, x0, y1);

    public Raster Disc(float cx, float cy, float r) => Fill(Arc(cx, cy, r, 0, 360, Math.Max(12, (int)(r * 4))));

    public Raster Line(float x0, float y0, float x1, float y1, float width)
    {
        float dx = x1 - x0, dy = y1 - y0, len = (float)Math.Sqrt(dx * dx + dy * dy);
        if (len < 1e-4f) return this;
        float nx = -dy / len * width / 2, ny = dx / len * width / 2;
        return Fill(x0 + nx, y0 + ny, x1 + nx, y1 + ny, x1 - nx, y1 - ny, x0 - nx, y0 - ny);
    }

    /// <summary>The outline of a closed polygon, with round joints.</summary>
    public Raster Stroke(float width, params float[] p)
    {
        int n = p.Length / 2;
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            Line(p[i * 2], p[i * 2 + 1], p[j * 2], p[j * 2 + 1], width);
            Disc(p[i * 2], p[i * 2 + 1], width / 2);
        }
        return this;
    }

    /// <summary>Points along an arc, in degrees clockwise from 3 o'clock (y down).</summary>
    public static float[] Arc(float cx, float cy, float r, float from, float to, int steps)
    {
        var p = new float[(steps + 1) * 2];
        for (int i = 0; i <= steps; i++)
        {
            double a = (from + (to - from) * i / steps) * Math.PI / 180;
            p[i * 2] = cx + r * (float)Math.Cos(a); p[i * 2 + 1] = cy + r * (float)Math.Sin(a);
        }
        return p;
    }

    /// <summary>A rectangle with cut corners.</summary>
    public static float[] Cham(float x0, float y0, float x1, float y1, float c) =>
        new[] { x0 + c, y0, x1 - c, y0, x1, y0 + c, x1, y1 - c, x1 - c, y1, x0 + c, y1, x0, y1 - c, x0, y0 + c };

    /// <summary>A rectangle with round corners.</summary>
    public static float[] Round(float x0, float y0, float x1, float y1, float r)
    {
        var p = new List<float>();
        p.AddRange(Arc(x1 - r, y0 + r, r, 270, 360, 8)); p.AddRange(Arc(x1 - r, y1 - r, r, 0, 90, 8));
        p.AddRange(Arc(x0 + r, y1 - r, r, 90, 180, 8)); p.AddRange(Arc(x0 + r, y0 + r, r, 180, 270, 8));
        return p.ToArray();
    }

    /// <summary>The mask: each pixel the share of its samples that are set (0 to 255).</summary>
    public byte[] Mask()
    {
        int mw = Width, mh = Height;
        var a = new byte[mw * mh];
        for (int y = 0; y < mh; y++)
            for (int x = 0; x < mw; x++)
            {
                int sum = 0;
                for (int sy = 0; sy < ss; sy++)
                {
                    int row = (y * ss + sy) * w + x * ss;
                    for (int sx = 0; sx < ss; sx++) sum += bits[row + sx];
                }
                a[y * mw + x] = (byte)(sum * 255 / (ss * ss));
            }
        return a;
    }

    /// <summary>A soft copy of a mask: three box blurs of the radius (close to a Gaussian).</summary>
    public static byte[] Blur(byte[] src, int w, int h, int radius)
    {
        var a = new float[src.Length]; var b = new float[src.Length];
        for (int i = 0; i < src.Length; i++) a[i] = src[i];
        float div = radius * 2 + 1;
        for (int pass = 0; pass < 3; pass++)
        {
            for (int y = 0; y < h; y++)
            {
                float sum = 0;
                for (int x = -radius; x <= radius; x++) sum += x >= 0 && x < w ? a[y * w + x] : 0;
                for (int x = 0; x < w; x++)
                {
                    b[y * w + x] = sum / div;
                    int add = x + radius + 1, sub = x - radius;
                    if (add < w) sum += a[y * w + add];
                    if (sub >= 0) sum -= a[y * w + sub];
                }
            }
            for (int x = 0; x < w; x++)
            {
                float sum = 0;
                for (int y = -radius; y <= radius; y++) sum += y >= 0 && y < h ? b[y * w + x] : 0;
                for (int y = 0; y < h; y++)
                {
                    a[y * w + x] = sum / div;
                    int add = y + radius + 1, sub = y - radius;
                    if (add < h) sum += b[add * w + x];
                    if (sub >= 0) sum -= b[sub * w + x];
                }
            }
        }
        var o = new byte[src.Length];
        for (int i = 0; i < o.Length; i++) o[i] = (byte)Math.Max(0, Math.Min(255, a[i]));
        return o;
    }
}
