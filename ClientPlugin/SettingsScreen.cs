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
    private static readonly GameCanvas previewCanvas = new GameCanvas(), mapCanvas = new GameCanvas();
    /// <summary>The preview's screen and the panel in it, as last drawn (pixels), for the mouse.</summary>
    private static RectangleF box, panelBox;
    /// <summary>What the mouse holds in the preview: 0 nothing, 1 the panel (moving it), 2 its corner (sizing it).</summary>
    private int grab;
    /// <summary>Moving: the mouse from the panel's bottom right corner. Sizing: the panel's top left corner, which stays.</summary>
    private Vector2 grabAt;
    private MyGuiControlSlider sizeSlider, acrossSlider, downSlider;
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
        sizeSlider = acrossSlider = downSlider = null;
        grab = 0;
        var caption = AddCaption("Protogen Systems Suit HUD");
        float top = caption.Position.Y + caption.Size.Y / 2 + 0.02f;
        labelX = -W / 2 + 0.04f; controlX = 0.0f;

        float tabW = (W - 0.06f) / Pages.Length;
        for (int i = 0; i < Pages.Length; i++)
        {
            int p = i;
            Controls.Add(new MyGuiControlButton(new Vector2(-W / 2 + 0.03f + tabW * i + tabW / 2, top), text: new StringBuilder(Pages[i]),
                originAlign: MyGuiDrawAlignEnum.HORISONTAL_CENTER_AND_VERTICAL_TOP, onButtonClick: b => { page = p; RecreateControls(false); })
                // no keyboard focus: the first tab would keep it, and look picked whichever tab is open
                { VisualStyle = MyGuiControlButtonStyleEnum.Rectangular, Size = new Vector2(tabW - 0.006f, 0.04f), Checked = i == page, CanHaveFocus = false });
        }
        y = top + 0.04f + 0.03f;
        float bottom = H / 2 - 0.025f;
        if (page == HelpTab) HelpPage(y - 0.015f, bottom - 0.07f);
        else if (page == KeysTab) KeysPage(s);
        else SettingsPage(s);

        if (page == 0)
            Controls.Add(new MyGuiControlButton(new Vector2(-0.16f, bottom), text: new StringBuilder("Defaults"),
                toolTip: "Reset every setting here (the keys too).", originAlign: MyGuiDrawAlignEnum.HORISONTAL_CENTER_AND_VERTICAL_BOTTOM,
                onButtonClick: b => { Plugin.ResetSettings(); RecreateControls(false); })
                { VisualStyle = MyGuiControlButtonStyleEnum.Rectangular, Size = new Vector2(0.15f, 0.042f) });
        if (page == KeysTab)
            Controls.Add(new MyGuiControlButton(new Vector2(-0.16f, bottom), text: new StringBuilder("Default keys"),
                toolTip: "Put every key here back.", originAlign: MyGuiDrawAlignEnum.HORISONTAL_CENTER_AND_VERTICAL_BOTTOM,
                onButtonClick: b => { capture = -1; s.ResetKeys(); SharedCursor.Binding = SharedCursor.Default; RecreateControls(false); })
                { VisualStyle = MyGuiControlButtonStyleEnum.Rectangular, Size = new Vector2(0.15f, 0.042f) });
        Controls.Add(new MyGuiControlButton(new Vector2(page != HelpTab ? 0f : -0.08f, bottom), text: new StringBuilder("Close"),
            originAlign: MyGuiDrawAlignEnum.HORISONTAL_CENTER_AND_VERTICAL_BOTTOM, onButtonClick: b => CloseScreen())
            { VisualStyle = MyGuiControlButtonStyleEnum.Rectangular, Size = new Vector2(0.15f, 0.042f) });
        Controls.Add(new MyGuiControlButton(new Vector2(page != HelpTab ? 0.16f : 0.08f, bottom), text: new StringBuilder("Discord"), toolTip: DiscordLink.Tip,
            originAlign: MyGuiDrawAlignEnum.HORISONTAL_CENTER_AND_VERTICAL_BOTTOM, onButtonClick: b => DiscordLink.Open())
            { VisualStyle = MyGuiControlButtonStyleEnum.Rectangular, Size = new Vector2(0.15f, 0.042f) });
        // the game gives the first control the keyboard focus on a screen's first update, and a focused button or box is
        // drawn as if picked (the first key's button on the Keys tab, Close on Help): say that update is done
        FirstUpdateServed = true;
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
        sizeSlider = Slider("Size", s.Scale, SuitSettings.MinScale, SuitSettings.MaxScale, v => s.Scale = v, v => (int)Math.Round(v * 100) + " %", "The panel's size. Or drag the panel's corner in the preview.");
        Slider("Opacity", s.Opacity, 0.2f, 1f, v => s.Opacity = v, v => (int)Math.Round(v * 100) + " %", "How solid the panel is.");
        acrossSlider = Slider("Across", s.X, SuitSettings.MinPlace, 1f, v => s.X = v, v => (int)Math.Round(v * 100) + " %", "Where the panel's right edge is, across the screen. Or drag the panel in the preview.");
        downSlider = Slider("Down", s.Y, SuitSettings.MinPlace, 1f, v => s.Y = v, v => (int)Math.Round(v * 100) + " %", "Where the panel's bottom edge is, down the screen. Or drag the panel in the preview.");

        y += 0.004f;
        Controls.Add(new MyGuiControlLabel(new Vector2(labelX, y), text: "PREVIEW (drag it, or its corner)", textScale: 0.75f, originAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_CENTER)
            { ColorMask = Gold });
        // why the panel is not on the screen in game right now (kept current in Draw)
        // on a line of its own: beside the heading the longer reasons ran into it
        y += 0.022f;
        status = new MyGuiControlLabel(new Vector2(labelX, y), text: "", textScale: 0.7f, originAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_CENTER);
        Controls.Add(status);
        previewY = y + 0.02f;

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
        if (page == 0)
        {
            bool held = false;
            try { held = PreviewMouse(); }
            catch (Exception e) { grab = 0; Plugin.LogThrottled("preview mouse failed: " + e.Message); }
            if (held) return;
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
            DrawScreen(tl, sz, pw, ph, grab);
        }
        catch (Exception e) { Plugin.LogThrottled("settings preview failed: " + e.Message); }
        return true;
    }

    /// <summary>
    /// The whole screen, small: an outline for each HUD panel of the other plugins (HudAreasApi.cs; blue, faint while it
    /// is hidden, red while the suit panel covers it) and the suit panel itself where it is.
    /// </summary>
    private static void DrawScreen(Vector2 tl, Vector2 sz, float pw, float ph, int held)
    {
        var s = Plugin.Settings;
        var full = MyGuiManager.GetFullscreenRectangle();
        float aspect = full.Width > 0 && full.Height > 0 ? (float)full.Width / full.Height : 16f / 9;
        float dw = Math.Min(sz.X, sz.Y * aspect), dh = dw / aspect;
        float ox = (float)Math.Round(tl.X + (sz.X - dw) / 2), oy = (float)Math.Round(tl.Y);
        float u = MyGuiManager.GetSafeFullscreenRectangle().Height / 1080f, line = Math.Max(1, (float)Math.Round(u));
        // the suit panel on the small screen
        float k = dh / 1000f * s.Scale, right = ox + dw * s.X, bottom = oy + dh * s.Y;
        float mx = right - pw * k, my = bottom - ph * k, mw = pw * k, mh = ph * k;

        var c = mapCanvas;
        c.Begin();
        c.Rect(ox, oy, dw, dh, new Col(0, 0, 0, 170));
        Outline(c, ox, oy, dw, dh, line, new Col(255, 255, 255, 40));
        // the middle of the screen (your crosshair)
        var mid = new Col(255, 190, 90, 90);
        c.Rect(ox + dw / 2 - 6 * u, oy + dh / 2 - line / 2, 12 * u, line, mid);
        c.Rect(ox + dw / 2 - line / 2, oy + dh / 2 - 6 * u, line, 12 * u, mid);
        // the game's own HUD parts (grey), then the other plugins' (blue): faint while hidden, dashed and unfilled for the
        // ones that only come up for a while, red where the suit panel covers them (HudAreasApi.cs, HudAreasVanilla.cs)
        // Others() asks the plugins only a few times a second and gives the same list in between
        var others = Plugin.HudAreas?.Others();
        labels.Clear();
        if (others != null)
            for (int pass = 0; pass < 2; pass++)
                foreach (var o in others)
                {
                    bool game = o.Item1 == HudAreasVanilla.Owner;
                    if (game != (pass == 0)) continue;
                    // the parts of the game's HUD the panel takes the place of
                    if (game && s.HideGameBars && (o.Item2 == "Suit status" || o.Item2 == "Gravity indicator")) continue;
                    var r = o.Item3;
                    // nothing, or (nearly) the whole screen: that one is only up when it covers the rest anyway
                    if (!(r.Z > 0 && r.W > 0) || r.Z * r.W > 0.9f) continue;
                    float x = ox + MathHelper.Clamp(r.X, 0, 1) * dw, yy = oy + MathHelper.Clamp(r.Y, 0, 1) * dh;
                    float w = Math.Min(r.Z * dw, ox + dw - x), h = Math.Min(r.W * dh, oy + dh - yy);
                    if (!(w >= 2 && h >= 2)) continue;
                    bool shown = o.Item4, temp = o.Item6;
                    // a temporary one counts while it is down too: it will come up there
                    bool under = (shown || temp) && x < mx + mw && mx < x + w && yy < my + mh && my < yy + h;
                    var fill = under ? new Col(220, 60, 50, 50) : game ? new Col(150, 150, 150, shown ? 40 : 20) : new Col(60, 140, 220, shown ? 45 : 22);
                    var oc = under ? new Col(255, 110, 95, 220) : game ? new Col(185, 185, 185, shown ? 190 : 130) : new Col(110, 180, 255, shown ? 220 : 150);
                    var tc = under ? new Col(255, 180, 170, 230) : game ? new Col(205, 205, 205, shown ? 230 : 175) : new Col(170, 210, 255, shown ? 240 : 185);
                    if (!temp) c.Rect(x, yy, w, h, fill);
                    Outline(c, x, yy, w, h, line, oc, temp ? 6 * u : 0);
                    float px = Math.Max(8 * u, Math.Min(13 * u, h * 0.3f));
                    int chars = Math.Max(4, (int)((w - 4 * u) / (px * 0.5f)));
                    string label = (game ? "Game: " : (o.Item1 ?? "") + ": ") + (o.Item2 ?? "") + (shown ? "" : " (hidden)");
                    if (label.Length > chars) label = label.Substring(0, chars - 2) + "..";
                    // at the box's top left; at its bottom left if a label is there already; none if both are taken
                    float lw = label.Length * px * 0.5f, lh = px * 1.15f;
                    var at = new RectangleF(x + 3 * u, yy + 2 * u, lw, lh);
                    if (Taken(at)) at.Y = yy + h - 2 * u - lh;
                    if (Taken(at)) continue;
                    labels.Add(at);
                    c.Text(label, at.X, at.Y + px / 2, px, tc, ProtogenSuitHud.Align.Left);
                }
        var key = default(PanelKey);
        c.End(ref key);
        c.Replay();

        // the panel may reach past the screen's edge: cut it there
        VRageRender.MyRenderProxy.SpriteScissorPush(new Rectangle((int)ox, (int)oy, (int)Math.Ceiling(dw), (int)Math.Ceiling(dh)));
        try
        {
            Plugin.DrawAt(previewCanvas, right, bottom, k, sample);
            // what the mouse takes hold of: a thin frame round the panel and a corner to size it by
            var grip = new Col(255, 191, 90, held != 0 ? 255 : 170);
            float hs = Handle(u);
            c.Begin();
            Outline(c, mx, my, mw, mh, line, new Col(255, 191, 90, held != 0 ? 200 : 70));
            c.Rect(right - hs, bottom - hs, hs, hs, grip);
            c.End(ref key);
            c.Replay();
        }
        finally { VRageRender.MyRenderProxy.SpriteScissorPop(); }
        box = new RectangleF(ox, oy, dw, dh);
        panelBox = new RectangleF(mx, my, mw, mh);
    }

    /// <summary>The side of the corner the panel is sized by, in pixels.</summary>
    private static float Handle(float u) => Math.Max(8f, 10 * u);

    /// <summary>
    /// The mouse on the preview: drag the panel to move it, drag its bottom right corner to size it (its top left corner
    /// stays). The sliders follow. True while the mouse holds the panel, so nothing else gets the click.
    /// </summary>
    private bool PreviewMouse()
    {
        var input = VRage.Input.MyInput.Static;
        if (input == null || box.Width <= 0 || box.Height <= 0) { grab = 0; return false; }
        var s = Plugin.Settings;
        var p = MyGuiManager.GetScreenCoordinateFromNormalizedCoordinate(MyGuiManager.MouseCursorPosition);
        if (grab == 0)
        {
            if (!input.IsNewLeftMousePressed()) return false;
            if (p.X < box.X || p.Y < box.Y || p.X > box.X + box.Width || p.Y > box.Y + box.Height) return false;
            float right = panelBox.X + panelBox.Width, bottom = panelBox.Y + panelBox.Height;
            float hs = Handle(MyGuiManager.GetSafeFullscreenRectangle().Height / 1080f) + 2;
            if (p.X >= right - hs && p.X <= right + 2 && p.Y >= bottom - hs && p.Y <= bottom + 2) { grab = 2; grabAt = new Vector2(panelBox.X, panelBox.Y); }
            else if (p.X >= panelBox.X && p.X <= right && p.Y >= panelBox.Y && p.Y <= bottom) { grab = 1; grabAt = p - new Vector2(right, bottom); }
            else return false;
            return true;
        }
        if (!input.IsLeftMousePressed()) { grab = 0; Plugin.SaveSettings(); return true; }
        Plugin.PanelSize(s.Style, out float pw, out float ph);
        float unit = box.Height / 1000f;         // a panel unit in the preview at size 100 %
        if (grab == 2)
        {
            s.Scale = MathHelper.Clamp(Math.Max((p.X - grabAt.X) / (pw * unit), (p.Y - grabAt.Y) / (ph * unit)), SuitSettings.MinScale, SuitSettings.MaxScale);
            s.X = MathHelper.Clamp((grabAt.X + pw * unit * s.Scale - box.X) / box.Width, SuitSettings.MinPlace, 1f);
            s.Y = MathHelper.Clamp((grabAt.Y + ph * unit * s.Scale - box.Y) / box.Height, SuitSettings.MinPlace, 1f);
        }
        else
        {
            s.X = MathHelper.Clamp((p.X - grabAt.X - box.X) / box.Width, SuitSettings.MinPlace, 1f);
            s.Y = MathHelper.Clamp((p.Y - grabAt.Y - box.Y) / box.Height, SuitSettings.MinPlace, 1f);
        }
        ShowPlace();
        return true;
    }

    /// <summary>Puts the Size, Across and Down sliders at the settings' values (after a drag, here or from another plugin).</summary>
    private void ShowPlace()
    {
        var s = Plugin.Settings;
        float scale = s.Scale, x = s.X, yy = s.Y;       // a slider writes its value back as it is set
        if (sizeSlider != null) sizeSlider.Value = scale;
        if (acrossSlider != null) acrossSlider.Value = x;
        if (downSlider != null) downSlider.Value = yy;
    }

    /// <summary>Another plugin moved the panel: the open window's sliders follow.</summary>
    public static void Refresh()
    {
        try { if (open != null && page == 0 && open.grab == 0) open.ShowPlace(); } catch { }
    }

    /// <summary>The labels placed in the whole-screen preview this frame.</summary>
    private static readonly System.Collections.Generic.List<RectangleF> labels = new System.Collections.Generic.List<RectangleF>();

    private static bool Taken(RectangleF r)
    {
        foreach (var l in labels)
            if (r.X < l.X + l.Width && l.X < r.X + r.Width && r.Y < l.Y + l.Height && l.Y < r.Y + r.Height) return true;
        return false;
    }

    /// <summary>A frame; with dash > 0 it is drawn in dashes of that length.</summary>
    private static void Outline(GameCanvas c, float x, float y, float w, float h, float line, Col col, float dash = 0)
    {
        if (dash <= 0)
        {
            c.Rect(x, y, w, line, col); c.Rect(x, y + h - line, w, line, col);
            c.Rect(x, y + line, line, h - 2 * line, col); c.Rect(x + w - line, y + line, line, h - 2 * line, col);
            return;
        }
        for (float d = 0; d < w; d += dash * 2)
        {
            float len = Math.Min(dash, w - d);
            c.Rect(x + d, y, len, line, col); c.Rect(x + d, y + h - line, len, line, col);
        }
        for (float d = 0; d < h; d += dash * 2)
        {
            float len = Math.Min(dash, h - d);
            c.Rect(x, y + d, line, len, col); c.Rect(x + w - line, y + d, line, len, col);
        }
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

    private MyGuiControlSlider Slider(string text, float value, float min, float max, Action<float> set, Func<float, string> show, string tip = null)
    {
        Label(text, tip);
        var sl = new MyGuiControlSlider(new Vector2(controlX, y), min, max, SliderW, value, toolTip: tip, originAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_CENTER);
        sl.Value = value;
        var v = new MyGuiControlLabel(new Vector2(controlX + SliderW + 0.01f, y), text: show(value), textScale: 0.75f, originAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_CENTER);
        sl.ValueChanged += x => { v.Text = show(x.Value); try { set(x.Value); } catch (Exception e) { Plugin.LogThrottled("setting failed: " + e.Message); } };
        Controls.Add(sl); Controls.Add(v);
        y += TallRowH;
        return sl;
    }
}
