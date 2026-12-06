using System;
using System.Collections.Generic;
using System.Globalization;

namespace ProtogenSuitHud;

/// <summary>
/// The fifth look: a lock reticle in the System Map's Protogen colours (near-black teal, cyan lines, magenta trim,
/// gold notices). Four ring gauges (oxygen, propellant, suit power, health) round the speed, with range rings and a
/// crosshair; the suit's switches (clickable) in a panel at the left; the tab's readings with dotted leaders in a
/// panel at the right; the tabs as bracket buttons along the foot.
/// Laid out in the mock-up's units (640 x 400) and drawn at 0.7 of that. Game-free, so the preview tool draws it too.
/// </summary>
public static class ReticlePanel
{
    private const float S = 0.7f, MW = 640, MH = 400;
    public const float W = MW * S, H = MH * S;

    private static readonly string[] TabNames = { "SUIT", "MED", "THRUST", "ENVIRO", "COM" };
    private static readonly string[] TabIcons = { "helmet", "med", "jetpack", "air", "signal" };
    private const float TabX = 14, TabW = 116, TabStep = 124, TabY0 = 350, TabY1 = 386;

    // the switches, in GaugePanel's order: helmet, jetpack, dampeners, antenna, lights, magnetic boots (no switch)
    private static readonly string[] SwitchNames = { "HELMET", "JETPACK", "DAMPENERS", "ANTENNA", "LIGHTS", "MAG BOOTS" };
    private static readonly string[] SwitchIcons = { "helmet", "jetpack", "dampers", "signal", "lamp", "boots" };
    private const float SwY = 72, SwStep = 43, SwX0 = 18, SwX1 = 160;

    // the rings: Rings of them, each Segments baked pictures SegUnits square; then two pictures of fixed line work
    public const int Rings = 4, Segments = 40;
    private const float CX = 320, CY = 188, RingR = 116, RingStep = 15, RingW = 8, SegUnits = 24, DecorUnits = 288;
    private const int SegPx = 72, DecorPx = 576, ChevPx = 64;

    private static readonly Col Bg = new Col(3, 7, 10, 244), PanelBg = new Col(6, 18, 24, 236), Grid = new Col(30, 90, 96), Cyan = new Col(95, 230, 238);
    private static readonly Col Text = new Col(220, 251, 255), Dim = new Col(150, 214, 220), Mag = new Col(255, 122, 217), Orange = new Col(255, 154, 74);
    private static readonly Col Gold = new Col(255, 216, 106), Warn = new Col(255, 74, 106), Green = new Col(127, 232, 168), Plan = new Col(94, 154, 160);
    private static readonly Col Well = new Col(10, 30, 36), Teal = new Col(30, 110, 120), Off = new Col(40, 78, 84);

    /// <summary>The tab at a point in the panel's own units, or -1.</summary>
    public static int TabAt(float x, float y)
    {
        x /= S; y /= S;
        if (y < TabY0 || y > TabY1) return -1;
        for (int i = 0; i < TabNames.Length; i++)
            if (x >= TabX + i * TabStep && x <= TabX + i * TabStep + TabW) return i;
        return -1;
    }

    /// <summary>The switch (one that can be clicked) at a point in the panel's own units, or -1.</summary>
    public static int SwitchAt(float x, float y)
    {
        x /= S; y /= S;
        if (x < SwX0 || x > SwX1) return -1;
        for (int i = 0; i < GaugePanel.Clickable; i++)
            if (y >= SwY + i * SwStep - 4 && y <= SwY + i * SwStep + 32) return i;
        return -1;
    }

    // ---------------------------------------------------------------- the baked pictures
    private static string SegName(int ring, int i) => "ret" + ring + "_" + i;

    /// <summary>The names of this style's pictures.</summary>
    public static IEnumerable<string> ArtNames()
    {
        for (int r = 0; r < Rings; r++) for (int i = 0; i < Segments; i++) yield return SegName(r, i);
        yield return "retwarn"; yield return "retgrid"; yield return "retchev";
    }

    /// <summary>A piece of a ring between two radii and two angles (degrees clockwise from the top), as a polygon.</summary>
    private static float[] ArcQuad(float cx, float cy, float r0, float r1, double a0, double a1)
    {
        const int n = 6;
        var p = new float[(n + 1) * 4];
        for (int j = 0; j <= n; j++)
        {
            double a = (a0 + (a1 - a0) * j / n - 90) * Math.PI / 180;
            p[j * 2] = cx + (float)(Math.Cos(a) * r1); p[j * 2 + 1] = cy + (float)(Math.Sin(a) * r1);
            int q = (2 * n + 1 - j) * 2;
            p[q] = cx + (float)(Math.Cos(a) * r0); p[q + 1] = cy + (float)(Math.Sin(a) * r0);
        }
        return p;
    }

    /// <summary>One of this style's pictures (a square white mask) and its size in pixels.</summary>
    public static byte[] Art(string name, out int px)
    {
        if (name == "retchev")
        {
            // two chevrons pointing down
            px = ChevPx;
            var r = new Raster(16, 16, ChevPx / 16, 4);
            for (int i = 0; i < 2; i++) { float y = 2.5f + i * 5.5f; r.Line(2, y, 8, y + 4.5f, 1.5f).Line(14, y, 8, y + 4.5f, 1.5f); }
            return r.Mask();
        }
        if (name == "retwarn" || name == "retgrid")
        {
            px = DecorPx;
            var r = new Raster(DecorUnits, DecorUnits, DecorPx / (int)DecorUnits, 3);
            float m = DecorUnits / 2;
            if (name == "retwarn")
                for (int i = 0; i < 40; i++) r.Fill(ArcQuad(m, m, 137.4f, 138.6f, i * 9.0, i * 9.0 + 5));          // the dashed outer ring
            else
            {
                for (int i = 0; i < 72; i++) r.Fill(ArcQuad(m, m, 127.5f, 128.5f, i * 5.0, i * 5.0 + 2));          // the fine range ring
                for (int i = 0; i < 24; i++) r.Fill(ArcQuad(m, m, 55.5f, 56.5f, i * 15.0, i * 15.0 + 15.2));       // the circle round the speed
            }
            return r.Mask();
        }
        px = SegPx;
        int ring = name[3] - '0', seg = int.Parse(name.Substring(5), CultureInfo.InvariantCulture);
        float rm = RingR - ring * RingStep;
        double step = 360.0 / Segments, gap = 46 / rm;          // the same gap in units on every ring
        double a0 = seg * step + gap, a1 = (seg + 1) * step - gap, mid = ((a0 + a1) / 2 - 90) * Math.PI / 180;
        var s = new Raster(SegUnits, SegUnits, SegPx / (int)SegUnits, 4);
        s.Fill(ArcQuad(SegUnits / 2 - (float)(Math.Cos(mid) * rm), SegUnits / 2 - (float)(Math.Sin(mid) * rm), rm - RingW / 2, rm + RingW / 2, a0, a1));
        return s.Mask();
    }

    /// <summary>A reading's colour by its short name.</summary>
    private static Col Colour(string label)
    {
        switch (label)
        {
            case "H2O": case "H2": return Orange;
            case "PWR": return Gold;
            case "HP": return Green;
            default: return Cyan;
        }
    }

    /// <summary>Draws the panel with its top left at (ox, oy). background: the dark plate behind it, or nothing.</summary>
    public static void Draw(IHudCanvas c, float ox, float oy, float k, SuitState s, int tab, bool background, float opacity, double time)
    {
        if (s == null || k <= 0) return;
        k *= S;
        if (tab < 0 || tab >= TabNames.Length) tab = 0;
        float X(float v) => (float)Math.Round(ox + v * k);
        float Y(float v) => (float)Math.Round(oy + v * k);
        float Px(float units) => Math.Max(1, (float)Math.Round(units * k));
        Col O(Col col) => col.Fade(opacity);
        void Box(float x0, float y0, float x1, float y1, Col col) => c.Rect(X(x0), Y(y0), X(x1) - X(x0), Y(y1) - Y(y0), O(col));
        void HLine(float x0, float x1, float y, Col col, float w = 1) => c.Rect(X(x0), Y(y), X(x1) - X(x0), Px(w), O(col));
        void VLine(float x, float y0, float y1, Col col, float w = 1) => c.Rect(X(x), Y(y0), Px(w), Y(y1) - Y(y0), O(col));
        float TW(string t, float pt) => c.TextWidth(t, pt * 1.6f * k) / k;
        void Label(string t, float x, float y, float pt, Col col, Align a = Align.Left, float maxW = 0)
        {
            float size = pt * 1.6f * k, w = maxW > 0 ? c.TextWidth(t, size) : 0;
            if (maxW > 0 && w > maxW * k) size *= maxW * k / w;
            c.Text(t, X(x), Y(y), size, O(col), a);
        }
        void Icon(string name, float cx, float cy, float size, Col col)
        {
            float half = (float)Math.Round(size * k / 2);
            c.Image(name, X(cx) - half, Y(cy) - half, half * 2, half * 2, O(col));
        }
        void Disc(float cx, float cy, float diameter, Col col) => Icon("dot", cx, cy, diameter * 2, col);
        // corner marks, n long
        void Brackets(float x0, float y0, float x1, float y1, Col col, float n, float w = 1)
        {
            float pw = Px(w), l = X(x0), t = Y(y0), r = X(x1), b = Y(y1), len = Px(n);
            c.Rect(l, t, len, pw, O(col)); c.Rect(l, t, pw, len, O(col)); c.Rect(r - len, t, len, pw, O(col)); c.Rect(r - pw, t, pw, len, O(col));
            c.Rect(l, b - pw, len, pw, O(col)); c.Rect(l, b - len, pw, len, O(col)); c.Rect(r - len, b - pw, len, pw, O(col)); c.Rect(r - pw, b - len, pw, len, O(col));
        }
        // the map's panel: a cyan top line, a short magenta bar over its left end, corner marks
        void Panel(float x0, float y0, float x1, float y1)
        {
            if (background) Box(x0, y0, x1, y1, PanelBg);
            HLine(x0, x1, y0, Cyan, 1.2f); HLine(x0 + 2, x0 + 32, y0 - 3.5f, Mag, 1.6f);
            Brackets(x0, y0, x1, y1, Cyan, 8, 1.4f);
        }
        // name ..... value
        void Leader(string name, string value, float x0, float x1, float y, float pt, Col valueCol, Col nameCol)
        {
            Label(name, x0, y, pt, nameCol); Label(value, x1, y, pt, valueCol, Align.Right);
            float a = x0 + TW(name, pt) + 4, b = x1 - TW(value, pt) - 4;
            for (float x = a; x < b; x += 3.2f) c.Rect(X(x), Y(y + 2.5f), Px(0.9f), Px(0.9f), O(Grid));
        }
        bool blink = (long)Math.Floor(time / 0.48) % 2 == 0;

        // the four levels, and the first critical one
        float[] level = { s.Oxygen, s.Fuel, s.Power, s.Health };
        string[] levelName = { "OXY", s.Water ? "H2O" : "H2", "PWR", "HP" };
        var rows = SuitPanel.Rows(s, tab);
        string warning = null;
        foreach (var row in rows) if (row.Crit && warning == null) warning = row.Warning;
        if (warning == null && tab != 0) foreach (var row in SuitPanel.Rows(s, 0)) if (row.Crit && warning == null) warning = row.Warning;

        // ---- the plate and the header with its ruler
        if (background) { Box(4, 4, MW - 4, MH - 4, Bg); Box(4, 4, MW - 4, 26, PanelBg); }
        HLine(4, MW - 4, 26, Cyan, 1.2f);
        for (int i = 0; i <= 50; i++) VLine(4 + i * 12.62f, 26, i % 5 == 0 ? 32 : 29, Cyan, 0.8f);
        Label("PROTOGEN SUIT HUD", 14, 15.5f, 8, Cyan);
        Label("EVA", 14 + TW("PROTOGEN SUIT HUD", 8) + 8, 15.5f, 8, Mag);
        Label(s.Helmet ? "HELMET SEALED" : "HELMET OPEN", MW - 14, 15.5f, 7, s.Helmet ? Dim : Gold, Align.Right);

        // ---- the reticle: crosshair outside the rings, range rings, the four gauges, the speed
        for (float y = 46; y < 344; y += 8) if (Math.Abs(y + 2 - CY) > 142) VLine(CX, y, y + 4, Grid, 0.8f);
        for (float x = 170; x < 472; x += 8) if (Math.Abs(x + 2 - CX) > 142) HLine(x, x + 4, CY, Grid, 0.8f);
        Icon("retwarn", CX, CY, DecorUnits, warning != null ? (blink ? Warn : Warn.Fade(0.45f)) : Grid);
        Icon("retgrid", CX, CY, DecorUnits, Plan);
        for (int r = 0; r < Rings; r++)
        {
            float rm = RingR - r * RingStep, v = Math.Max(0, Math.Min(1, level[r]));
            bool crit = v < SuitPanel.Low;
            var col = crit ? Warn : Colour(levelName[r]);
            int lit = v > 0.004f ? Math.Max(1, (int)Math.Round(v * Segments)) : 0;
            for (int i = 0; i < Segments; i++)
            {
                double mid = ((i + 0.5) * 360.0 / Segments - 90) * Math.PI / 180;
                Icon(SegName(r, i), CX + (float)(Math.Cos(mid) * rm), CY + (float)(Math.Sin(mid) * rm), SegUnits, i < lit ? col : Well);
            }
            // the ring's name, on its last segments (dark when they are lit)
            Label(levelName[r], CX - 4, CY - rm + 0.5f, 5, lit >= Segments - 2 ? Bg : col, Align.Right);
        }
        Icon("retchev", CX, 40, 14, Cyan);
        Label("VELOCITY", CX, CY - 27, 5.5f, Dim, Align.Center);
        Label(SuitPanel.SpeedText(s.Speed), CX, CY - 3, 21, Text, Align.Center, 96);
        Label("M/S", CX, CY + 20, 6.5f, Dim, Align.Center);

        // ---- left: the switches
        Panel(14, 44, 164, 334);
        Label("SYSTEMS", 24, 58, 6.5f, Dim);
        Label("KEY", 150, 58, 6, Dim, Align.Center);
        bool[] on = { s.Helmet, s.Jetpack, s.Dampeners, s.Broadcasting, s.Lights, s.Magboots };
        string[] key = { s.KeyHelmet, s.KeyJetpack, s.KeyDampers, s.KeyAntenna, s.KeyLights, null };
        for (int i = 0; i < GaugePanel.Switches; i++)
        {
            float y = SwY + i * SwStep;
            bool lit = on[i], over = i == GaugePanel.HoverSwitch && i < GaugePanel.Clickable;
            if (over) Box(SwX0, y - 4, SwX1, y + 32, Teal.Fade(0.45f));
            bool alert = s.DampAlert && i == 2;
            Icon(SwitchIcons[i], 36, y + 13, 22, alert ? SuitPanel.Alert(time) : lit ? Cyan : Plan);
            Label(SwitchNames[i], 52, y + 5, 6.5f, alert ? SuitPanel.Alert(time) : lit ? Text : Plan, Align.Left, 82);
            var pill = alert ? SuitPanel.Alert(time) : lit ? Cyan : Off;
            Disc(58.5f, y + 19.5f, 13, pill); Disc(75.5f, y + 19.5f, 13, pill); Box(58.5f, y + 13, 75.5f, y + 26, pill);
            Disc(lit ? 75.5f : 58.5f, y + 19.5f, 9, lit ? Bg.Fade(1) : Dim);
            Label(lit ? "ON" : "OFF", 88, y + 20, 6, alert ? SuitPanel.Alert(time) : lit ? Mag : Plan);
            if (!string.IsNullOrEmpty(key[i]) && key[i].Length <= 3)
            {
                Brackets(142, y + 6, 158, y + 22, Grid, 16, 0.8f);
                Label(key[i], 150, y + 14.5f, 6.5f, lit ? Text : Plan, Align.Center, 12);
            }
            if (i < GaugePanel.Switches - 1) HLine(24, 156, y + 35, Well, 1);
        }

        // ---- right: the tab's readings, then what is outside the suit, then the notice
        float rx0 = 486, rx1 = MW - 24;
        Panel(476, 44, MW - 14, 334);
        Label("READINGS", rx0, 58, 6.5f, Dim);
        Label(TabNames[tab], rx1, 58, 6.5f, Mag, Align.Right);
        for (int i = 0; i < rows.Count && i < 4; i++)
        {
            var row = rows[i];
            float y = 80 + i * 26;
            var col = row.Crit ? Warn : Colour(row.Label);
            Box(rx0, y - 4, rx0 + 6, y + 4, col);
            if (!row.Crit || blink) Leader(row.Label, row.Text ?? "", rx0 + 12, rx1, y, 7, row.Crit ? Warn : Text, row.Crit ? Warn : Cyan);
            else Label(row.Label, rx0 + 12, y, 7, Warn);
        }
        HLine(rx0, rx1, 180, Grid, 1);
        bool air = s.EnvOxygen >= 0.5f, thin = s.EnvOxygen > 0.05f;
        string temp = string.IsNullOrEmpty(s.Temp) ? "--" : s.Temp;
        Leader("GRAVITY", s.Gravity.ToString("0.00", CultureInfo.InvariantCulture) + " g", rx0, rx1, 198, 7, Text, Cyan);
        Leader("AIR OUTSIDE", air ? "good" : thin ? "thin" : "none", rx0, rx1, 222, 7, air ? Green : thin ? Gold : Warn, Cyan);
        Leader("TEMPERATURE", temp.ToLowerInvariant(), rx0, rx1, 246, 7, temp == "OK" ? Green : temp == "FREEZE" || temp == "BURN" ? Warn : Gold, Cyan);
        Leader("ANTENNA", s.Broadcasting ? ((int)Math.Round(s.AntennaRange)).ToString(CultureInfo.InvariantCulture) + " m" : "off", rx0, rx1, 270, 7, s.Broadcasting ? Text : Plan, Cyan);
        if (background) Box(rx0, 290, rx1, 322, Bg);
        var bar = warning != null ? Gold : Grid;
        Box(rx0, 290, rx0 + 3, 322, bar); Box(rx1 - 3, 290, rx1, 322, bar);
        if (warning == null) Label("SUIT NOMINAL", (rx0 + rx1) / 2, 306.5f, 8, Dim, Align.Center, 110);
        else if (blink) Label(warning.Replace("WARNING - ", ""), (rx0 + rx1) / 2, 306.5f, 8, Gold, Align.Center, 114);

        // ---- the tabs: bracket buttons along the foot
        for (int i = 0; i < TabNames.Length; i++)
        {
            float x0 = TabX + i * TabStep, x1 = x0 + TabW;
            bool sel = i == tab, over = i == SuitPanel.HoverTab && !sel;
            if (sel) Box(x0, TabY0, x1, TabY1, Teal);
            else if (over) Box(x0, TabY0, x1, TabY1, Teal.Fade(0.4f));
            HLine(x0, x1, TabY0, sel || over ? Cyan : Grid, 1);
            HLine(x0 + 2, x0 + 14, TabY0 + 2.5f, Mag, 1.4f);
            c.Rect(X(x0), Y(TabY1) - Px(1), Px(5), Px(1), O(Cyan)); c.Rect(X(x0), Y(TabY1) - Px(5), Px(1), Px(5), O(Cyan));
            c.Rect(X(x1) - Px(5), Y(TabY1) - Px(1), Px(5), Px(1), O(Cyan)); c.Rect(X(x1) - Px(1), Y(TabY1) - Px(5), Px(1), Px(5), O(Cyan));
            var ink = sel ? Text : Cyan;
            float mid = (x0 + x1) / 2, tw = TW(TabNames[i], 8);
            Icon(TabIcons[i], mid - tw / 2 - 3, (TabY0 + TabY1) / 2 + 1, 20, ink);
            Label(TabNames[i], mid + 10 - tw / 2, (TabY0 + TabY1) / 2 + 1.5f, 8, ink);
        }
    }
}
