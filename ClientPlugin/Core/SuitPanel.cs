using System;
using System.Collections.Generic;
using System.Globalization;

namespace ProtogenSuitHud;

public struct Col
{
    public byte R, G, B, A;
    public Col(int r, int g, int b, int a = 255) { R = (byte)r; G = (byte)g; B = (byte)b; A = (byte)a; }
    public Col Fade(float k) => new Col(R, G, B, (int)Math.Max(0, Math.Min(255, A * k)));
}

public enum Align { Left, Center, Right }

/// <summary>What the panel draws with: the game's sprite renderer in game, GDI+ in the preview tool. Screen pixels.</summary>
public interface IHudCanvas
{
    void Rect(float x, float y, float w, float h, Col c);
    /// <summary>One line of text, px high, centred on cy.</summary>
    void Text(string text, float x, float cy, float px, Col c, Align align);
    float TextWidth(string text, float px);
    /// <summary>One of SuitArt's pictures (a white mask), tinted.</summary>
    void Image(string name, float x, float y, float w, float h, Col tint);
    void PushClip(float x, float y, float w, float h);
    void PopClip();
}

/// <summary>The suit's readings, as the panel shows them. Levels are 0 to 1.</summary>
public sealed class SuitState
{
    public float Oxygen = 1, Fuel = 1, Power = 1, Health = 1;
    /// <summary>The jetpack burns water (SDX2), not hydrogen.</summary>
    public bool Water;
    public bool Helmet, Lights, Jetpack, Dampeners, Magboots, Broadcasting;
    /// <summary>In a seat with the ship's dampeners off: every style shows its dampeners mark in blinking red.</summary>
    public bool DampAlert;
    /// <summary>The keys that switch them, as the game names them ("J"), or empty when not bound.</summary>
    public string KeyHelmet = "", KeyJetpack = "", KeyDampers = "", KeyAntenna = "", KeyLights = "";
    /// <summary>Oxygen in the air outside the suit.</summary>
    public float EnvOxygen;
    /// <summary>Gravity in g, speed in m/s, antenna range in m.</summary>
    public float Gravity, Speed, AntennaRange;
    /// <summary>The gravity dial, as the game's: where gravity points on the screen (X right, Y down) and how much
    /// of the dial is filled (0 looking straight up from it, 0.5 level, 1 looking straight down it).</summary>
    public float GravX, GravY = 1, GravFill = 0.5f;
    /// <summary>Outside temperature: 0 coldest to 1 hottest, and its short name.</summary>
    public float TempValue = 0.5f;
    public string Temp = "OK";
    /// <summary>Below 0: the world has no such stat.</summary>
    public float Food = -1, Radiation = -1;
    /// <summary>Movement keys held: X right (+) / left (-), Y up (+) / down (-).</summary>
    public int MoveX, MoveY;
}

public struct Row
{
    public string Label, Text, Warning;
    public float Value;
    public bool Crit;
    public Row(string label, float value, string text, bool crit = false, string warning = null)
    { Label = label; Value = Math.Max(0, Math.Min(1, value)); Text = text; Crit = crit; Warning = warning; }
}

/// <summary>
/// The suit HUD panel: a row of state icons, tabs, and up to four bars with a warning row for a critical one.
/// Drawn in the mock-up's units (560 x 260), scaled by k. Game-free, so the preview tool draws it too.
/// </summary>
public static class SuitPanel
{
    public const float W = 560, H = 260;
    /// <summary>A level under this is critical.</summary>
    public const float Low = 0.1f;

    public static readonly string[] Tabs = { "SUIT", "MED", "THRUST", "ENVIRO", "COM1", "COM2" };
    /// <summary>COM2 has no page yet: it is drawn dim and skipped.</summary>
    public static bool HasPage(int tab) => tab >= 0 && tab < 5;

    public static int NextTab(int tab, int step)
    {
        for (int i = 0; i < Tabs.Length; i++)
        {
            tab = ((tab + step) % Tabs.Length + Tabs.Length) % Tabs.Length;
            if (HasPage(tab)) return tab;
        }
        return 0;
    }

    private static readonly Col Cyan = new Col(150, 225, 235), Dim = new Col(80, 140, 155), Yellow = new Col(245, 200, 60);
    private static readonly Col Back = new Col(8, 10, 12, 235), Frame = new Col(40, 46, 52), TabText = new Col(205, 215, 220);
    private static readonly Col Track = new Col(60, 70, 76), Tick = new Col(110, 125, 130), Marker = new Col(240, 120, 60);
    private static readonly Col FillBase = new Col(74, 98, 108), FillNoise = new Col(185, 235, 255), WarnBlock = new Col(200, 150, 40);
    private static readonly Col TabOn = new Col(30, 60, 70);

    private static string Pct(float v) => ((int)Math.Round(Math.Max(0, Math.Min(1, v)) * 100)).ToString(CultureInfo.InvariantCulture) + "%";
    private static Row Level(string label, float v, string what) => new Row(label, v, Pct(v), v < Low, "WARNING - " + what + " CRITICAL");
    private static Row Switch(string label, bool on) => new Row(label, on ? 1 : 0, on ? "ON" : "OFF");

    /// <summary>The rows of a tab's page (four at most).</summary>
    public static List<Row> Rows(SuitState s, int tab)
    {
        var r = new List<Row>(4);
        string fuel = s.Water ? "H2O" : "H2";
        switch (tab)
        {
            case 1:
                r.Add(Level("HP", s.Health, "HEALTH"));
                if (s.Food >= 0) r.Add(Level("FOOD", s.Food, "FOOD LEVELS"));
                if (s.Radiation >= 0) r.Add(new Row("RAD", s.Radiation, Pct(s.Radiation), s.Radiation > 0.75f, "WARNING - RADIATION DOSE HIGH"));
                r.Add(Level("OXY", s.Oxygen, "OXYGEN LEVELS"));
                break;
            case 2:
                r.Add(Level(fuel, s.Fuel, "PROPELLANT"));
                r.Add(new Row("SPD", s.Speed / 100f, ((int)Math.Round(s.Speed)).ToString(CultureInfo.InvariantCulture) + " m/s"));
                r.Add(Switch("JET", s.Jetpack));
                r.Add(Switch("DAMP", s.Dampeners));
                break;
            case 3:
                r.Add(new Row("AIR", s.EnvOxygen, Pct(s.EnvOxygen), s.EnvOxygen < Low && !s.Helmet, "WARNING - NO AIR, CLOSE HELMET"));
                r.Add(new Row("GRAV", s.Gravity, s.Gravity.ToString("0.00", CultureInfo.InvariantCulture) + " g"));
                r.Add(new Row("TEMP", s.TempValue, s.Temp, s.Temp != "OK" && s.Temp != "COLD" && s.Temp != "HOT", "WARNING - TEMPERATURE EXTREME"));
                r.Add(Switch("SEAL", s.Helmet));
                break;
            case 4:
                r.Add(Switch("ANT", s.Broadcasting));
                r.Add(new Row("RNG", s.AntennaRange / 500f, ((int)Math.Round(s.AntennaRange)).ToString(CultureInfo.InvariantCulture) + " m"));
                r.Add(Level("PWR", s.Power, "SUIT POWER"));
                break;
            default:
                r.Add(Level("OXY", s.Oxygen, "OXYGEN LEVELS"));
                r.Add(Level(fuel, s.Fuel, "PROPELLANT"));
                r.Add(Level("PWR", s.Power, "SUIT POWER"));
                r.Add(Level("HP", s.Health, "HEALTH"));
                break;
        }
        return r;
    }

    /// <summary>The tab under the mouse cursor (drawn lit), or -1.</summary>
    public static int HoverTab = -1;

    /// <summary>The tab (one with a page) at a point in the panel's own units, or -1.</summary>
    public static int TabAt(float x, float y)
    {
        if (y < 44 || y > 74) return -1;
        for (int i = 0; i < Tabs.Length; i++)
            if (HasPage(i) && x >= 14 + i * 89 && x <= 14 + i * 89 + 84) return i;
        return -1;
    }

    /// <summary>Speed as the game shows it: two decimals under 100 m/s, then one, then none.</summary>
    public static string SpeedText(float v)
    {
        v = Math.Max(0, v);
        return v.ToString(v < 99.995f ? "0.00" : v < 999.95f ? "0.0" : "0", CultureInfo.InvariantCulture);
    }

    /// <summary>The colour of an alert mark (the ship's dampeners off): red, blinking between bright and dim.</summary>
    internal static Col Alert(double time) => (long)Math.Floor(time / 0.48) % 2 == 0 ? new Col(255, 48, 48) : new Col(255, 48, 48, 130);
    /// <summary>The icon row's place of the dampeners.</summary>
    internal const int DampIcon = 2;

    /// <summary>The icon row (right of the speed readout), left to right: picture and whether it is lit.</summary>
    internal static void Icons(SuitState s, List<KeyValuePair<string, bool>> into)
    {
        void I(string n, bool on) => into.Add(new KeyValuePair<string, bool>(n, on));
        I("helmet", s.Helmet); I("boots", s.Magboots); I("dampers", s.Dampeners); I("air", s.EnvOxygen >= 0.5f);
        I("signal", s.Broadcasting); I("jetpack", s.Jetpack); I("lamp", s.Lights); I("gravity", s.Gravity > 0.05f);
    }

    /// <summary>The key that switches the icon row's i-th state, or null when it has none.</summary>
    internal static string IconKey(SuitState s, int i) =>
        i == 0 ? s.KeyHelmet : i == 2 ? s.KeyDampers : i == 4 ? s.KeyAntenna : i == 5 ? s.KeyJetpack : i == 6 ? s.KeyLights : null;

    /// <summary>Draws the panel with its top left at (ox, oy). background: the dark plate behind it, or nothing.</summary>
    public static void Draw(IHudCanvas c, float ox, float oy, float k, SuitState s, int tab, bool background, float opacity, double time)
    {
        if (s == null || k <= 0) return;
        float X(float v) => (float)Math.Round(ox + v * k);
        float Y(float v) => (float)Math.Round(oy + v * k);
        float lw = Math.Max(1, (float)Math.Round(1.4f * k));
        Col O(Col col) => col.Fade(opacity);
        void Box(float x0, float y0, float x1, float y1, Col col) => c.Rect(X(x0), Y(y0), X(x1) - X(x0), Y(y1) - Y(y0), O(col));
        void HLine(float x0, float x1, float y, Col col, float w) => c.Rect(X(x0), Y(y), X(x1) - X(x0) + w, w, O(col));
        void VLine(float x, float y0, float y1, Col col, float w) => c.Rect(X(x), Y(y0), w, Y(y1) - Y(y0) + w, O(col));
        void Outline(float x0, float y0, float x1, float y1, Col col, float w)
        { HLine(x0, x1, y0, col, w); HLine(x0, x1, y1, col, w); VLine(x0, y0, y1, col, w); VLine(x1, y0, y1, col, w); }
        // a tab outline: top bar, both sides, and short ticks at the bottom's ends
        void Bracket(float x0, float y0, float x1, float y1, Col col)
        { HLine(x0, x1, y0, col, lw); VLine(x0, y0, y1, col, lw); VLine(x1, y0, y1, col, lw); HLine(x0, x0 + 12, y1, col, lw); HLine(x1 - 12, x1, y1, col, lw); }
        void Label(string t, float x, float y, float px, Col col, float maxW)
        {
            float size = px * k, w = c.TextWidth(t, size);
            if (w > maxW * k && w > 0) size *= maxW * k / w;
            c.Text(t, X(x), Y(y), size, O(col), Align.Center);
        }

        if (background)
        {
            Box(0, 0, W, H, Back);
            Outline(0, 0, W, H, Frame, Math.Max(1, (float)Math.Round(2 * k)));
        }

        // ---- speed (top left), then the icons
        c.Text(SpeedText(s.Speed), X(132), Y(25), 30 * k, O(Cyan), Align.Right);
        c.Text("M/S", X(140), Y(28), 15 * k, O(Dim), Align.Left);
        VLine(191, 14, 34, background ? Frame : Dim.Fade(0.6f), Math.Max(1, (float)Math.Round(k)));
        var icons = new List<KeyValuePair<string, bool>>(8);
        Icons(s, icons);
        for (int i = 0; i < icons.Count; i++)
        {
            float x = 220 + i * 44, y = 24, half = 16 * k;
            bool alert = s.DampAlert && i == DampIcon;
            c.Image(icons[i].Key, X(x) - half, Y(y) - half, half * 2, half * 2, O(alert ? Alert(time) : icons[i].Value ? Cyan : Dim.Fade(0.75f)));
            // the key that switches it, small at the icon's top right
            string key = IconKey(s, i);
            if (!string.IsNullOrEmpty(key) && key.Length <= 3) c.Text(key, X(x + 16), Y(11), 11 * k, O(alert ? Alert(time) : icons[i].Value ? Cyan : Dim), Align.Left);
        }

        // ---- tabs
        for (int i = 0; i < Tabs.Length; i++)
        {
            float x0 = 14 + i * 89, x1 = x0 + 84;
            bool on = i == tab, page = HasPage(i), over = i == HoverTab && page;
            if (on || over) Box(x0, 46, x1, 72, TabOn.Fade((background ? 1 : 0.7f) * (on ? 1 : 0.55f)));
            Bracket(x0, 46, x1, 72, on || over ? Cyan : page ? Dim : Dim.Fade(0.45f));
            Label(Tabs[i], (x0 + x1) / 2, 59.5f, 17, on ? Cyan : page ? TabText : TabText.Fade(0.4f), 76);
        }

        // ---- rows
        var rows = Rows(s, tab);
        bool blink = (long)Math.Floor(time / 0.48) % 2 == 0;
        int noise = (int)((long)Math.Floor(time * 8) % SuitArt.NoiseFrames);
        for (int r = 0; r < rows.Count && r < 4; r++)
        {
            var row = rows[r];
            float y = 86 + r * 42;
            var col = row.Crit ? Yellow : Cyan;
            Bracket(14, y, 96, y + 30, col);
            Label(row.Label, 55, y + 15, 17, col, 72);

            const float bx0 = 106, bx1 = 448;
            if (!background) Box(bx0, y + 3, bx1, y + 27, new Col(8, 10, 12, 110));
            Outline(bx0, y + 3, bx1, y + 27, Track, Math.Max(1, (float)Math.Round(k)));
            float t1 = Math.Max(1, (float)Math.Round(k));
            for (int n = 0; n < 64; n++)
            {
                float tx = bx0 + 6 + n * (bx1 - bx0 - 12) / 63f;
                c.Rect(X(tx), Y(y + 5), t1, Math.Max(1, (float)Math.Round((n % 8 == 0 ? 4 : 2) * k)), O(Tick));
            }
            float fx = bx0 + 2 + (bx1 - bx0 - 4) * row.Value;
            if (row.Value > 0.002f)
            {
                float fx0 = X(bx0 + 2), fy0 = Y(y + 4.5f), fh = Y(y + 26) - fy0, fw = X(fx) - fx0;
                c.Rect(fx0, fy0, fw, fh, O(FillBase));
                c.PushClip(fx0, fy0, fw, fh);
                c.Image(SuitArt.Noise(noise), fx0, fy0, X(bx1 - 2) - fx0, fh, O(FillNoise));
                c.PopClip();
            }
            VLine(fx, y + 3, y + 27, Marker, Math.Max(1, (float)Math.Round(1.7f * k)));

            Bracket(458, y, 544, y + 30, col);
            Label(row.Text, 501, y + 15, 18, col, 76);

            if (row.Crit)
            {
                Outline(8, y - 4, 552, y + 34, Yellow, Math.Max(1, (float)Math.Round(2 * k)));
                Box(bx0 + 2, y + 4, bx0 + 26, y + 26, WarnBlock);
                if (blink && !string.IsNullOrEmpty(row.Warning)) Label(row.Warning, (bx0 + bx1) / 2 + 12, y + 15.5f, 18, Yellow, bx1 - bx0 - 44);
            }
        }
    }
}
