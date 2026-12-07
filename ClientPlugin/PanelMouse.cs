using System;
using Sandbox.Graphics;
using Sandbox.ModAPI;
using VRage.Input;
using VRageMath;

namespace ProtogenSuitHud;

/// <summary>
/// The suit panel under the shared mouse cursor: click a tab to show it or a switch to flip it, drag the panel to move
/// it, mouse wheel to resize it, right click to hide it.
/// </summary>
internal static class PanelMouse
{
    private const string Owner = "ProtogenSuitHud";
    private static bool dragging, moved, over;
    private static Vector2 grab;

    public static bool Enabled => Plugin.Settings.CursorMods != 0 && Plugin.Showing;

    /// <summary>Once per input frame while the cursor is up.</summary>
    public static void Input()
    {
        try
        {
            var input = MyInput.Static;
            if (input == null || !Enabled) { Idle(); return; }
            var s = Plugin.Settings;
            var mouse = SharedCursor.Mouse;
            var screen = MyGuiManager.GetFullscreenRectangle();

            if (dragging)
            {
                if (!input.IsLeftMousePressed() || !SharedCursor.Claim(Owner)) { Idle(); return; }
                var to = mouse + grab;
                float x = (to.X - screen.X) / screen.Width, y = (to.Y - screen.Y) / screen.Height;
                // a click that wanders a little doesn't move it
                if (Math.Abs(x - s.X) + Math.Abs(y - s.Y) > 0.002f) moved = true;
                if (moved) { s.X = x; s.Y = y; s.Clamp(); }
                return;
            }

            int tab = s.Style == 1 ? -1 : Plugin.TabAt(mouse.X, mouse.Y), sw = s.Style == 1 ? -1 : Plugin.SwitchAt(mouse.X, mouse.Y);
            SuitPanel.HoverTab = tab;
            GaugePanel.HoverSwitch = sw;
            if (tab < 0 && sw < 0 && !Plugin.PanelRect().Contains(mouse))
            {
                if (over) SharedCursor.Release(Owner);
                over = false;
                return;
            }
            // The panel is drawn over the other plugins' panels and screens, so a click on it is its own. The plugins
            // answer the mouse in no set order and the first to claim a click has it: hold the claim for as long as
            // the cursor is on the panel, and the one lying under it leaves the click alone.
            over = SharedCursor.Claim(Owner);

            bool left = input.IsNewLeftMousePressed(), right = input.IsNewRightMousePressed();
            int wheel = input.DeltaMouseScrollWheelValue();
            if ((!left && !right && wheel == 0) || !over) return;
            if (wheel != 0)
            {
                s.Scale += Math.Sign(wheel) * 0.05f;
                s.Clamp();
                Plugin.SaveSettings();
            }
            if (right)
            {
                s.Enabled = false;
                Plugin.SaveSettings();
                MyAPIGateway.Utilities?.ShowNotification("Suit HUD hidden. Turn it back on in its settings: " + Plugin.KeyText(SuitSettings.KeySettings), 5000);
                Idle();
            }
            else if (left)
            {
                if (tab >= 0) { if (s.Tab != tab) { s.Tab = tab; Plugin.SaveSettings(); } }
                else if (sw >= 0) Plugin.ToggleSwitch(sw);
                else
                {
                    dragging = true; moved = false;
                    grab = new Vector2(screen.X + screen.Width * s.X, screen.Y + screen.Height * s.Y) - mouse;
                }
            }
        }
        catch (Exception e) { Idle(); Plugin.LogThrottled("panel mouse: " + e.Message); }
    }

    /// <summary>The cursor is gone (or the panel): save a move and drop the highlights.</summary>
    public static void Idle()
    {
        if (dragging && moved) Plugin.SaveSettings();
        if (dragging || over) SharedCursor.Release(Owner);
        dragging = moved = over = false;
        SuitPanel.HoverTab = -1;
        GaugePanel.HoverSwitch = -1;
    }
}
