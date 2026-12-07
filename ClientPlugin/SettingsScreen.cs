using System;
using System.Text;
using Sandbox;
using Sandbox.Graphics;
using Sandbox.Graphics.GUI;
using VRage.Game;
using VRage.Utils;
using VRageMath;

namespace ProtogenSuitHud;

/// <summary>
/// The settings window: Pulsar's Config button for the plugin, or Ctrl+Alt+' in game. Changes apply at once and are
/// saved when it closes. Two tabs: Settings (with a sample panel, oxygen critical, previewed under it) and Help.
/// </summary>
internal sealed class SettingsScreen : MyGuiScreenBase
{
    // a checkbox fits a row of RowH; a list or a slider is taller and gets TallRowH, or they overlap
    private const float RowH = 0.036f, TallRowH = 0.045f, W = 0.52f, H = 0.96f, SliderW = 0.15f;
    private const float MinBack = 0.96f;
    private static SettingsScreen open;
    private static readonly GameCanvas previewCanvas = new GameCanvas();
    private static readonly SuitState sample = new SuitState
    {
        Oxygen = 0.03f, Fuel = 0.89f, Power = 0.26f, Health = 0.72f, Water = true, Helmet = true, Jetpack = true, Dampeners = true,
        Lights = true, KeyHelmet = "J", KeyJetpack = "X", KeyDampers = "Z", KeyAntenna = "O", KeyLights = "L", Speed = 12, Gravity = 0.38f, EnvOxygen = 0, AntennaRange = 200, Broadcasting = true, MoveY = 1,
    };
    private static readonly string[] Pages = { "Settings", "Keys", "Help" };
    private const int HelpTab = 2, KeysTab = 1;
    /// <summary>The hotkey waiting for its new key (Keys tab), or -1.</summary>
    private int capture = -1;
    /// <summary>Waiting for the shared mouse cursor's new binding (Keys tab).</summary>
    private bool binding;
    private static readonly Vector4 Gold = new Vector4(1f, 0.75f, 0.35f, 1);
    /// <summary>The tab shown (kept while the game runs).</summary>
    private static int page;
    private float y, labelX, controlX, previewY, previewBottom;
    private MyGuiControlLabel status;

    public static bool IsOpen => open != null;

    public static void Open()
    {
        if (open != null) return;
        try
        {
            open = new SettingsScreen();
            open.Closed += (s, unloading) => { open = null; Plugin.SaveSettings(); };
            MyGuiSandbox.AddScreen(open);
        }
        catch (Exception e) { open = null; Plugin.Log("can't open the settings window: " + e.Message); }
    }

    private SettingsScreen() : base(new Vector2(0.5f, 0.5f), MyGuiConstants.SCREEN_BACKGROUND_COLOR, new Vector2(W, H), false, null,
        Math.Max(MinBack, MySandboxGame.Config.UIBkOpacity), Math.Max(MinBack, MySandboxGame.Config.UIOpacity))
    {
        EnabledBackgroundFade = true;
        CloseButtonEnabled = true;
        RecreateControls(true);
    }

    public override string GetFriendlyName() => "ProtogenSuitHudSettings";

    public override void RecreateControls(bool constructor)
    {
        base.RecreateControls(constructor);
        var s = Plugin.Settings;
        status = null;
        var caption = AddCaption("Protogen Systems Suit HUD");
        float top = caption.Position.Y + caption.Size.Y / 2 + 0.02f;
        labelX = -W / 2 + 0.04f; controlX = 0.0f;

        float tabW = (W - 0.06f) / Pages.Length;
        for (int i = 0; i < Pages.Length; i++)
        {
            int p = i;
            Controls.Add(new MyGuiControlButton(new Vector2(-W / 2 + 0.03f + tabW * i + tabW / 2, top), text: new StringBuilder(Pages[i]),
                originAlign: MyGuiDrawAlignEnum.HORISONTAL_CENTER_AND_VERTICAL_TOP, onButtonClick: b => { page = p; RecreateControls(false); })
                { VisualStyle = MyGuiControlButtonStyleEnum.Rectangular, Size = new Vector2(tabW - 0.006f, 0.04f), Checked = i == page });
        }
        y = top + 0.04f + 0.03f;
        float bottom = H / 2 - 0.025f;
        if (page == HelpTab) HelpPage(y - 0.015f, bottom - 0.07f);
        else if (page == KeysTab) KeysPage(s);
        else SettingsPage(s);

        if (page == 0)
            Controls.Add(new MyGuiControlButton(new Vector2(-0.1f, bottom), text: new StringBuilder("Defaults"),
                toolTip: "Reset every setting here (the keys too).", originAlign: MyGuiDrawAlignEnum.HORISONTAL_CENTER_AND_VERTICAL_BOTTOM,
                onButtonClick: b => { Plugin.ResetSettings(); RecreateControls(false); }));
        if (page == KeysTab)
            Controls.Add(new MyGuiControlButton(new Vector2(-0.1f, bottom), text: new StringBuilder("Default keys"),
                toolTip: "Put every key here back.", originAlign: MyGuiDrawAlignEnum.HORISONTAL_CENTER_AND_VERTICAL_BOTTOM,
                onButtonClick: b => { capture = -1; s.ResetKeys(); SharedCursor.Binding = SharedCursor.Default; RecreateControls(false); }));
        Controls.Add(new MyGuiControlButton(new Vector2(page != HelpTab ? 0.1f : 0f, bottom), text: new StringBuilder("Close"),
            originAlign: MyGuiDrawAlignEnum.HORISONTAL_CENTER_AND_VERTICAL_BOTTOM, onButtonClick: b => CloseScreen()));
    }

    private void SettingsPage(SuitSettings s)
    {
        previewBottom = H / 2 - 0.025f - 0.06f;
        Check("Suit HUD on", "Show the suit panel.", s.Enabled, v => s.Enabled = v);
        var styles = new MyGuiControlCombobox(new Vector2(controlX, y), new Vector2(SliderW + 0.06f, 0.04f),
            toolTip: "The panel's look. " + Plugin.KeyText(SuitSettings.KeyStyle) + " steps through them in game.", originAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_CENTER);
        for (int i = 0; i < SuitSettings.Styles.Length; i++) styles.AddItem(i, SuitSettings.Styles[i], sort: false);
        styles.SelectItemByKey(s.Style, sendEvent: false);
        styles.ItemSelected += () => s.Style = (int)styles.GetSelectedKey();
        Label("Style", null); Controls.Add(styles); y += TallRowH;
        Check("Background", "The dark plate behind the panel. Off: the panel is drawn straight over the game view. " + Plugin.KeyText(SuitSettings.KeyBackground) + " switches it in game.",
            s.Background, v => s.Background = v);
        Check("Only on foot", "Hide the panel while you sit in a seat or cockpit.", s.OnFootOnly, v => s.OnFootOnly = v);
        Check("Hide with the game's HUD", "Hide the panel when the game's own HUD is hidden.", s.HideWithGameHud, v => s.HideWithGameHud = v);
        Check("Hide the game's suit HUD", "Leave out the game's own suit readouts while the panel shows: the four bars, speed dial, state icons, gravity dial and the air, temperature and gravity lines, and on foot the dampeners.", s.HideGameBars, v => s.HideGameBars = v);
        var tabs = new MyGuiControlCombobox(new Vector2(controlX, y), new Vector2(SliderW + 0.06f, 0.04f),
            toolTip: "The page shown (every style but the red drum). " + Plugin.KeyText(SuitSettings.KeyTab) + " steps through them in game.", originAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_CENTER);
        for (int i = 0; i < SuitPanel.Tabs.Length; i++) if (SuitPanel.HasPage(i)) tabs.AddItem(i, SuitPanel.Tabs[i], sort: false);
        tabs.SelectItemByKey(s.Tab, sendEvent: false);
        tabs.ItemSelected += () => s.Tab = (int)tabs.GetSelectedKey();
        Label("Tab", null); Controls.Add(tabs); y += TallRowH;
        Slider("Size", s.Scale, 0.5f, 2f, v => s.Scale = v, v => (int)Math.Round(v * 100) + " %", "The panel's size.");
        Slider("Opacity", s.Opacity, 0.2f, 1f, v => s.Opacity = v, v => (int)Math.Round(v * 100) + " %", "How solid the panel is.");
        Slider("Across", s.X, 0.05f, 1f, v => s.X = v, v => (int)Math.Round(v * 100) + " %", "Where the panel's right edge is, across the screen.");
        Slider("Down", s.Y, 0.05f, 1f, v => s.Y = v, v => (int)Math.Round(v * 100) + " %", "Where the panel's bottom edge is, down the screen.");

        y += 0.01f;
        Controls.Add(new MyGuiControlLabel(new Vector2(labelX, y), text: "PREVIEW (sample values)", textScale: 0.75f, originAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_CENTER)
            { ColorMask = Gold });
        // why the panel is not on the screen in game right now (kept current in Draw)
        status = new MyGuiControlLabel(new Vector2(W / 2 - 0.04f, y), text: "", textScale: 0.7f, originAlign: MyGuiDrawAlignEnum.HORISONTAL_RIGHT_AND_VERTICAL_CENTER);
        Controls.Add(status);
        previewY = y + 0.025f;

    }

    /// <summary>The Keys tab: a button for each hotkey (click it, then press the new key with its modifiers held) and
    /// the modifiers that bring up the mouse cursor.</summary>
    private void KeysPage(SuitSettings s)
    {
        Controls.Add(new MyGuiControlLabel(new Vector2(labelX, y), text: "Click a key, then press the new one with Ctrl, Alt or Shift held.",
            textScale: 0.72f, originAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_CENTER));
        y += RowH * 0.8f;
        Controls.Add(new MyGuiControlLabel(new Vector2(labelX, y), text: "Esc cancels. Delete clears the key.",
            textScale: 0.72f, originAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_CENTER));
        y += RowH * 1.3f;
        for (int i = 0; i < SuitSettings.HotkeyNames.Length; i++)
        {
            int hk = i;
            Label(SuitSettings.HotkeyNames[i], null);
            Controls.Add(new MyGuiControlButton(new Vector2(controlX, y), text: new StringBuilder(capture == i ? "press a key..." : Plugin.KeyText(i)),
                toolTip: "Click, then press the new key. A key the game also uses will do both things, so hold a modifier.",
                originAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_CENTER, onButtonClick: b => { capture = hk; RecreateControls(false); })
                { VisualStyle = MyGuiControlButtonStyleEnum.Rectangular, Size = new Vector2(SliderW + 0.06f, 0.04f), Checked = capture == i });
            y += RowH * 1.25f;
        }
        Label("Mouse cursor key", null);
        Controls.Add(new MyGuiControlButton(new Vector2(controlX, y), text: new StringBuilder(binding ? "press, then let go..." : "Hold " + SharedCursor.Binding),
            toolTip: "Held for the mouse cursor; shared by all the Protogen plugins. Click, then press a key, a side mouse button or modifiers. Esc cancels, Delete puts Ctrl+Alt back.",
            originAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_CENTER,
            onButtonClick: b => { binding = true; capture = -1; SharedCursor.BeginCapture(); RecreateControls(false); })
            { VisualStyle = MyGuiControlButtonStyleEnum.Rectangular, Size = new Vector2(SliderW + 0.06f, 0.04f), Checked = binding });
        y += RowH * 1.25f;
        Check("Mouse on the panel", "With the cursor key held: click tabs and switches, drag the panel, mouse wheel to resize it, right click to hide it.",
            s.CursorMods != 0, v => s.CursorMods = v ? SuitSettings.Ctrl | SuitSettings.Alt : 0);
    }

    /// <summary>While a hotkey waits for its key (Keys tab): the next key pressed becomes it, with the modifiers held.</summary>
    public override void HandleInput(bool receivedFocusInThisUpdate)
    {
        if (binding && page == KeysTab)
        {
            try { if (SharedCursor.Capture(VRage.Input.MyInput.Static)) { binding = false; RecreateControls(false); } }
            catch (Exception e) { binding = false; Plugin.LogThrottled("key capture failed: " + e.Message); }
            return;
        }
        if (capture < 0 || page != KeysTab) { base.HandleInput(receivedFocusInThisUpdate); return; }
        var input = VRage.Input.MyInput.Static;
        if (input == null) return;
        try
        {
            var s = Plugin.Settings;
            if (input.IsNewKeyPressed(VRage.Input.MyKeys.Escape)) { capture = -1; RecreateControls(false); return; }
            if (input.IsNewKeyPressed(VRage.Input.MyKeys.Delete)) { s.Keys[capture] = 0; capture = -1; RecreateControls(false); return; }
            for (int code = 8; code < 255; code++)
            {
                // not the modifiers themselves (Shift, Ctrl, Alt and their left / right keys) or the Windows keys
                if ((code >= 16 && code <= 18) || (code >= 160 && code <= 165) || code == 91 || code == 92) continue;
                if (!input.IsNewKeyPressed((VRage.Input.MyKeys)(byte)code)) continue;
                s.Keys[capture] = code; s.Mods[capture] = Plugin.HeldMods(input);
                // one combination, one job: clear another hotkey that had it
                for (int i = 0; i < s.Keys.Length; i++) if (i != capture && s.Keys[i] == code && s.Mods[i] == s.Mods[capture]) s.Keys[i] = 0;
                capture = -1; RecreateControls(false);
                return;
            }
        }
        catch (Exception e) { capture = -1; Plugin.LogThrottled("key capture failed: " + e.Message); }
    }

    /// <summary>The Help tab: the topics of <see cref="SuitHelp"/> in a scrolling box.</summary>
    private void HelpPage(float top, float bottom)
    {
        var box = new MyGuiControlMultilineText(new Vector2(-W / 2 + 0.03f, top), new Vector2(W - 0.06f, bottom - top), textScale: 0.75f,
            textAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_TOP, drawScrollbarV: true, drawScrollbarH: false,
            textBoxAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_TOP);
        box.OriginAlign = MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_TOP;
        var body = new Vector4(0.9f, 0.9f, 0.9f, 1);
        bool first = true;
        foreach (var topic in SuitHelp.Topics)
        {
            if (!first) box.AppendLine();
            first = false;
            box.AppendText(topic[0], "White", 0.8f, Gold);
            box.AppendLine();
            foreach (var line in topic[1].Split('\n'))
            {
                box.AppendText(line, "Blue", 0.72f, body);
                box.AppendLine();
            }
        }
        Controls.Add(box);
    }

    public override bool Draw()
    {
        if (!base.Draw()) return false;
        if (page != 0) return true;
        if (status != null)
        {
            string why = Plugin.HiddenReason;
            string text = why == null ? "In game: showing" : "In game: hidden, " + why;
            if (status.Text != text) { status.Text = text; status.ColorMask = why == null ? new Vector4(0.6f, 1f, 0.7f, 1) : new Vector4(1f, 0.45f, 0.4f, 1); }
        }
        try
        {
            previewCanvas.ArtFolder = System.IO.Path.Combine(VRage.FileSystem.MyFileSystem.UserDataPath ?? "", "Storage", Plugin.Id);
            var tl = MyGuiManager.GetScreenCoordinateFromNormalizedCoordinate(GetPosition() + new Vector2(-W / 2 + 0.04f, previewY));
            var sz = MyGuiManager.GetScreenSizeFromNormalizedSize(new Vector2(W - 0.08f, Math.Max(0.05f, previewBottom - previewY)));
            Plugin.PanelSize(Plugin.Settings.Style, out float pw, out float ph);
            // as wide as the window allows, smaller when it would reach the buttons; centred
            float k = Math.Min(sz.X / pw, sz.Y / ph);
            float left = tl.X + (sz.X - pw * k) / 2;
            Plugin.DrawAt(previewCanvas, left + pw * k, tl.Y + ph * k, k, sample);
        }
        catch (Exception e) { Plugin.LogThrottled("settings preview failed: " + e.Message); }
        return true;
    }

    private void Label(string text, string tip)
    {
        var l = new MyGuiControlLabel(new Vector2(labelX, y), text: text, textScale: 0.75f, originAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_CENTER);
        if (tip != null) l.SetToolTip(tip);
        Controls.Add(l);
    }

    private void Check(string text, string tip, bool value, Action<bool> set)
    {
        Label(text, tip);
        var c = new MyGuiControlCheckbox(new Vector2(controlX, y), toolTip: tip, isChecked: value, originAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_CENTER);
        c.IsCheckedChanged += cb => { try { set(cb.IsChecked); } catch (Exception e) { Plugin.LogThrottled("setting failed: " + e.Message); } };
        Controls.Add(c);
        y += RowH;
    }

    private void Slider(string text, float value, float min, float max, Action<float> set, Func<float, string> show, string tip = null)
    {
        Label(text, tip);
        var sl = new MyGuiControlSlider(new Vector2(controlX, y), min, max, SliderW, value, toolTip: tip, originAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_CENTER);
        sl.Value = value;
        var v = new MyGuiControlLabel(new Vector2(controlX + SliderW + 0.01f, y), text: show(value), textScale: 0.75f, originAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_CENTER);
        sl.ValueChanged += x => { v.Text = show(x.Value); try { set(x.Value); } catch (Exception e) { Plugin.LogThrottled("setting failed: " + e.Message); } };
        Controls.Add(sl); Controls.Add(v);
        y += TallRowH;
    }
}
