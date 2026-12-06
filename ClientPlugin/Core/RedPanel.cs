using System;
using System.Globalization;

namespace ProtogenSuitHud;

/// <summary>
/// The second style, "Red drum" (the red wrist-panel mock-up, layout A): two wings with cut outer corners either side
/// of a tall round-fronted oxygen drum. Left wing: a plate with the gravity dial, propellant strip and an H2O / PWR
/// counter. Right wing: health bar, a notice strip with its line of text, the suit's state lamps and the gravity gauge.
/// Under the drum: the speed gauge.
/// The fixed line work is baked into masks, one per colour (Layer), and tinted when drawn; the readings are drawn live.
/// Units are the mock-up's (600 x 280). Game-free.
/// </summary>
public static class RedPanel
{
    public const float W = 600, H = 280;
    /// <summary>Mask pixels a unit.</summary>
    private const int PerUnit = 2;
    /// <summary>A level under Low is critical, under Limited it is low.</summary>
    public const float Low = 0.1f, Limited = 0.25f;

    public static readonly string[] Layers = { "red_plate", "red_glow", "red_fill", "red_dark", "red_dim", "red_line", "red_pale", "red_ink", "red_shade" };

    private static readonly Col Red = new Col(240, 42, 48), RedDim = new Col(120, 22, 28), RedFill = new Col(70, 12, 16), Dark = new Col(40, 8, 10);
    private static readonly Col Amber = new Col(255, 168, 60), AmberHi = new Col(255, 214, 140), Pale = new Col(238, 196, 188), PaleHi = new Col(255, 240, 235);
    private static readonly Col Ink = new Col(60, 8, 12), Line = new Col(150, 86, 78), Plate = new Col(14, 8, 9), White = new Col(255, 245, 230);
    // the state pips: fine, the two cold steps, and bad (amber is the step between)
    private static readonly Col Good = new Col(90, 225, 125), Cold = new Col(150, 215, 255), Freeze = new Col(70, 140, 255), Bad = new Col(255, 60, 60);
    private static readonly Col TabText = new Col(255, 228, 222), DigitBack = new Col(40, 16, 8);

    // the drum, the health bar and the counter (shared by the baked art and the live drawing)
    private const float DrumX0 = 234, DrumY0 = 38, DrumX1 = 366, DrumY1 = 232;
    private const float BarX0 = 408, BarY0 = 62, BarX1 = 506, BarY1 = 82;
    private static readonly float[] Left = { 70, 30, 214, 30, 214, 240, 96, 240, 28, 186, 28, 72 };
    private static readonly float[] EmblemPlate = { 80, 40, 204, 40, 204, 112, 40, 112, 40, 80 };

    // the two tick gauges: speed under the drum (full at SpeedFull m/s), gravity in the right wing (full at GravFull g)
    private const int Ticks = 15;
    private const float SpeedX = 258, SpeedStep = 6, GravX = 427, GravStep = 5, DialX = 130, DialY = 76, DialR = 11.2f;
    public const float SpeedFull = 100, GravFull = 1;

    private static float[] Mirror(float[] p)
    {
        var o = new float[p.Length];
        for (int i = 0; i < p.Length; i += 2) { o[i] = W - p[i]; o[i + 1] = p[i + 1]; }
        return o;
    }

    public static void Size(string layer, out int w, out int h)
    {
        if (layer == "red_shade") { w = (int)(DrumX1 - DrumX0) * PerUnit; h = (int)(DrumY1 - DrumY0) * PerUnit; }
        else { w = (int)W * PerUnit; h = (int)H * PerUnit; }
    }

    /// <summary>One baked layer as a mask (alpha 0 to 255).</summary>
    public static byte[] Layer(string name)
    {
        if (name == "red_shade") return Shade();
        var r = new Raster(W, H, PerUnit);
        float[] right = Mirror(Left), header = { 396, 40, 520, 40, 560, 80, 560, 96, 396, 96 };
        switch (name)
        {
            case "red_plate":
                r.Fill(62, 16, 228, 16, 228, 2, 372, 2, 372, 16, 538, 16, 586, 64, 586, 194, 510, 254, 372, 254, 372, 276, 228, 276, 228, 254, 90, 254, 14, 194, 14, 64);
                break;
            case "red_fill":
                r.Fill(Left).Fill(right).Fill(Raster.Round(DrumX0 - 8, DrumY0 - 8, DrumX1 + 8, DrumY1 + 8, 11));
                break;
            case "red_dark":
                r.Fill(EmblemPlate).Fill(header).Fill(Raster.Round(DrumX0, DrumY0, DrumX1, DrumY1, 5))
                 .Fill(Raster.Round(250, 248, 350, 264, 5)).Rect(BarX0, BarY0, BarX1, BarY1);
                break;
            case "red_dim":
                r.Stroke(1.2f, EmblemPlate).Stroke(1.2f, header);
                for (int i = 0; i < Ticks; i++)                                                   // both gauges' unlit ticks
                { r.Line(SpeedX + i * SpeedStep, 252, SpeedX + i * SpeedStep, 260, 1.2f); r.Line(GravX + i * GravStep, 219, GravX + i * GravStep, 227, 1.2f); }
                break;
            case "red_line":
            case "red_glow":
                r.Stroke(1.6f, Left).Stroke(1.6f, right);
                r.Fill(96, 48, 164, 48, 184, 76, 164, 104, 96, 104, 76, 76);                      // the emblem's hexagon
                r.Stroke(1.6f, Raster.Cham(118, 144, 204, 230, 6));                               // the counter's tile
                r.Fill(Raster.Round(238, 6, 362, 22, 5));                                         // the drum's name tab
                r.Stroke(1.8f, Raster.Round(DrumX0 - 8, DrumY0 - 8, DrumX1 + 8, DrumY1 + 8, 11));
                r.Stroke(1.4f, Raster.Round(250, 248, 350, 264, 5));                              // the speed gauge under the drum
                r.Stroke(1.6f, Raster.Cham(BarX0 - 4, BarY0 - 4, BarX1 + 4, BarY1 + 4, 5));
                r.Line(396, 154, 560, 154, 1);
                r.Stroke(1.2f, Raster.Cham(422, 216, 500, 230, 3));                               // the gravity gauge
                break;
            case "red_pale":
                r.Disc(130, 76, 20);
                break;
            case "red_ink":
            {
                var ring = Raster.Arc(130, 76, 12.4f, 0, 360, 48);
                r.Stroke(1.4f, ring);                                                             // the gravity dial's rim
                break;
            }
        }
        var mask = r.Mask();
        return name == "red_glow" ? Raster.Blur(mask, r.Width, r.Height, 9) : mask;
    }

    /// <summary>Shadow over the drum's cylinder: its sides, and a little at its top and bottom.</summary>
    private static byte[] Shade()
    {
        Size("red_shade", out int w, out int h);
        var a = new byte[w * h];
        float side = w * 0.2f, end = h * 0.12f;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = Math.Min(x, w - 1 - x), dy = Math.Min(y, h - 1 - y);
                double sx = dx < side ? 150 * Math.Pow(1 - dx / side, 1.6) : 0, sy = dy < end ? 120 * Math.Pow(1 - dy / end, 1.6) : 0;
                a[y * w + x] = (byte)Math.Min(255, sx + sy - sx * sy / 255);
            }
        return a;
    }

    private static string Two(float v) => ((int)Math.Round(Math.Max(0, Math.Min(1, v)) * 100)).ToString("00", CultureInfo.InvariantCulture);

    /// <summary>The notice: the strip's words and the line under it. level: 0 fine, 1 low, 2 critical.</summary>
    public static void Notice(SuitState s, out string strip, out string text, out int level)
    {
        string fuel = s.Water ? "WATER" : "HYDROGEN";
        var names = new[] { "OXYGEN", fuel, "SUIT POWER", "HEALTH" };
        var vals = new[] { s.Oxygen, s.Fuel, s.Power, s.Health };
        int worst = 0;
        for (int i = 1; i < vals.Length; i++) if (vals[i] < vals[worst]) worst = i;
        if (vals[worst] < Low) { strip = "WARNING"; text = names[worst] + " CRITICAL"; level = 2; }
        else if (vals[worst] < Limited) { strip = names[worst] + " LOW"; text = "LIMITED USE"; level = 1; }
        else { strip = "SUIT STATUS"; text = "NOMINAL"; level = 0; }
    }

    /// <summary>Draws the panel with its top left at (ox, oy). background: the dark plate behind it, or nothing.</summary>
    public static void Draw(IHudCanvas c, float ox, float oy, float k, SuitState s, bool background, float opacity, double time)
    {
        if (s == null || k <= 0) return;
        float X(float v) => (float)Math.Round(ox + v * k);
        float Y(float v) => (float)Math.Round(oy + v * k);
        float Px(float units) => Math.Max(1, (float)Math.Round(units * k));
        Col O(Col col) => col.Fade(opacity);
        void Box(float x0, float y0, float x1, float y1, Col col) => c.Rect(X(x0), Y(y0), X(x1) - X(x0), Y(y1) - Y(y0), O(col));
        void HLine(float x0, float x1, float y, Col col, float w) => c.Rect(X(x0), (float)Math.Round(oy + y * k - w / 2), X(x1) - X(x0), w, O(col));
        void VLine(float x, float y0, float y1, Col col, float w) => c.Rect((float)Math.Round(ox + x * k - w / 2), Y(y0), w, Y(y1) - Y(y0), O(col));
        void Outline(float x0, float y0, float x1, float y1, Col col, float w)
        { HLine(x0, x1, y0, col, w); HLine(x0, x1, y1, col, w); VLine(x0, y0, y1, col, w); VLine(x1, y0, y1, col, w); }
        void Label(string t, float x, float y, float pt, Col col, Align a = Align.Center, float maxW = 0)
        {
            float size = pt * 1.33f * k, w = maxW > 0 ? c.TextWidth(t, size) : 0;
            if (maxW > 0 && w > maxW * k) size *= maxW * k / w;
            c.Text(t, X(x), Y(y), size, O(col), a);
        }
        void Baked(string layer, Col tint) => c.Image(layer, X(0), Y(0), X(W) - X(0), Y(H) - Y(0), O(tint));
        void Strip(float x0, float y0, float x1, float y1, string t, float pt)
        { Box(x0, y0, x1, y1, Pale.Fade(0.92f)); Label(t, (x0 + x1) / 2, (y0 + y1) / 2 + 0.5f, pt, Ink, Align.Center, x1 - x0 - 8); }

        // ---- the baked line work
        float see = background ? 0.92f : 0.6f;
        if (background) Baked("red_plate", Plate.Fade(0.94f));
        Baked("red_glow", Red.Fade(0.75f));
        Baked("red_fill", RedFill.Fade(see));
        Baked("red_dark", Dark.Fade(background ? 0.9f : 0.7f));
        Baked("red_dim", RedDim);
        Baked("red_line", Red);
        Baked("red_pale", Pale);
        Baked("red_ink", Ink);

        // ---- left wing
        Label(s.Gravity.ToString("0.00", CultureInfo.InvariantCulture) + " G", 198, 49, 7.5f, Amber, Align.Right);
        // the gravity dial, as the game's: filled from the side gravity pulls to, half full when you look level
        if (s.Gravity > 0.01f)
        {
            float nx = s.GravX, ny = s.GravY, nl = (float)Math.Sqrt(nx * nx + ny * ny);
            if (nl < 1e-3f) { nx = 0; ny = 1; } else { nx /= nl; ny /= nl; }
            float dcx = ox + DialX * k, dcy = oy + DialY * k, dr = DialR * k, cut = dr * (1 - 2 * Math.Max(0, Math.Min(1, s.GravFill)));
            for (float py = (float)Math.Ceiling(dcy - dr); py + 1 <= dcy + dr; py++)
            {
                float dy = py + 0.5f - dcy, chord = (float)Math.Sqrt(Math.Max(0, dr * dr - dy * dy)), x0 = -chord, x1 = chord;
                if (Math.Abs(nx) < 1e-4f) { if (dy * ny < cut) continue; }
                else if (nx > 0) x0 = Math.Max(x0, (cut - dy * ny) / nx);
                else x1 = Math.Min(x1, (cut - dy * ny) / nx);
                if (x1 - x0 >= 0.5f) c.Rect(dcx + x0, py, x1 - x0, 1, O(Ink));
            }
        }
        Strip(40, 118, 204, 134, s.Water ? "PROPELLANT RESERVE" : "HYDROGEN RESERVE", 9);
        Box(123, 149, 199, 225, DigitBack.Fade(0.94f));
        Outline(123, 149, 199, 225, Amber, Px(1.4f));
        Label(Two(s.Fuel), 161, 167.5f, 30, s.Fuel < Low ? PaleHi : AmberHi, Align.Center, 68);
        Label(Two(s.Power), 161, 209.5f, 30, s.Power < Low ? PaleHi : AmberHi, Align.Center, 68);
        // outside air and temperature, left of the counter: a pip each, coloured by its state
        void Pip(string name, float y, Col col)
        {
            Label(name, 42, y, 7.5f, Red, Align.Left);
            Box(72, y - 6, 84, y + 6, col);
            Outline(72, y - 6, 84, y + 6, PaleHi.Fade(0.55f), Px(1));
        }
        Pip("ATMO", 156, s.EnvOxygen >= 0.5f ? Good : s.EnvOxygen > 0.05f ? Amber : Bad);
        Col heat;
        switch (s.Temp)
        {
            case "FREEZE": heat = Freeze; break;
            case "COLD": heat = Cold; break;
            case "HOT": heat = Amber; break;
            case "BURN": heat = Bad; break;
            default: heat = Good; break;
        }
        Pip("TEMP", 180, heat);
        Label(s.Water ? "H2O" : "H2", 110, 166, 8, Red, Align.Right);
        Label("PWR", 110, 209, 8, Red, Align.Right);

        // ---- the drum: thin lines crowding towards its top and bottom, solid below the level
        Label("O2 SUPPLY", 300, 14.5f, 9, TabText);
        float v = Math.Max(0, Math.Min(1, s.Oxygen));
        bool crit = v < Low;
        float top = DrumY1 - (DrumY1 - DrumY0) * v;
        if (v > 0.005f) Box(DrumX0, top, DrumX1, DrumY1, crit ? Pale : Amber);
        float cy = (DrumY0 + DrumY1) / 2, half = (DrumY1 - DrumY0) / 2 - 3, lw = Px(0.8f);
        const int lines = 46;
        double span = Math.Sin(78 * Math.PI / 180);
        for (int i = 0; i <= lines; i++)
        {
            float y = cy + half * (float)(Math.Sin((-78 + 156.0 * i / lines) * Math.PI / 180) / span);
            HLine(DrumX0 + 3, DrumX1 - 3, y, y > top ? (crit ? PaleHi : AmberHi) : Line, lw);
        }
        HLine(DrumX0 + 1, DrumX1 - 1, top, White, Px(1.6f));
        c.Image("red_shade", X(DrumX0), Y(DrumY0), X(DrumX1) - X(DrumX0), Y(DrumY1) - Y(DrumY0), O(new Col(10, 2, 2)));

        // ---- the gauges: lit ticks over the baked dim ones
        void Gauge(float x0, float step, float y0, float y1, float frac)
        {
            frac = Math.Max(0, Math.Min(1, frac));
            int lit = frac > 0.005f ? Math.Max(1, (int)Math.Round(frac * Ticks)) : 0;
            for (int i = 0; i < lit; i++) VLine(x0 + i * step, y0, y1, i == lit - 1 ? White : Amber, Px(1.6f));
        }
        Gauge(SpeedX, SpeedStep, 252, 260, s.Speed / SpeedFull);
        Label("VEL", 239, 256.5f, 6, Red, Align.Center, 18);
        Label(((int)Math.Round(s.Speed)).ToString(CultureInfo.InvariantCulture), 361, 256.5f, 7, AmberHi, Align.Center, 18);
        Gauge(GravX, GravStep, 219, 227, s.Gravity / GravFull);
        Label("GRAV", 396, 223.5f, 6, Red, Align.Left);
        Label(s.Gravity.ToString("0.0", CultureInfo.InvariantCulture), 505, 223.5f, 7, AmberHi, Align.Left);

        // ---- right wing: health, the notice, the state lamps
        Label("HEALTH", 404, 49, 6, Red, Align.Left);
        float hp = Math.Max(0, Math.Min(1, s.Health)), edge = BarX0 + (BarX1 - BarX0) * hp;
        bool hpCrit = hp < Low;
        Box(BarX0, BarY0, edge, BarY1, hpCrit ? Pale : Amber);
        for (float x = BarX0 + 2; x < BarX1 - 1; x += 4) VLine(x, BarY0 + 2, BarY1 - 2, x < edge ? (hpCrit ? PaleHi : AmberHi) : Line, lw);
        VLine(edge, BarY0, BarY1, White, Px(1.4f));
        Label(Two(s.Health), 550, 84, 13, AmberHi, Align.Right);

        Notice(s, out string strip, out string text, out int level);
        Strip(396, 104, 560, 120, strip, 9.5f);
        bool blink = (long)Math.Floor(time / 0.48) % 2 == 0;
        if (level < 2 || blink) Label(text, 478, 139, 13, PaleHi, Align.Center, 160);

        string[] lamp = { "HELM", "JET", "DAMP", "MAG", "ANT", "LAMP" };
        bool[] lit = { s.Helmet, s.Jetpack, s.Dampeners, s.Magboots, s.Broadcasting, s.Lights };
        string[] key = { s.KeyHelmet, s.KeyJetpack, s.KeyDampers, null, s.KeyAntenna, s.KeyLights };
        for (int i = 0; i < lamp.Length; i++)
        {
            float x = 396 + i % 3 * 53, y = 162 + i / 3 * 26;
            bool alert = s.DampAlert && i == 2;      // this panel is red already: the lamp flashes amber
            if (alert) { if (blink) Box(x, y, x + 47, y + 20, Amber); else Outline(x, y, x + 47, y + 20, Amber, Px(1.2f)); }
            else if (lit[i]) Box(x, y, x + 47, y + 20, Red); else Outline(x, y, x + 47, y + 20, RedDim, Px(1.2f));
            bool keyed = !string.IsNullOrEmpty(key[i]) && key[i].Length <= 3;
            Label(lamp[i], x + (keyed ? 18.5f : 23.5f), y + 10.5f, 8, alert ? (blink ? Ink : Amber) : lit[i] ? PaleHi : RedDim, Align.Center, keyed ? 28 : 0);
            // the key that switches it, at the lamp's right end
            if (keyed) { VLine(x + 34, y + 3, y + 17, lit[i] ? Ink : RedDim, Px(1)); Label(key[i], x + 40.5f, y + 10.5f, 7.5f, lit[i] ? White : Amber, Align.Center, 11); }
        }
    }
}
