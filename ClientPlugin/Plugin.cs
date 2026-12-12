using System;
using System.Diagnostics;
using System.IO;
using HarmonyLib;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.Gui;
using Sandbox.Game.GUI;
using VRage.Game.ObjectBuilders.Definitions;
using Sandbox.Game.World;
using Sandbox.Graphics;
using Sandbox.Graphics.GUI;
using Sandbox.ModAPI;
using VRage.FileSystem;
using VRage.Input;
using VRage.Plugins;
using VRage.Utils;

namespace ProtogenSuitHud;

/// <summary>
/// Protogen Systems Suit HUD: a suit readout panel on the HUD while you are on foot (state icons, tabs, and bars for
/// oxygen, propellant, suit power and health with a warning row when one is critical). With a dark plate behind it or
/// drawn straight over the game view. Client side, read only: nothing is sent to the server.
/// </summary>
// ReSharper disable once UnusedType.Global
public class Plugin : IPlugin
{
    public const string Id = "ProtogenSuitHud";
    private static readonly Stopwatch clock = Stopwatch.StartNew();
    private static readonly GameCanvas canvas = new GameCanvas();
    private static DateTime nextThrottled;
    private static Harmony harmony;
    private static SuitState state;
    private static double nextRead;
    private static bool artReady;

    public static double Now => clock.Elapsed.TotalSeconds;
    public static SuitSettings Settings { get; private set; } = new SuitSettings();
    private static string SettingsPath => Path.Combine(MyFileSystem.UserDataPath ?? "", "Storage", Id + ".ini");
    private static string ArtFolder => Path.Combine(MyFileSystem.UserDataPath ?? "", "Storage", Id);

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    public void Init(object gameInstance)
    {
        Settings = SuitSettings.Load(SettingsPath);
        try
        {
            SuitArt.Write(ArtFolder);
            canvas.ArtFolder = ArtFolder;
            artReady = true;
        }
        catch (Exception e) { Log("can't write the panel's pictures, nothing will draw: " + e.Message); }
        // the patches go on at the first Update, see Patch()
        SharedCursor.Listen(Id, PanelMouse.Input);
        try
        {
            hudAreas = new HudAreasApi("Suit HUD", MyAreas, "Suit HUD settings: drag it in the preview, or hold the cursor key and drag it", null, MoveArea);
            hudAreas.Load();
            HudAreasVanilla.Load();        // the game's own HUD parts, unless another plugin already lists them
        }
        catch (Exception e) { Log("can't share the panel's place with the other plugins: " + e.Message); }
    }

    // All three patches are on methods the game draws with every frame. Patching one makes Harmony compile it at once,
    // and on .NET 10 the JIT then copies the small game methods it calls into it. A plugin whose Init runs after this
    // one and patches such a small method (a skybox or backdrop changer does) would find its patch never runs in that
    // copy. So the patches go on at the first Update, when every plugin's Init has run and their patched methods are
    // already marked as not to be copied in.
    private void Patch()
    {
        patched = true;
        try
        {
            harmony = new Harmony(Id);
            harmony.PatchAll(typeof(Plugin).Assembly);
        }
        catch (Exception e) { Log("patching failed, the panel will not draw: " + e); }
    }

    private bool patched;

    public void Update()
    {
        if (!patched) Patch();
        try
        {
            if (saveMoveAt > 0 && Now >= saveMoveAt) { saveMoveAt = 0; SaveSettings(); }
            if (MySession.Static == null) { state = null; TrueVelocity.Reset(); return; }
            CheckHotkeys();
            if (!SharedCursor.Offer(PanelMouse.Enabled)) PanelMouse.Idle();
            if (Now < nextRead)
            {
                // the gravity dial turns with you: every frame
                var c = MySession.Static.LocalCharacter;
                if (state != null && c != null && !c.Closed && Settings.Style == 1) SuitReader.ReadDial(c, state);
                return;
            }
            nextRead = Now + 0.1;
            var ch = MySession.Static.LocalCharacter;
            state = ch == null || ch.IsDead || ch.Closed ? null : SuitReader.Read(ch);
        }
        catch (Exception e) { state = null; nextRead = Now + 5; LogThrottled("update failed: " + e); }
    }

    private static HudAreasApi hudAreas;
    private static readonly System.Collections.Generic.List<VRage.MyTuple<string, VRageMath.Vector4, bool>> areas =
        new System.Collections.Generic.List<VRage.MyTuple<string, VRageMath.Vector4, bool>>(1);

    /// <summary>Where the other plugins draw on the HUD (HudAreasApi.cs), for the settings' preview.</summary>
    internal static HudAreasApi HudAreas => hudAreas;

    private const string AreaName = "Suit panel";
    /// <summary>When to save a move another plugin made (0: nothing to save).</summary>
    private static double saveMoveAt;

    /// <summary>
    /// Another plugin (Virtual Displays' HUD tab, where the whole HUD is laid out) puts the panel at a rectangle, fractions
    /// of the display. The panel keeps its shape: the size comes from the rectangle's height, within the Size slider's
    /// limits, and its top left corner is put where asked. Saved once the dragging stops.
    /// </summary>
    private static void MoveArea(string name, VRageMath.Vector4 r)
    {
        if (name != AreaName || float.IsNaN(r.X + r.Y + r.Z + r.W) || !(r.Z > 0 && r.W > 0)) return;
        var screen = MyGuiManager.GetFullscreenRectangle();
        if (screen.Width <= 0 || screen.Height <= 0) return;
        var s = Settings;
        PanelSize(s.Style, out float pw, out float ph);
        float scale = VRageMath.MathHelper.Clamp(r.W * 1000f / ph, SuitSettings.MinScale, SuitSettings.MaxScale);
        s.Scale = scale;
        s.X = VRageMath.MathHelper.Clamp(r.X + pw * scale / 1000f * screen.Height / screen.Width, SuitSettings.MinPlace, 1f);
        s.Y = VRageMath.MathHelper.Clamp(r.Y + ph * scale / 1000f, SuitSettings.MinPlace, 1f);
        saveMoveAt = Now + 0.5;
        SettingsScreen.Refresh();
    }

    /// <summary>The panel for the other plugins' previews: where it is on the display (fractions) and whether it is drawn now.</summary>
    private static System.Collections.Generic.List<VRage.MyTuple<string, VRageMath.Vector4, bool>> MyAreas()
    {
        areas.Clear();
        try
        {
            var screen = MyGuiManager.GetFullscreenRectangle();
            if (screen.Width <= 0 || screen.Height <= 0) return areas;
            var r = PanelRect();
            areas.Add(VRage.MyTuple.Create(AreaName, new VRageMath.Vector4((r.X - screen.X) / screen.Width, (r.Y - screen.Y) / screen.Height,
                r.Width / screen.Width, r.Height / screen.Height), state != null && Showing));
        }
        catch { areas.Clear(); }
        return areas;
    }

    /// <summary>The modifier keys held now, as SuitSettings flags.</summary>
    internal static int HeldMods(IMyInput input) =>
        (input.IsAnyCtrlKeyPressed() ? SuitSettings.Ctrl : 0) | (input.IsAnyAltKeyPressed() ? SuitSettings.Alt : 0) | (input.IsAnyShiftKeyPressed() ? SuitSettings.Shift : 0);

    /// <summary>Modifier flags as text: "Ctrl+Alt".</summary>
    internal static string ModText(int mods)
    {
        string t = "";
        if ((mods & SuitSettings.Ctrl) != 0) t += "Ctrl+";
        if ((mods & SuitSettings.Alt) != 0) t += "Alt+";
        if ((mods & SuitSettings.Shift) != 0) t += "Shift+";
        return t.TrimEnd('+');
    }

    /// <summary>A hotkey as text: "Ctrl+Alt+'", or "not set".</summary>
    internal static string KeyText(int hotkey)
    {
        var s = Settings;
        if (hotkey < 0 || hotkey >= s.Keys.Length || s.Keys[hotkey] == 0) return "not set";
        string name = null;
        try { name = MyInput.Static?.GetKeyName((MyKeys)(byte)s.Keys[hotkey]); } catch { }
        if (string.IsNullOrEmpty(name)) name = ((MyKeys)(byte)s.Keys[hotkey]).ToString();
        string mods = ModText(s.Mods[hotkey]);
        return mods.Length > 0 ? mods + "+" + name : name;
    }

    /// <summary>Hotkeys, as set on the settings window's Keys tab. The defaults are on keys the game binds nothing
    /// to (its controls fire whatever modifiers are held). A hotkey fires only with exactly its modifiers held.</summary>
    private static void CheckHotkeys()
    {
        var input = MyInput.Static;
        if (input == null || SettingsScreen.IsOpen) return;
        if (MyAPIGateway.Gui?.ChatEntryVisible ?? false) return;
        var focus = MyScreenManager.GetScreenWithFocus();
        if (!(focus is MyGuiScreenGamePlay) && focus?.GetFriendlyName() != SharedCursor.Name) return;
        var s = Settings;
        int mods = HeldMods(input), hit = -1;
        for (int i = 0; i < s.Keys.Length && hit < 0; i++)
            if (s.Keys[i] != 0 && s.Mods[i] == mods && input.IsNewKeyPressed((MyKeys)(byte)s.Keys[i])) hit = i;
        if (hit < 0) return;
        switch (hit)
        {
            case SuitSettings.KeySettings: SettingsScreen.Open(); return;
            case SuitSettings.KeyBackground: s.Background = !s.Background; break;
            case SuitSettings.KeyTab: s.Tab = SuitPanel.NextTab(s.Tab, 1); break;
            default: s.Style = (s.Style + 1) % SuitSettings.Styles.Length; break;
        }
        SaveSettings();
    }

    /// <summary>The panel on the screen, in pixels.</summary>
    internal static VRageMath.RectangleF PanelRect()
    {
        var s = Settings;
        var screen = MyGuiManager.GetFullscreenRectangle();
        float k = screen.Height / 1000f * s.Scale;
        PanelSize(s.Style, out float pw, out float ph);
        return new VRageMath.RectangleF(screen.X + screen.Width * s.X - pw * k, screen.Y + screen.Height * s.Y - ph * k, pw * k, ph * k);
    }

    /// <summary>A style's size in its own units.</summary>
    internal static void PanelSize(int style, out float w, out float h)
    {
        switch (style)
        {
            case 1: w = RedPanel.W; h = RedPanel.H; break;
            case 2: w = DeckPanel.W; h = DeckPanel.H; break;
            case 3: w = GaugePanel.W; h = GaugePanel.H; break;
            case 4: w = ReticlePanel.W; h = ReticlePanel.H; break;
            case 5: w = StripPanel.W; h = StripPanel.H; break;
            default: w = SuitPanel.W; h = SuitPanel.H; break;
        }
    }

    /// <summary>A point on the screen (pixels) in the panel's own units. False when the panel has no size.</summary>
    private static bool ToPanel(float x, float y, out float px, out float py)
    {
        var s = Settings;
        px = py = 0;
        var screen = MyGuiManager.GetFullscreenRectangle();
        float k = screen.Height / 1000f * s.Scale;
        if (k <= 0) return false;
        PanelSize(s.Style, out float pw, out float ph);
        px = (x - (screen.X + screen.Width * s.X - pw * k)) / k; py = (y - (screen.Y + screen.Height * s.Y - ph * k)) / k;
        return true;
    }

    /// <summary>The switch of the gauge, reticle or strip panel at a point on the screen (pixels), or -1.</summary>
    internal static int SwitchAt(float x, float y) =>
        Settings.Style >= 3 && ToPanel(x, y, out float px, out float py)
            ? (Settings.Style == 5 ? StripPanel.SwitchAt(px, py) : Settings.Style == 4 ? ReticlePanel.SwitchAt(px, py) : GaugePanel.SwitchAt(px, py)) : -1;

    /// <summary>Flips one of the suit's switches (GaugePanel's order), the way the game's own key does.</summary>
    internal static void ToggleSwitch(int i)
    {
        try
        {
            var c = MySession.Static?.ControlledEntity;
            if (!(c is MyCharacter)) return;
            switch (i)
            {
                case 0: c.SwitchHelmet(); break;
                case 1: c.SwitchThrusts(); break;
                case 2: c.SwitchDamping(); break;
                case 3: c.SwitchBroadcasting(); break;
                case 4: c.SwitchLights(); break;
                default: return;
            }
            nextRead = 0;                       // show the new state at once
        }
        catch (Exception e) { LogThrottled("switch failed: " + e.Message); }
    }

    /// <summary>The tab of the panel (a style with tabs) at a point on the screen (pixels), or -1.</summary>
    internal static int TabAt(float x, float y)
    {
        var s = Settings;
        if (s.Style == 1 || !ToPanel(x, y, out float px, out float py)) return -1;
        return s.Style == 5 ? StripPanel.TabAt(px, py) : s.Style == 4 ? ReticlePanel.TabAt(px, py) : s.Style == 3 ? GaugePanel.TabAt(px, py) : s.Style == 2 ? DeckPanel.TabAt(px, py) : SuitPanel.TabAt(px, py);
    }

    /// <summary>True while you control your character directly (not a seat, cockpit or remote).</summary>
    internal static bool OnFoot => MySession.Static?.ControlledEntity is MyCharacter;

    /// <summary>True while the panel is on the screen (the settings, a living character, on foot, the game's HUD up).</summary>
    internal static bool Showing => HiddenReason == null;

    /// <summary>Why the panel is not on the screen now (for the settings window), or null while it shows.</summary>
    internal static string HiddenReason
    {
        get
        {
            var s = Settings;
            if (!s.Enabled) return "\"Suit HUD on\" is off";
            if (!artReady) return "its pictures could not be written (see the game log)";
            if (MySession.Static == null) return "no world is loaded";
            if (state == null) return "you have no living character";
            if (MyHud.CutsceneHud) return "a cutscene is playing";
            if (EmpScramble) return "an EMP is scrambling the HUD";
            if (s.HideWithGameHud && (!MyHud.IsVisible || MyHud.MinimalHud || MyHud.IsHudMinimal)) return "the game's HUD is hidden or minimal";
            if (s.OnFootOnly && !(MySession.Static.ControlledEntity is MyCharacter)) return "you are in a seat and \"Only on foot\" is on";
            // last, so this reason means the panel would show but for the map (see HidingGameBars)
            if (StarMapSignal.MapOpen) return MapReason;
            return null;
        }
    }

    // the Star Map mod is still in development and not released; nothing sends its signal until it is
    private const string MapReason = "the Star Map mod's full-screen map is open";

    /// <summary>
    /// The game's suit bars and gravity dial are left out: while the panel shows, and also while it is only away for
    /// the Star Map mod's full-screen map, so they don't come back over that map.
    /// </summary>
    internal static bool HidingGameBars
    {
        get
        {
            if (!Settings.HideGameBars) return false;
            var why = HiddenReason;
            return why == null || ReferenceEquals(why, MapReason);
        }
    }

    private static bool noEmpCheck;

    /// <summary>
    /// True while the game scrambles the HUD's readings (an EMP on your suit or the grid you sit on). The panel reads
    /// the suit directly, so it would show the true values: it goes instead, and with it the hiding of the game's own
    /// suit HUD, which then shows its scrambled readings as for any other player.
    /// </summary>
    internal static bool EmpScramble
    {
        get
        {
            if (noEmpCheck) return false;
            try { return EmpActive(); }
            // a game version from before the EMP effect has no such class
            catch (Exception e) when (e is TypeLoadException || e is MissingMemberException) { noEmpCheck = true; return false; }
        }
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static bool EmpActive() => MyHudEmpDistortion.IsActive;

    /// <summary>
    /// True while a menu or window is open over the game view (the pause menu, Pulsar's plugin list, the terminal, the
    /// 3D Star Map plugin's full-screen map): the
    /// panel is not drawn then, it would lie over the menu's buttons. The game view itself, the shared mouse cursor, chat
    /// and the plugin's own settings window (which shows the panel behind it) don't count.
    /// </summary>
    private static bool UnderMenu
    {
        get
        {
            var focus = MyScreenManager.GetScreenWithFocus();
            if (focus == null || focus is MyGuiScreenGamePlay || focus is SettingsScreen) return false;
            // chat by how its name ends, so a plugin's own chat window counts too (the game's is "MyGuiScreenChat",
            // the Better Side Chat plugin's is "Better Side Chat"), but a chat plugin's settings window
            // ("ChatFilterConfig") is a menu like any other
            string name = focus.GetFriendlyName() ?? "";
            return name != SharedCursor.Name && !name.TrimEnd().EndsWith("chat", StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>Draws the panel (from the game screen's Draw).</summary>
    internal static void Draw()
    {
        var s = Settings;
        var st = state;
        if (st == null || !Showing || UnderMenu) return;
        var screen = MyGuiManager.GetFullscreenRectangle();
        DrawAt(canvas, screen.X + screen.Width * s.X, screen.Y + screen.Height * s.Y, screen.Height / 1000f * s.Scale, st);
    }

    /// <summary>
    /// Draws the panel with its bottom right corner at (right, bottom). The panel is laid out (text measured, strings
    /// built) only when something it is drawn from changed: the suit's readings (a new state ten times a second), the
    /// settings, its place, the cursor's highlight, or a step of its blink. In between the recorded sprites are replayed.
    /// </summary>
    internal static void DrawAt(GameCanvas c, float right, float bottom, float k, SuitState st)
    {
        var s = Settings;
        double now = Now;
        var key = new PanelKey
        {
            State = st, Style = s.Style, Tab = s.Tab, Background = s.Background, Opacity = s.Opacity, Right = right, Bottom = bottom, K = k,
            HoverTab = SuitPanel.HoverTab, HoverSwitch = GaugePanel.HoverSwitch,
            Blink = (long)Math.Floor(now / 0.48),
            // the cyan panel's warning static has its own, faster step
            Noise = s.Style == 0 ? (long)Math.Floor(now * 8) : 0,
        };
        // the red drum's gravity dial turns with you, between reads of the suit
        if (s.Style == 1) { key.GravX = st.GravX; key.GravY = st.GravY; key.GravFill = st.GravFill; }
        if (!c.Has(ref key))
        {
            c.Begin();
            try { Layout(c, right, bottom, k, st, now); }
            catch { c.Drop(); throw; }
            c.End(ref key);
        }
        c.Replay();
    }

    private static void Layout(GameCanvas c, float right, float bottom, float k, SuitState st, double now)
    {
        var s = Settings;
        if (s.Style == 5) StripPanel.Draw(c, right - StripPanel.W * k, bottom - StripPanel.H * k, k, st, s.Tab, s.Background, s.Opacity, now);
        else if (s.Style == 4) ReticlePanel.Draw(c, right - ReticlePanel.W * k, bottom - ReticlePanel.H * k, k, st, s.Tab, s.Background, s.Opacity, now);
        else if (s.Style == 3) GaugePanel.Draw(c, right - GaugePanel.W * k, bottom - GaugePanel.H * k, k, st, s.Tab, s.Background, s.Opacity, now);
        else if (s.Style == 2) DeckPanel.Draw(c, right - DeckPanel.W * k, bottom - DeckPanel.H * k, k, st, s.Tab, s.Background, s.Opacity, now);
        else if (s.Style == 1) RedPanel.Draw(c, right - RedPanel.W * k, bottom - RedPanel.H * k, k, st, s.Background, s.Opacity, now);
        else SuitPanel.Draw(c, right - SuitPanel.W * k, bottom - SuitPanel.H * k, k, st, s.Tab, s.Background, s.Opacity, now);
    }

    public void Dispose()
    {
        SharedCursor.Unlisten(Id);
        try { hudAreas?.Unload(); } catch { }
        // a move from another plugin's layout view is saved half a second later, from Update: don't lose one made just before the game closes
        if (saveMoveAt > 0) { saveMoveAt = 0; try { SaveSettings(); } catch { } }
        TrueVelocity.Reset();
        StarMapSignal.Unlisten();
        try { harmony?.UnpatchAll(Id); } catch { }
    }

    /// <summary>Pulsar's "Config" button.</summary>
    public void OpenConfigDialog() => SettingsScreen.Open();

    public static void SaveSettings()
    {
        try { Settings.Save(SettingsPath); } catch (Exception e) { Log("can't save settings: " + e.Message); }
    }

    public static void ResetSettings() => Settings = new SuitSettings();

    public static void Log(string msg)
    {
        try { MyLog.Default?.WriteLineAndConsole(Id + ": " + msg); } catch { }
    }

    public static void LogThrottled(string msg)
    {
        if (DateTime.UtcNow < nextThrottled) return;
        nextThrottled = DateTime.UtcNow.AddSeconds(10);
        Log(msg);
    }
}

/// <summary>Draws the panel after the game screen, on the main thread.</summary>
[HarmonyPatch(typeof(MyGuiScreenGamePlay), nameof(MyGuiScreenGamePlay.Draw))]
internal static class GamePlayDrawPatch
{
    private static void Postfix(bool __result)
    {
        if (!__result) return;
        try { Plugin.Draw(); } catch (Exception e) { Plugin.LogThrottled("draw failed: " + e); }
    }
}

/// <summary>
/// Leaves out the game's own suit HUD while the panel shows the same. It works from what each HUD element reads, not
/// from where it sits, so it fits the game's HUD and a mod's or server's own HUD definition alike.
/// The game's HUD is made of stat blocks, each a list of elements; an element reads a stat and/or is shown on a
/// condition over stats. An element is a suit element when every stat it uses is a suit stat:
/// - always: the suit's levels (any "player_" stat: health, energy, oxygen, hydrogen, food, bottles, a mod's own),
///   the suit's states (helmet, jetpack, boots, antenna, light, radiation), speed, the air and temperature outside,
///   and gravity: the panel shows all of these in a seat too (the speed is then the ship's);
/// - dampeners too: on foot the suit's, in a seat the ship's, which the panel then shows.
/// A block whose elements are all suit elements (plus plain decoration) is not drawn at all. In a mixed block (the
/// game puts air, temperature and gravity in the toolbar's block) only the suit elements are taken out for the draw
/// and put back after it. A block with a suffocation warning is left alone, and so is anything about your inventory.
/// Nothing in the HUD definition is changed, so it is all back the moment the panel goes.
/// </summary>
[HarmonyPatch(typeof(MyStatControls), nameof(MyStatControls.Draw))]
internal static class GameSuitBarsPatch
{
    private sealed class Plan
    {
        public bool HideAll;
        /// <summary>Every element, and the ones left in while hiding (null: nothing to take out).</summary>
        public object[] All, Kept;
    }

    /// <summary>Per block (its element list): the plan in a seat [0] and on foot [1].</summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<System.Collections.IList, Plan[]> plans =
        new System.Runtime.CompilerServices.ConditionalWeakTable<System.Collections.IList, Plan[]>();
    private static System.Reflection.FieldInfo styleField;

    private static readonly System.Collections.Generic.HashSet<string> Neutral = new System.Collections.Generic.HashSet<string>
        { "hud_mode", "controller_mode", "hud_show_states", "controlled_is_turret" };
    private static readonly System.Collections.Generic.HashSet<string> NotSuit = new System.Collections.Generic.HashSet<string>
        { "player_inventory_capacity", "player_inventory_full", "player_suffocating" };
    private static readonly System.Collections.Generic.HashSet<string> Shown = new System.Collections.Generic.HashSet<string>
        { "controlled_speed", "artificial_gravity", "natural_gravity" };
    private const string Dampeners = "controlled_dampeners", WaterLetter = "h2o_hack";

    private static bool Prefix(System.Collections.IList ___m_bindings, out object[] __state)
    {
        __state = null;
        try
        {
            if (___m_bindings == null || !Plugin.HidingGameBars) return true;
            var plan = plans.GetValue(___m_bindings, Build)[Plugin.OnFoot ? 1 : 0];
            if (plan.All.Length != ___m_bindings.Count) return true;      // the block changed: leave it be
            if (plan.HideAll) return false;
            if (plan.Kept == null) return true;
            ___m_bindings.Clear();
            foreach (var b in plan.Kept) ___m_bindings.Add(b);
            __state = plan.All;
        }
        catch (Exception e) { Plugin.LogThrottled("game suit HUD check failed: " + e.Message); }
        return true;
    }

    private static void Finalizer(System.Collections.IList ___m_bindings, object[] __state)
    {
        if (__state == null || ___m_bindings == null) return;
        ___m_bindings.Clear();
        foreach (var b in __state) ___m_bindings.Add(b);
    }

    // also by what an element shows: the key hints of the suit's switches and of the HUD cycle, and the suit's state
    // icons, whatever stats they hang on. The last of each list is the dampeners'.
    private static readonly string[] HintKeys = { "HELMET", "THRUSTS", "BROADCASTING", "HEADLIGHTS", "TOGGLE_HUD", "DAMPING" };
    private static readonly string[] StateIcons = { "Flashlight", "PlayerHelmet", "Jetpack", "Magboots", "PlayerBroadcasting", "Dampeners" };

    /// <summary>0: not the suit's; 1: the suit's; 2: the dampeners' (the suit's on foot, the ship's in a seat: hidden in both).</summary>
    private static int SuitLook(MyObjectBuilder_StatVisualStyle st, bool plain)
    {
        if (st is MyObjectBuilder_TextStatVisualStyle ts && ts.Text != null)
        {
            if (!plain) return 0;
            for (int i = 0; i < HintKeys.Length; i++)
                if (ts.Text.IndexOf("{GAME_CONTROL:" + HintKeys[i] + "}", StringComparison.OrdinalIgnoreCase) >= 0) return i == HintKeys.Length - 1 ? 2 : 1;
            return 0;
        }
        if (st is MyObjectBuilder_ImageStatVisualStyle im)
        {
            string tex = im.Texture.String ?? "";
            for (int i = 0; i < StateIcons.Length; i++)
                if (tex.StartsWith(StateIcons[i], StringComparison.OrdinalIgnoreCase)) return i == StateIcons.Length - 1 ? 2 : 1;
        }
        return 0;
    }

    private static bool IsSuit(string id)
    {
        if (NotSuit.Contains(id)) return false;
        if (id == Dampeners) return true;      // in a seat the panel shows the ship's
        return Shown.Contains(id) || id.StartsWith("environment_", StringComparison.Ordinal) || id.StartsWith("player_", StringComparison.Ordinal);
    }

    private static void Stats(ConditionBase c, System.Collections.Generic.List<string> into, int depth = 0)
    {
        if (c == null || depth > 8) return;
        if (c is StatCondition sc) { Add(sc.StatId.String, into); return; }
        if (c is Condition all && all.Terms != null) foreach (var term in all.Terms) Stats(term, into, depth + 1);
    }

    private static void Add(string id, System.Collections.Generic.List<string> into)
    {
        if (!string.IsNullOrEmpty(id) && !Neutral.Contains(id) && !id.StartsWith("session_", StringComparison.Ordinal)) into.Add(id);
    }

    private static Plan[] Build(System.Collections.IList bindings)
    {
        int n = bindings.Count;
        var all = new object[n];
        var styles = new MyObjectBuilder_StatVisualStyle[n];
        var stats = new System.Collections.Generic.List<string>[n];
        var look = new int[n];
        var others = new System.Collections.Generic.HashSet<string>();
        bool warning = false;
        for (int i = 0; i < n; i++)
        {
            var b = all[i] = bindings[i];
            if (styleField == null) styleField = AccessTools.Field(b.GetType(), "Style");
            var st = styleField?.GetValue(b) as MyObjectBuilder_StatVisualStyle;
            var list = stats[i] = new System.Collections.Generic.List<string>();
            if (st == null) continue;
            styles[i] = st;
            Add(st.StatId.String, list);
            Stats(st.VisibleCondition, list);
            Stats(st.BlinkCondition, list);
            if (list.Contains("player_suffocating")) warning = true;
            string text = (st as MyObjectBuilder_TextStatVisualStyle)?.Text;
            look[i] = list.Count == 0 && text != null && text.IndexOf("Gravity", StringComparison.OrdinalIgnoreCase) >= 0 ? 1 : SuitLook(st, list.Count == 0);
        }
        var plans = new Plan[2];
        for (int mode = 0; mode < 2; mode++)
        {
            var plan = plans[mode] = new Plan { All = all };
            if (warning) continue;
            bool foot = mode == 1, other = false;
            var kept = new System.Collections.Generic.List<object>(n);
            var suits = new bool[n];
            for (int i = 0; i < n; i++)
            {
                bool suit = stats[i].Count > 0;
                foreach (var id in stats[i]) if (!IsSuit(id)) { suit = false; if (foot) others.Add(id); }
                if (look[i] != 0) suit = true;
                suits[i] = suit;
            }
            // SDX2 turns an H2 icon into "H2O" by adding an "O" beside it as an element of its own: it goes with its icon
            for (int i = 0; i < n; i++)
            {
                if (styles[i] == null || styles[i].StatId.String != WaterLetter) continue;
                int icon = -1;
                float best = float.MaxValue;
                for (int j = 0; j < n; j++)
                {
                    if (j == i || !(styles[j] is MyObjectBuilder_ImageStatVisualStyle)) continue;
                    float d = (styles[j].OffsetPx - styles[i].OffsetPx).LengthSquared();
                    if (d < best) { best = d; icon = j; }
                }
                if (icon >= 0) suits[i] = suits[icon];
            }
            for (int i = 0; i < n; i++)
            {
                if (stats[i].Count > 0 && !suits[i]) other = true;
                if (!suits[i]) kept.Add(all[i]);
            }
            if (kept.Count == n) continue;                       // nothing of the suit's here
            if (!other) plan.HideAll = true; else plan.Kept = kept.ToArray();
        }
        // once per block, for the game log: what was decided on foot
        string Said(Plan p) => p.HideAll ? "not drawn" : p.Kept == null ? "left as it is" : "drawn without " + (n - p.Kept.Length);
        Plugin.Log("game HUD block of " + n + ": on foot " + Said(plans[1]) + ", in a seat " + Said(plans[0]) + (warning ? " (warning block)" : "")
            + (others.Count > 0 ? "; other stats: " + string.Join(" ", others) : ""));
        return plans;
    }
}

/// <summary>The game's gravity dial (bottom right, where the panel sits): not drawn while the panel shows.</summary>
[HarmonyPatch(typeof(Sandbox.Game.Screens.Helpers.MyHudControlGravityIndicator), "Draw")]
internal static class GameGravityDialPatch
{
    private static bool Prefix()
    {
        try { return !Plugin.HidingGameBars; }
        catch { return true; }
    }
}
