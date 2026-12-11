using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace ProtogenSuitHud;

/// <summary>The plugin's settings, saved as key=value lines.</summary>
public sealed class SuitSettings
{
    public bool Enabled = true;
    /// <summary>The dark plate behind the panel. Off: the panel is drawn straight over the game view.</summary>
    public bool Background = true;
    /// <summary>Only while you walk or fly the suit, not while seated.</summary>
    public bool OnFootOnly = true;
    /// <summary>Hide when the game's own HUD is hidden.</summary>
    public bool HideWithGameHud = true;
    /// <summary>Leave out the game's own suit bars while the panel shows.</summary>
    public bool HideGameBars = true;
    /// <summary>1 = the mock-up's size (about 31 % of the screen's width at 16:9).</summary>
    /// <summary>The limits of the panel's size and of its place (the Size, Across and Down sliders).</summary>
    public const float MinScale = 0.5f, MaxScale = 2f, MinPlace = 0.05f;
    public float Scale = 1f;
    public float Opacity = 1f;
    /// <summary>Where the panel's bottom right corner sits, as a part of the screen (0 to 1).</summary>
    public float X = 0.985f, Y = 0.965f;
    public int Tab;
    /// <summary>The panel's look: an index into <see cref="Styles"/>.</summary>
    public int Style;
    public static readonly string[] Styles = { "Wrist panel (cyan)", "Red drum", "Systems panel (columns)", "Gauge panel (red frame)", "Lock reticle (Protogen)", "Route strip (Belter)" };

    /// <summary>Modifier keys held with a hotkey, as flags.</summary>
    public const int Ctrl = 1, Alt = 2, Shift = 4;
    /// <summary>The hotkeys, in this order.</summary>
    public static readonly string[] HotkeyNames = { "Open settings", "Background on / off", "Next tab", "Next style" };
    public const int KeySettings = 0, KeyBackground = 1, KeyTab = 2, KeyStyle = 3;
    /// <summary>Each hotkey's key (a Windows virtual key code, 0: none) and the modifiers held with it.
    /// Defaults: ' and = (keys the game binds nothing to), with Ctrl+Alt or Ctrl+Shift.</summary>
    public int[] Keys = { 222, 222, 187, 187 };
    public int[] Mods = { Ctrl | Alt, Ctrl | Shift, Ctrl | Alt, Ctrl | Shift };
    /// <summary>0: the mouse cursor is off for the panel. The key held for it is shared by the Protogen plugins (SharedCursor).</summary>
    public int CursorMods = Ctrl | Alt;

    public void ResetKeys()
    {
        var d = new SuitSettings();
        Keys = d.Keys; Mods = d.Mods; CursorMods = d.CursorMods;
    }

    public void Clamp()
    {
        Scale = Math.Max(MinScale, Math.Min(MaxScale, Scale));
        Opacity = Math.Max(0.2f, Math.Min(1f, Opacity));
        X = Math.Max(MinPlace, Math.Min(1f, X));
        Y = Math.Max(MinPlace, Math.Min(1f, Y));
        if (!SuitPanel.HasPage(Tab)) Tab = 0;
        if (Style < 0 || Style >= Styles.Length) Style = 0;
    }

    public static SuitSettings Load(string path)
    {
        var s = new SuitSettings();
        try
        {
            if (!File.Exists(path)) return s;
            foreach (var line in File.ReadAllLines(path))
            {
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string k = line.Substring(0, eq).Trim().ToLowerInvariant(), v = line.Substring(eq + 1).Trim();
                bool B() => v.Equals("true", StringComparison.OrdinalIgnoreCase) || v == "1" || v.Equals("on", StringComparison.OrdinalIgnoreCase);
                float F(float d) => float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var f) ? f : d;
                switch (k)
                {
                    case "enabled": s.Enabled = B(); break;
                    case "background": s.Background = B(); break;
                    case "onfootonly": s.OnFootOnly = B(); break;
                    case "hidewithgamehud": s.HideWithGameHud = B(); break;
                    case "hidegamebars": s.HideGameBars = B(); break;
                    case "scale": s.Scale = F(s.Scale); break;
                    case "opacity": s.Opacity = F(s.Opacity); break;
                    case "x": s.X = F(s.X); break;
                    case "y": s.Y = F(s.Y); break;
                    case "tab": s.Tab = (int)F(0); break;
                    case "style": s.Style = (int)F(0); break;
                    case "cursormods": s.CursorMods = (int)F(s.CursorMods) & 7; break;
                    default:
                        // key0=222;3 : the hotkey's key code and its modifier flags
                        if (k.StartsWith("key", StringComparison.Ordinal) && int.TryParse(k.Substring(3), out int hk) && hk >= 0 && hk < s.Keys.Length)
                        {
                            var parts = v.Split(';');
                            if (parts.Length == 2 && int.TryParse(parts[0], out int code) && int.TryParse(parts[1], out int mods) && code >= 0 && code < 256)
                            { s.Keys[hk] = code; s.Mods[hk] = mods & 7; }
                        }
                        break;
                }
            }
        }
        catch { }
        s.Clamp();
        return s;
    }

    public void Save(string path)
    {
        Clamp();
        var sb = new StringBuilder();
        string F(float f) => f.ToString("0.###", CultureInfo.InvariantCulture);
        sb.AppendLine("enabled=" + Enabled).AppendLine("background=" + Background).AppendLine("onfootonly=" + OnFootOnly)
          .AppendLine("hidewithgamehud=" + HideWithGameHud).AppendLine("hidegamebars=" + HideGameBars).AppendLine("scale=" + F(Scale)).AppendLine("opacity=" + F(Opacity))
          .AppendLine("x=" + F(X)).AppendLine("y=" + F(Y)).AppendLine("tab=" + Tab).AppendLine("style=" + Style)
          .AppendLine("cursormods=" + CursorMods);
        for (int i = 0; i < Keys.Length; i++) sb.AppendLine("key" + i + "=" + Keys[i] + ";" + Mods[i]);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllText(path, sb.ToString());
    }
}
