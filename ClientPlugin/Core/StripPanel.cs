using System;
using System.Globalization;

namespace ProtogenSuitHud;

/// <summary>
/// The sixth look: a low, wide strip in the System Map's Belter colours (charcoal, hazard orange, teal trim; along
/// the foot a red tick ruler over a row of small lights). The tabs are words on the header; under it the speed and what is outside the suit, the
/// tab's readings as block bars, and the suit's switches (clickable) in a grid.
/// Laid out in the mock-up's units (640 x 220) and drawn at 0.7 of that. Game-free, so the preview tool draws it too.
/// </summary>
public static class StripPanel
{
    private const float S = 0.7f, MW = 640, MH = 220;
    public const float W = MW * S, H = MH * S;

    private static readonly string[] TabNames = { "SUIT", "MED", "THRUST", "ENVIRO", "COM" };
    private const float TabX = 62, TabW = 50, TabStep = 54, TabY0 = 14, TabY1 = 35;

    // the switches, in GaugePanel's order, two to a row
    private static readonly string[] SwitchNames = { "HELM", "JET", "DAMP", "ANT", "LAMP", "MAG" };
    private static readonly string[] SwitchIcons = { "helmet", "jetpack", "dampers", "signal", "lamp", "boots" };
    private const float SwX = 446, SwY = 48, SwW = 88, SwH = 44, SwStepX = 94, SwStepY = 51;

    private static readonly Col PanelBg = new Col(21, 19, 15, 238), Grid = new Col(59, 53, 36), Text = new Col(242, 232, 212), Dim = new Col(163, 150, 124);
    private static readonly Col Accent = new Col(255, 122, 26), Trim = new Col(46, 196, 182), Yellow = new Col(255, 210, 63), Warn = new Col(255, 48, 48);
    private static readonly Col Mint = new Col(142, 227, 217), Plan = new Col(138, 127, 104), Well = new Col(38, 34, 26), Off = new Col(70, 63, 48), Ink = new Col(12, 12, 11);
    private static readonly Col Ruler = new Col(214, 74, 62), LightA = new Col(240, 214, 120), LightB = new Col(170, 240, 190);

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
        for (int i = 0; i < GaugePanel.Clickable; i++)
        {
            float x0 = SwX + i % 2 * SwStepX, y0 = SwY + i / 2 * SwStepY;
            if (x >= x0 && x <= x0 + SwW && y >= y0 && y <= y0 + SwH) return i;
        }
        return -1;
    }

    /// <summary>A reading's colour by its short name.</summary>
    private static Col Colour(string label)
    {
        switch (label)
        {
            case "OXY": case "AIR": return Trim;
            case "PWR": return Yellow;
            case "HP": return Mint;
            default: return Accent;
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
        bool blink = (long)Math.Floor(time / 0.48) % 2 == 0;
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
        // thick corner marks, n long
        void Brackets(float x0, float y0, float x1, float y1, Col col, float n, float w)
        {
            float pw = Px(w), l = X(x0), t = Y(y0), r = X(x1), b = Y(y1), len = Px(n);
            c.Rect(l, t, len, pw, O(col)); c.Rect(l, t, pw, len, O(col)); c.Rect(r - len, t, len, pw, O(col)); c.Rect(r - pw, t, pw, len, O(col));
            c.Rect(l, b - pw, len, pw, O(col)); c.Rect(l, b - len, pw, len, O(col)); c.Rect(r - len, b - pw, len, pw, O(col)); c.Rect(r - pw, b - len, pw, len, O(col));
        }
        // the foot: a red ruler (fine ticks on a faint band, a tall tick every fifth) over a row of small lights,
        // yellow at the left to pale green at the right; all red, blinking, while a level is critical
        void Foot(float x0, float x1, bool alarm)
        {
            const float baseY = MH - 15.5f, tick = 3, lightY = MH - 13.5f, lightH = 3.4f, lightW = 7, lightStep = 11.5f;
            var red = alarm && !blink ? Warn.Fade(0.5f) : Ruler;
            Box(x0, baseY - 2.2f, x1, baseY, red.Fade(0.35f));
            int n = (int)((x1 - x0) / tick);
            for (int i = 0; i <= n; i++)
            {
                bool tall = i % 5 == 0;
                float x = X(x0 + i * tick), top = Y(baseY - (tall ? 7 : 3.4f));
                c.Rect(x, top, Px(tall ? 1.3f : 0.7f), Y(baseY) - top, O(tall ? red : red.Fade(0.7f)));
            }
            int lights = (int)((x1 - x0 + lightStep - lightW) / lightStep);
            float pad = (x1 - x0 - ((lights - 1) * lightStep + lightW)) / 2;
            for (int i = 0; i < lights; i++)
            {
                float t = lights > 1 ? i / (float)(lights - 1) : 0, lx = x0 + pad + i * lightStep, cy = lightY + lightH / 2;
                var col = alarm ? (blink ? Warn : Warn.Fade(0.35f))
                    : new Col((int)(LightA.R + (LightB.R - LightA.R) * t), (int)(LightA.G + (LightB.G - LightA.G) * t), (int)(LightA.B + (LightB.B - LightA.B) * t));
                Disc(lx + lightH / 2, cy, lightH, col); Disc(lx + lightW - lightH / 2, cy, lightH, col);
                Box(lx + lightH / 2, lightY, lx + lightW - lightH / 2, lightY + lightH, col);
            }
        }
        void Leader(string name, string value, float x0, float x1, float y, float pt, Col valueCol)
        {
            Label(name, x0, y, pt, Dim); Label(value, x1, y, pt, valueCol, Align.Right);
            float a = x0 + TW(name, pt) + 4, b = x1 - TW(value, pt) - 4;
            for (float x = a; x < b; x += 3.2f) c.Rect(X(x), Y(y + 2.5f), Px(0.9f), Px(0.9f), O(Grid));
        }

        var rows = SuitPanel.Rows(s, tab);
        string warning = null;
        foreach (var row in rows) if (row.Crit && warning == null) warning = row.Warning;
        if (warning == null && tab != 0) foreach (var row in SuitPanel.Rows(s, 0)) if (row.Crit && warning == null) warning = row.Warning;

        // ---- the plate: teal corner marks, a line under the header, the ruler and lights along the foot
        if (background) Box(6, 8, MW - 6, MH - 6, PanelBg);
        Brackets(6, 8, MW - 6, MH - 6, Trim, 9, 1.8f);
        Foot(14, MW - 14, warning != null);
        HLine(14, MW - 14, 38, Grid, 1);

        // ---- the header: the name, the tabs as words, the notice
        Box(16, 19, 20, 30, Accent); Box(22, 19, 24, 30, Accent);
        Label("SUIT", 30, 24.5f, 8.5f, Accent);
        for (int i = 0; i < TabNames.Length; i++)
        {
            float x0 = TabX + i * TabStep, mid = x0 + TabW / 2;
            bool sel = i == tab, over = i == SuitPanel.HoverTab && !sel;
            if (over) Box(x0, TabY0 + 2, x0 + TabW, TabY1 - 1, Off.Fade(0.7f));
            Label(TabNames[i], mid, 24.5f, 7.5f, sel ? Text : over ? Accent : Plan, Align.Center, TabW - 4);
            if (sel) HLine(x0 + 4, x0 + TabW - 4, 32, Accent, 1.8f);
        }
        if (warning != null)
        {
            string note = warning.Replace("WARNING - ", "");
            float nw = Math.Min(TW(note, 8), 250);
            Box(MW - 26 - nw, 16, MW - 23 - nw, 33, Yellow);
            if (blink) Label(note, MW - 16, 24.5f, 8, Yellow, Align.Right, 250);
        }
        else Label("ALL NOMINAL", MW - 16, 24.5f, 7.5f, Plan, Align.Right);

        // ---- left: the speed, then what is outside the suit
        Icon("retchev", 34, 76, 22, Accent);
        Label(SuitPanel.SpeedText(s.Speed), 150, 76, 24, Text, Align.Right, 96);
        Label("M/S", 154, 84, 7, Dim);
        bool air = s.EnvOxygen >= 0.5f, thin = s.EnvOxygen > 0.05f;
        string temp = string.IsNullOrEmpty(s.Temp) ? "--" : s.Temp;
        Leader("GRAVITY", s.Gravity.ToString("0.00", CultureInfo.InvariantCulture) + " g", 20, 176, 116, 7, Text);
        Leader("AIR OUTSIDE", air ? "good" : thin ? "thin" : "none", 20, 176, 136, 7, air ? Trim : thin ? Yellow : Warn);
        Leader("TEMPERATURE", temp.ToLowerInvariant(), 20, 176, 156, 7, temp == "OK" ? Trim : temp == "FREEZE" || temp == "BURN" ? Warn : Yellow);
        Leader("ANTENNA", s.Broadcasting ? ((int)Math.Round(s.AntennaRange)).ToString(CultureInfo.InvariantCulture) + " m" : "off", 20, 176, 176, 7, s.Broadcasting ? Text : Plan);
        VLine(190, 48, 198, Grid);

        // ---- middle: the tab's readings as block bars with a marker
        const float bx0 = 204, bx1 = 420;
        const int blocks = 27;
        float bw = (bx1 - bx0) / blocks;
        for (int i = 0; i < rows.Count && i < 4; i++)
        {
            var row = rows[i];
            float y = 66 + i * 36;
            var col = row.Crit ? Warn : Colour(row.Label);
            Label(row.Label, bx0, y - 9, 6.5f, row.Crit ? Warn : Dim);
            if (!row.Crit || blink) Label(row.Text ?? "", bx1, y - 9, 7.5f, row.Crit ? Warn : Text, Align.Right);
            int lit = row.Value > 0.004f ? Math.Max(1, (int)Math.Round(row.Value * blocks)) : 0;
            for (int b = 0; b < blocks; b++) Box(bx0 + b * bw, y, bx0 + (b + 1) * bw - 1.6f, y + 6, b < lit ? col : Well);
            float mx = bx0 + (bx1 - bx0) * row.Value;
            Box(mx - 1.2f, y - 3, mx + 1.2f, y + 9, Text);
        }
        VLine(434, 48, 198, Grid);

        // ---- right: the switches
        bool[] on = { s.Helmet, s.Jetpack, s.Dampeners, s.Broadcasting, s.Lights, s.Magboots };
        string[] key = { s.KeyHelmet, s.KeyJetpack, s.KeyDampers, s.KeyAntenna, s.KeyLights, null };
        for (int i = 0; i < GaugePanel.Switches; i++)
        {
            float x0 = SwX + i % 2 * SwStepX, y0 = SwY + i / 2 * SwStepY;
            bool lit = on[i], over = i == GaugePanel.HoverSwitch && i < GaugePanel.Clickable;
            if (over) Box(x0, y0, x0 + SwW, y0 + SwH, Off.Fade(0.6f));
            bool alert = s.DampAlert && i == 2;
            Brackets(x0, y0, x0 + SwW, y0 + SwH, alert ? SuitPanel.Alert(time) : lit ? Accent : Grid, 5, 1.4f);
            Icon(SwitchIcons[i], x0 + 15, y0 + 15, 20, alert ? SuitPanel.Alert(time) : lit ? Text : Plan);
            Label(SwitchNames[i], x0 + 28, y0 + 15.5f, 7, alert ? SuitPanel.Alert(time) : lit ? Text : Plan);
            var pill = alert ? SuitPanel.Alert(time) : lit ? Trim : Off;
            Disc(x0 + 13.5f, y0 + 33.5f, 11, pill); Disc(x0 + 28.5f, y0 + 33.5f, 11, pill); Box(x0 + 13.5f, y0 + 28, x0 + 28.5f, y0 + 39, pill);
            Disc(lit ? x0 + 28.5f : x0 + 13.5f, y0 + 33.5f, 7.5f, lit ? Ink : Dim);
            if (!string.IsNullOrEmpty(key[i]) && key[i].Length <= 3)
            {
                Brackets(x0 + 68, y0 + 25, x0 + 82, y0 + 39, Grid, 14, 0.8f);
                Label(key[i], x0 + 75, y0 + 32.5f, 6.5f, lit ? Text : Plan, Align.Center, 11);
            }
        }
    }
}
