using System;
using System.Collections.Generic;
using System.Globalization;

namespace ProtogenSuitHud;

/// <summary>
/// The third look: a systems panel. A header bar with the speed, a tall coloured column for each reading of the
/// tab with its value on a plate, the tabs as buttons down the right, and the state icons along the foot.
/// It shows the same pages as the cyan panel (SuitPanel.Rows); the SUIT page also gets a temperature column.
/// Laid out in the mock-up's units (640 x 400) and drawn at 0.7 of that. Game-free, so the preview tool draws it too.
/// </summary>
public static class DeckPanel
{
    private const float S = 0.7f, MW = 640, MH = 400;
    public const float W = MW * S, H = MH * S;

    private static readonly string[] TabNames = { "SUIT", "MED", "THRUST", "ENVIRO", "COM" };
    private static readonly string[] TabIcons = { "helmet", "med", "jetpack", "air", "signal" };
    private const float TabX0 = 482, TabX1 = 624, TabY = 50, TabH = 50, TabStep = 57;

    private static readonly Col Bg = new Col(6, 20, 24, 238), Plate = new Col(10, 30, 35), Edge = new Col(44, 150, 166), Cyan = new Col(96, 212, 226);
    private static readonly Col Dim = new Col(50, 104, 114), Amber = new Col(232, 150, 62), AmberBack = new Col(40, 30, 20), Ink = new Col(6, 22, 26);
    private static readonly Col White = new Col(236, 250, 252), Red = new Col(238, 78, 56), Well = new Col(12, 38, 44), PlateDark = new Col(8, 24, 28);

    /// <summary>The tab at a point in the panel's own units, or -1.</summary>
    public static int TabAt(float x, float y)
    {
        x /= S; y /= S;
        if (x < TabX0 || x > TabX1) return -1;
        for (int i = 0; i < TabNames.Length; i++)
            if (y >= TabY + i * TabStep && y <= TabY + i * TabStep + TabH) return i;
        return -1;
    }

    /// <summary>A column's colours, top and bottom, by what it reads.</summary>
    private static void Colours(string label, out Col top, out Col bottom)
    {
        switch (label)
        {
            case "OXY": case "AIR": top = new Col(230, 248, 250); bottom = new Col(62, 176, 206); break;
            case "H2O": case "H2": case "RAD": top = new Col(250, 196, 96); bottom = new Col(226, 70, 52); break;
            case "PWR": case "FOOD": top = new Col(236, 208, 164); bottom = new Col(196, 150, 98); break;
            case "HP": top = new Col(150, 226, 120); bottom = new Col(52, 150, 84); break;
            case "TEMP": case "SPD": top = new Col(250, 190, 96); bottom = new Col(232, 120, 44); break;
            default: top = new Col(150, 228, 236); bottom = new Col(40, 132, 150); break;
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
        void Outline(float x0, float y0, float x1, float y1, Col col, float w)
        {
            float l = X(x0), t = Y(y0), r = X(x1), b = Y(y1);
            c.Rect(l, t, r - l, w, O(col)); c.Rect(l, b - w, r - l, w, O(col)); c.Rect(l, t, w, b - t, O(col)); c.Rect(r - w, t, w, b - t, O(col));
        }
        void Label(string t, float x, float y, float pt, Col col, Align a = Align.Center, float maxW = 0)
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
        bool blink = (long)Math.Floor(time / 0.48) % 2 == 0;

        // ---- the plate and the header bar
        if (background) Box(4, 4, MW - 4, MH - 4, Bg);
        Outline(4, 4, MW - 4, MH - 4, background ? Edge : Edge.Fade(0.6f), Px(1.5f));
        Box(14, 14, MW - 14, 42, Cyan);
        Label("SUIT SYSTEMS", 26, 28.5f, 13, Ink, Align.Left);
        Label(SuitPanel.SpeedText(s.Speed) + " M/S", MW - 26, 28.5f, 13, Ink, Align.Right);

        // ---- the columns: the tab's readings, and on the SUIT page the temperature too
        var rows = SuitPanel.Rows(s, tab);
        if (tab == 0) rows.Add(new Row("TEMP", s.TempValue, string.IsNullOrEmpty(s.Temp) ? "--" : s.Temp, s.Temp == "FREEZE" || s.Temp == "BURN", "WARNING - TEMPERATURE EXTREME"));
        int n = Math.Max(1, rows.Count);
        const float areaX0 = 16, areaX1 = 470, gap = 6, colY0 = 70, colY1 = 328, strip = 4;
        float cw = (areaX1 - areaX0 - gap * (n - 1)) / n;
        string warning = null;
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            float x0 = areaX0 + i * (cw + gap), x1 = x0 + cw, mid = (x0 + x1) / 2;
            bool crit = row.Crit;
            if (crit && warning == null) warning = row.Warning;
            Box(x0, 50, x1, 66, Plate);
            Label(row.Label, mid, 58.5f, 9, crit ? Red : Cyan, Align.Center, cw - 8);
            Box(x0, colY0, x1, colY1, Well);
            Colours(row.Label, out var top, out var bottom);
            if (crit) { top = new Col(255, 150, 120); bottom = new Col(200, 40, 30); }
            float fillY = colY1 - (colY1 - colY0) * row.Value;
            if (row.Value > 0.004f)
            {
                // the fill, top colour to bottom colour over the column's whole height, in strips
                for (float y = fillY; y < colY1; y += strip)
                {
                    float y1 = Math.Min(colY1, y + strip), t = ((y + y1) / 2 - colY0) / (colY1 - colY0);
                    var col = new Col((int)(top.R + (bottom.R - top.R) * t), (int)(top.G + (bottom.G - top.G) * t), (int)(top.B + (bottom.B - top.B) * t));
                    if (Y(y1) > Y(y)) Box(x0, y, x1, y1, crit && !blink ? col.Fade(0.6f) : col);
                }
                c.Rect(X(x0), Y(fillY), X(x1) - X(x0), Px(1), O(White));
            }
            // the value, on its plate at the column's foot
            Box(x0 + 5, 286, x1 - 5, 322, PlateDark);
            Outline(x0 + 5, 286, x1 - 5, 322, crit ? Red : Edge, Px(1));
            if (!crit || blink) Label(row.Text ?? "", mid, 304.5f, 21, crit ? Red : White, Align.Center, cw - 20);
        }

        // ---- the tabs, down the right
        for (int i = 0; i < TabNames.Length; i++)
        {
            float y0 = TabY + i * TabStep, y1 = y0 + TabH;
            bool on = i == tab, over = i == SuitPanel.HoverTab && !on;
            if (on) Box(TabX0, y0, TabX1, y1, Amber);
            else { Box(TabX0, y0, TabX1, y1, over ? new Col(84, 58, 30) : AmberBack.Fade(background ? 1 : 0.7f)); Outline(TabX0, y0, TabX1, y1, Amber, Px(1.2f)); }
            var ink = on ? Ink : Amber;
            Icon(TabIcons[i], 506, y0 + 25, 30, ink);
            Label(TabNames[i], 530, y0 + 25.5f, 13, ink, Align.Left, 86);
        }

        // ---- the foot: a caption (or the warning), then the state icons with their keys
        Outline(14, 338, MW - 14, 386, warning != null ? Red : Dim, Px(1));
        if (warning == null) Label("EVA SUIT CONTROL", 26, 362.5f, 10, Cyan, Align.Left, 170);
        else if (blink) Label(warning.Replace("WARNING - ", ""), 26, 362.5f, 10, Red, Align.Left, 176);
        var icons = new List<KeyValuePair<string, bool>>(8);
        SuitPanel.Icons(s, icons);
        for (int i = 0; i < icons.Count; i++)
        {
            float cx = 232 + i * 50;
            var col = s.DampAlert && i == SuitPanel.DampIcon ? SuitPanel.Alert(time) : icons[i].Value ? Cyan : Dim;
            Icon(icons[i].Key, cx, 362, 30, col);
            string key = SuitPanel.IconKey(s, i);
            if (!string.IsNullOrEmpty(key) && key.Length <= 3) Label(key, cx + 15, 349, 8, col, Align.Left);
        }
    }
}
