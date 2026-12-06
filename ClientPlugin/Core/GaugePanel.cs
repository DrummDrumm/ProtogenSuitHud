using System;
using System.Collections.Generic;
using System.Globalization;

namespace ProtogenSuitHud;

/// <summary>
/// The fourth look: a dark plate in a red frame. Top left the suit's switches as toggles (clickable), top right a
/// big speed readout with gravity, air and temperature under it, a green status line, then the tabs with thin bars
/// for the tab's readings, and a segmented ring gauge for the tab's main reading.
/// It shows the same pages as the cyan panel (SuitPanel.Rows). Laid out in the mock-up's units (640 x 400) and drawn
/// at 0.7 of that. Game-free, so the preview tool draws it too.
/// </summary>
public static class GaugePanel
{
    private const float S = 0.7f, MW = 640, MH = 400;
    public const float W = MW * S, H = MH * S;

    private static readonly string[] TabNames = { "SUIT", "MED", "THRUST", "ENVIRO", "COM" };
    private const float TabX = 22, TabW = 68, TabStep = 72, TabY0 = 190, TabY1 = 212;

    // the switches: helmet, jetpack, dampeners, antenna, lights, magnetic boots (the boots have no switch to click)
    public const int Switches = 6, Clickable = 5;
    private static readonly string[] SwitchNames = { "HELMET", "JETPACK", "DAMPENERS", "ANTENNA", "LIGHTS", "MAG BOOTS" };
    private static readonly string[] SwitchIcons = { "helmet", "jetpack", "dampers", "signal", "lamp", "boots" };
    private const float SwY = 42, SwStep = 24, SwX0 = 20, SwX1 = 216;

    // the ring gauge: Segments baked pictures, each SegUnits square, centred on the ring's middle radius
    public const int Segments = 40;
    private const float RingX = 509, RingY = 272, RingR0 = 76, RingR1 = 92, SegUnits = 24;
    public const int SegPx = 72;
    public static string SegmentName(int i) => "ring" + i;

    private static readonly Col Bg = new Col(9, 10, 13, 240), BoxCol = new Col(16, 18, 23), Red = new Col(214, 40, 46), RedDim = new Col(96, 22, 26);
    private static readonly Col White = new Col(240, 244, 246), Grey = new Col(120, 128, 136), Cyan = new Col(92, 208, 228), Green = new Col(96, 230, 96);
    private static readonly Col GreenDim = new Col(26, 70, 30), Lcd = new Col(12, 34, 14), DimSw = new Col(44, 50, 58), Track = new Col(30, 36, 42);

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
        for (int i = 0; i < Clickable; i++)
            if (y >= SwY + i * SwStep - 2 && y <= SwY + i * SwStep + 20) return i;
        return -1;
    }

    /// <summary>The switch under the mouse cursor (drawn lit), or -1.</summary>
    public static int HoverSwitch = -1;

    /// <summary>One ring segment's picture (SegPx square, a white mask): the i-th of the ring, clockwise from the top.</summary>
    public static byte[] Segment(int i)
    {
        var r = new Raster(SegUnits, SegUnits, SegPx / (int)SegUnits, 4);
        double a0 = (-90 + i * 360.0 / Segments + 1.6) * Math.PI / 180, a1 = (-90 + (i + 1) * 360.0 / Segments - 1.6) * Math.PI / 180;
        double mid = (a0 + a1) / 2, rm = (RingR0 + RingR1) / 2;
        float ox = (float)(Math.Cos(mid) * rm) - SegUnits / 2, oy = (float)(Math.Sin(mid) * rm) - SegUnits / 2;
        float PX(double a, float rad) => (float)(Math.Cos(a) * rad) - ox;
        float PY(double a, float rad) => (float)(Math.Sin(a) * rad) - oy;
        r.Fill(PX(a0, RingR0), PY(a0, RingR0), PX(a0, RingR1), PY(a0, RingR1), PX(mid, RingR1), PY(mid, RingR1), PX(a1, RingR1), PY(a1, RingR1),
            PX(a1, RingR0), PY(a1, RingR0), PX(mid, RingR0), PY(mid, RingR0));
        return r.Mask();
    }

    /// <summary>The ring's reading for a tab: its name, level and whether it is critical.</summary>
    private static void Main(SuitState s, int tab, out string name, out float value, out bool crit)
    {
        string fuel = s.Water ? "H2O SUPPLY" : "H2 SUPPLY";
        switch (tab)
        {
            case 1: name = "HEALTH"; value = s.Health; break;
            case 3: name = "OXYGEN"; value = s.Oxygen; break;
            case 4: name = "SUIT POWER"; value = s.Power; break;
            default: name = fuel; value = s.Fuel; break;
        }
        value = Math.Max(0, Math.Min(1, value));
        crit = value < SuitPanel.Low;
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
        void Outline(float x0, float y0, float x1, float y1, Col col, float w)
        {
            float l = X(x0), t = Y(y0), r = X(x1), b = Y(y1);
            c.Rect(l, t, r - l, w, O(col)); c.Rect(l, b - w, r - l, w, O(col)); c.Rect(l, t, w, b - t, O(col)); c.Rect(r - w, t, w, b - t, O(col));
        }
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
        // a filled circle: the "dot" picture's disc is half its size across
        void Disc(float cx, float cy, float diameter, Col col) => Icon("dot", cx, cy, diameter * 2, col);
        bool blink = (long)Math.Floor(time / 0.48) % 2 == 0;

        // ---- the plate in its red frame
        if (background) Box(4, 4, MW - 4, MH - 4, Bg);
        Outline(4, 4, MW - 4, MH - 4, Red, Px(2));
        Outline(10, 10, MW - 10, MH - 10, RedDim, Px(1));

        // ---- top left: the switches
        Label("SYSTEMS", 24, 28, 7.5f, Grey);
        Label("SWITCH", 150, 28, 7.5f, Grey);
        bool[] on = { s.Helmet, s.Jetpack, s.Dampeners, s.Broadcasting, s.Lights, s.Magboots };
        string[] key = { s.KeyHelmet, s.KeyJetpack, s.KeyDampers, s.KeyAntenna, s.KeyLights, null };
        for (int i = 0; i < Switches; i++)
        {
            float y = SwY + i * SwStep;
            bool lit = on[i], over = i == HoverSwitch;
            if (over) Box(SwX0, y - 2, SwX1, y + 20, DimSw.Fade(0.6f));
            bool alert = s.DampAlert && i == 2;
            Box(22, y, 26, y + 18, alert ? SuitPanel.Alert(time) : lit ? Red : RedDim);
            Icon(SwitchIcons[i], 42, y + 9, 18, alert ? SuitPanel.Alert(time) : lit ? White : Grey);
            Label(SwitchNames[i], 58, y + 9.5f, 8, alert ? SuitPanel.Alert(time) : lit ? White : Grey, Align.Left, 86);
            // the toggle: a pill, its knob at the right when on
            var pill = alert ? SuitPanel.Alert(time) : lit ? Cyan : DimSw;
            Disc(158, y + 9, 16, pill); Disc(178, y + 9, 16, pill); Box(158, y + 1, 178, y + 17, pill);
            Disc(lit ? 177 : 159, y + 9, 12, lit ? White : Grey);
            if (!string.IsNullOrEmpty(key[i]) && key[i].Length <= 3)
            {
                Outline(196, y + 1, 214, y + 17, Grey, Px(1));
                Label(key[i], 205, y + 9.5f, 7.5f, White, Align.Center, 14);
            }
        }

        // ---- top right: the speed, with gravity, air and temperature under it
        Box(236, 22, MW - 22, 118, BoxCol);
        Outline(236, 22, MW - 22, 118, Grey, Px(1));
        Label("VELOCITY", 252, 38, 7, Grey);
        Label(SuitPanel.SpeedText(s.Speed), 520, 64, 36, White, Align.Right, 250);
        Label("M/S", 532, 74, 12, Grey);
        Box(252, 95.5f, MW - 38, 96.5f, DimSw);
        Label("GRAVITY", 252, 106.5f, 6.5f, Grey);
        Label(s.Gravity.ToString("0.00", CultureInfo.InvariantCulture) + " G", 348, 106.5f, 8, Cyan, Align.Right);
        Label("ATMO", 376, 106.5f, 6.5f, Grey);
        bool air = s.EnvOxygen >= 0.5f, thin = s.EnvOxygen > 0.05f;
        Label(air ? "GOOD" : thin ? "THIN" : "NONE", 446, 106.5f, 8, air ? Green : thin ? Cyan : Red, Align.Right);
        Label("TEMP", 474, 106.5f, 6.5f, Grey);
        string temp = string.IsNullOrEmpty(s.Temp) ? "--" : s.Temp;
        Label(temp, 600, 106.5f, 8, temp == "OK" ? Green : temp == "FREEZE" || temp == "BURN" ? Red : Cyan, Align.Right);

        // ---- the tab's readings, and the status line from the worst of them
        var rows = SuitPanel.Rows(s, tab);
        string warning = null;
        foreach (var row in rows) if (row.Crit && warning == null) warning = row.Warning;
        // the status line watches the suit's four levels on every tab, not only the tab's own rows
        if (warning == null && tab != 0) foreach (var row in SuitPanel.Rows(s, 0)) if (row.Crit && warning == null) warning = row.Warning;
        Box(236, 128, MW - 22, 154, Lcd);
        Outline(236, 128, MW - 22, 154, GreenDim, Px(1));
        string status = warning != null ? "SUIT STATUS: " + warning.Replace("WARNING - ", "") : "SUIT STATUS: NOMINAL";
        if (warning == null || blink) Label(status, 248, 141.5f, 9.5f, Green, Align.Left, 248);
        // suit power, as ten blocks at the line's right end
        Label("PWR", 532, 141.5f, 6.5f, Green, Align.Right);
        int blocks = (int)Math.Round(Math.Max(0, Math.Min(1, s.Power)) * 10);
        for (int i = 0; i < 10; i++) Box(540 + i * 7, 135, 545 + i * 7, 147, i < blocks ? Green : GreenDim);

        // ---- the tabs
        for (int i = 0; i < TabNames.Length; i++)
        {
            float x0 = TabX + i * TabStep, x1 = x0 + TabW;
            bool sel = i == tab, over = i == SuitPanel.HoverTab && !sel;
            if (sel) Box(x0, TabY0, x1, TabY1, Red);
            else { if (over) Box(x0, TabY0, x1, TabY1, RedDim); Outline(x0, TabY0, x1, TabY1, over ? Red : RedDim, Px(1)); }
            Label(TabNames[i], (x0 + x1) / 2, (TabY0 + TabY1) / 2 + 0.5f, 7.5f, sel || over ? White : Grey, Align.Center, TabW - 8);
        }

        // ---- thin bars: the name over each at the right, the value at its end
        for (int i = 0; i < rows.Count && i < 4; i++)
        {
            var row = rows[i];
            float y = 240 + i * 38;
            var col = row.Crit ? Red : Cyan;
            Label(row.Label, 336, y - 9, 7, row.Crit ? Red : White, Align.Right);
            if (!row.Crit || blink) Label(row.Text ?? "", 388, y + 3, 10, row.Crit ? Red : White, Align.Right, 46);
            Box(22, y, 336, y + 6, Track);
            if (row.Value > 0.002f) Box(22, y, 22 + Math.Max(4, 314 * row.Value), y + 6, col);
            for (int t = 0; t <= 10; t++) c.Rect(X(22 + t * 31.4f), Y(y + 9), Px(1), Px(3), O(DimSw));
        }

        // ---- the ring gauge in its box
        Box(400, 166, MW - 22, MH - 22, BoxCol);
        Outline(400, 166, MW - 22, MH - 22, Grey, Px(1));
        Main(s, tab, out string name, out float value, out bool crit);
        int litSegs = value > 0.004f ? Math.Max(1, (int)Math.Round(value * Segments)) : 0;
        var ringOn = crit ? Red : Green;
        var ringOff = crit ? RedDim : GreenDim;
        double rm = (RingR0 + RingR1) / 2;
        for (int i = 0; i < Segments; i++)
        {
            double mid = (-90 + (i + 0.5) * 360.0 / Segments) * Math.PI / 180;
            Icon(SegmentName(i), RingX + (float)(Math.Cos(mid) * rm), RingY + (float)(Math.Sin(mid) * rm), SegUnits, i < litSegs ? ringOn : ringOff);
        }
        string pct = ((int)Math.Round(value * 100)).ToString(CultureInfo.InvariantCulture);
        if (!crit || blink)
        {
            Label(pct, RingX + 12, RingY - 6, 32, crit ? Red : White, Align.Right, 86);
            Label("%", RingX + 16, RingY, 14, crit ? Red : White);
        }
        Label(name, RingX, RingY + 32, 7.5f, Grey, Align.Center, 120);
    }
}
