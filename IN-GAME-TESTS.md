# In-game tests

Checked in game on a Sigma Draconis Expanse 2 single-player creative world (2026-11-28):

- [x] The panel shows in a cockpit with **Only on foot** off, and is hidden there with it on.
- [x] In a seat the game's own suit HUD is left out while the panel shows (state icons and key hints, speed dial, gravity dial and lines, air and temperature line); the ship's readouts stay.
- [x] The settings window's status line says why the panel is hidden.

Checked with the preview tool only, still to be run in game:

- [ ] Each of the six styles on foot, with and without its background, at several sizes.
- [ ] A level under 10 %: the warning in each style (blinking row, red ring, red lights along the route strip's foot).
- [ ] Keys tab: rebind each hotkey, clear one, put the defaults back; the keys work after a restart.
- [ ] EMP: while the game scrambles the HUD, the panel goes and the game's own suit HUD shows (scrambled); the panel is back when it ends. The settings' status line says "an EMP is scrambling the HUD".
- [ ] Gauge, reticle and strip styles: click each switch (helmet, jetpack, dampeners, antenna, lights) with the cursor held.

## Shared mouse cursor (added 2026-11-28)

- [ ] On foot, hold Ctrl+Alt: click tabs and switches; drag the panel, mouse wheel sizes it, right click hides it (the settings show it again). It stays put after a restart.
- [ ] Keys tab: bind a side mouse button; it brings up the cursor here and in the other Protogen plugins.

## Seat changes (checked in game 2026-12-06)

- [x] In a seat above the world speed limit (Flip and Burn), the panel shows the true speed, as the Virtual Displays FLIGHT screen does.
- [x] In a seat the game's "Dampeners OFF" warning is gone and the panel's dampeners icon follows the ship's dampeners.
- [x] The lone "O" (left over from SDX2's H2O icon) is gone, on foot and in a seat; the ship's own H2O label stays.
- [x] In a seat with the ship's dampeners off, the panel's dampeners mark blinks red in every style (amber in the red drum); it is normal again with them on, and on foot.

## Review fixes for the seat changes (2026-12-06), still to be run in game

- [ ] Controlling a large turret from a cockpit, the dampeners mark follows the ship's dampeners (no red blink with them on). From a turret entered on foot there is no alert.
- [x] Leave a world for the main menu and load another: the speed in a seat is still the true speed. (checked in game 2026-12-06)

## Recorded panel (2026-12-06), checked in game 2026-12-06

The panel is now laid out only when something it shows changes, and the recorded sprites are replayed in between.

- [x] Each style looks as before, on foot and in a seat, with and without its background.
- [x] Readings still follow the suit at once: speed while moving, a switch flipped by its key or by a click.
- [x] Blinks still run: a level under 10 % (and the cyan panel's static in its warning row), the red dampeners mark in a seat.
- [x] Red drum: the gravity dial still turns smoothly as you look around.
- [x] Cursor held: tabs and switches still highlight under it; dragging and the wheel move and size the panel smoothly.
- [x] Settings window: the preview follows a change of style, background, opacity and tab.

## Settings window rows (2026-12-06), checked in game 2026-12-06

- [x] Settings tab: the Style and Tab lists and the four sliders no longer touch the rows beside them.
- [x] The preview of every style ends above the Defaults and Close buttons (the taller styles are drawn smaller, centred).

## Clicks over another plugin's screen (2026-12-06), checked in game 2026-12-06

- [x] With the panel lying over a Virtual Displays screen, cursor held: a click on a tab or a switch works the panel and the screen under it does nothing. Dragging and the wheel on the panel move and size the panel only.
- [x] With the cursor off the panel, the Virtual Displays screen takes clicks and the wheel as before.

## Other plugins' HUD panels in the preview (2026-12-07), partly checked in game 2026-12-07

The plugin tells the other Protogen plugins where its panel is, and shows theirs in the settings' preview (HudAreasApi.cs, the same file in each plugin; they meet in a table shared by the plugins, so no world is needed).

- [x] Settings tab, in a world, **Preview the whole screen** on: the preview is the screen, small, with the suit panel where it is on the HUD. The Across, Down and Size sliders move and size it there. (checked in game 2026-12-07 by the testing session; the Size slider was not tried)
- [x] With Virtual Displays' HUD panels set up: each shows as a blue outline labelled "Virtual Displays: Panel n - app", faint with "(hidden)" while it is not drawn. (checked in game 2026-12-07 by the testing session)
- [x] Move the suit panel over one of them: that outline turns red; it is blue again once they are apart. (checked in game 2026-12-07 by the testing session)
- [ ] A temporary picture of another plugin (Camera Overlays' target view, Docking Assist's picture) shows dashed and unfilled where it will come up, also while it is down; it turns red when the suit panel is moved over that place. (2026-12-07: the Docking picture showed dashed and unfilled; red over it not tried)
- [ ] The game's own HUD parts (toolbar, chat, ship status and so on) show in grey, labelled "Game: ...". With **Hide the game's suit HUD** on, the game's suit plate and gravity indicator are not shown; with it off they are. (2026-12-07: with the setting on, the two were left out; off not tried)
- [ ] An area covering the whole screen (a full-screen camera view) is not shown.
- [ ] **Preview the whole screen** off: the panel alone, large, as before.
- [x] Virtual Displays' HUD tab preview shows "Suit HUD: Suit panel" where the panel is, faint while it is hidden (in a seat with **Only on foot** on). (checked in game 2026-12-07 by the testing session)
- [ ] Leave the world and load another: both previews still show each other's panels. (2026-12-07: the panel came back after a reload; the settings were not reopened)
- [x] From the main menu (Pulsar's Config button): the preview shows the suit panel and the other plugins' outlines (marked hidden where they need a world), and nothing fails. (checked in game 2026-12-07 by the testing session)


## Fixes from the 2026-12-07 test, partly checked in game 2026-12-07

- [x] Open the pause menu (Esc), then Pulsar's plugin list from it: the suit panel is not drawn over them. It is back when the menu closes. (pause menu checked in game 2026-12-07 by the testing session; Pulsar's list not reported)
- [ ] The panel still shows while you type in chat, while the cursor key is held, and behind the plugin's own settings window. It is not drawn over the terminal or the G menu.
- [x] Settings window: only the open tab's button is highlighted (Settings, Keys, Help). (checked in game 2026-12-07 by the testing session)
- [ ] Whole-screen preview: labels of neighbouring outlines no longer lie over each other (the second goes to its box's bottom left, or is left out), and hidden outlines can be read, from the main menu too.

## Preview sampling (2026-12-07, from the hub review), still to be run in game

The other areas are now asked for four times a second instead of every frame (inside the shared HudAreasApi.cs, so in every plugin's preview).

- [ ] The outlines still show and follow a change (another plugin's panel switched on or off, **Hide the game's suit HUD** ticked) within a moment; the suit panel itself still follows the sliders at once.

## Preview: always the whole screen, drag and size (2026-12-08), still to be run in game

The **Preview the whole screen** setting is gone: the preview is always the whole screen, with the panel as it looks. The checks above that mention the setting being off no longer apply.

- [x] Settings tab: drag the panel in the preview. It follows the mouse, stays on the small screen, and the Across and Down sliders follow. The panel on the HUD is there after closing, and after a restart. (checked in game 2026-12-10)
- [x] Drag the amber corner at the panel's bottom right: the panel grows and shrinks with its top left corner staying put, between 50 % and 200 %, and the Size slider follows. (checked in game 2026-12-10)
- [ ] A click on the preview outside the panel does nothing; the sliders, lists and buttons still work as before.
- [x] The preview heading and the status line don't run into each other (the status line is now under the heading; seen in the second 2026-12-10 recording with the long reason).
- [ ] Virtual Displays' HUD tab: drag and resize "Suit HUD: Suit panel" there. The suit panel on the HUD moves and sizes with it, keeps its shape, and is still there after a restart.
- [ ] With Suit HUD's settings open on another monitor or after reopening: its sliders show the place Virtual Displays gave it.

## From the 2026-12-10 recording

Seen in the recording (in a seat, cyan panel at the bottom left): the preview is the whole screen with the panel in it and the other plugins' and the game's outlines; the heading and the status line stay apart; the panel is not drawn under Pulsar's plugin list or Virtual Displays' settings; Virtual Displays' HUD tab moves the suit panel's outline.

- [x] Settings window: nothing looks picked when a tab opens (not the first key's button on the Keys tab, not Close on Help, not the "Suit HUD on" box). (seen in the second 2026-12-10 recording, all three tabs)

- A large dashed outline flashes in the preview's background for about half a second now and then (seen once in the first 2026-12-10 recording). It was another plugin's temporary area, reported only briefly; fixed in Camera Overlays (2026-12-10), nothing to change here.
- [x] The status line ("In game: ...") is on its own line under the preview heading and no longer runs into it, also with a long reason ("hidden, the game's HUD is hidden or minimal"). (seen in the second 2026-12-10 recording)

## Star Map mod's full-screen map (2026-12-11), still to be run in game

The Star Map mod is still in development and not released, so these need the local mod pack. With the 3D Star Map plugin instead, no signal is used: its full map is a game screen and the panel is not drawn under it.

- [x] With the 3D Star Map plugin: open its full-screen map. The suit panel is not drawn over it and the game's suit bars don't come back; both are as before when the map closes. (the panel hid under the map, passed in game 2026-12-12, reported by the testing session; the game's suit bars were not reported on)

The panel listens for the Star Map mod's "full-screen map is open" mod message (channel 40718001) and is not drawn while it is open.

- [ ] In a world with the Star Map mod: open its full-screen map. The suit panel goes; it is back within a moment of closing the map.
- [ ] With the map open, Suit HUD's settings status line reads "In game: hidden, the Star Map mod's full-screen map is open".
- [ ] In a world without that mod the panel shows as before.
- [ ] With the map open and "Hide the game's suit HUD" on, the game's suit bars and gravity dial do not come back over the map.

## Patches applied at the first Update (2026-12-11), still to be run in game

The three Harmony patches are now applied at the plugin's first Update instead of in Init, so a plugin that loads later and patches a small per-frame game method (Drydock's grey backdrop, skybox changers) is not skipped on .NET 10.

- [ ] The panel still draws, the game's suit HUD and gravity indicator are still hidden with "Hide the game's suit HUD" on.
- [ ] No "patching failed" line from ProtogenSuitHud in the game log.
- [ ] With Drydock loaded as well: its grey backdrop applies.

## From the 2026-12-12 test run (Pulsar, SDX2 map mod test world)

Passed: the panel draws on foot and seated with the patches applied at the first Update; no "patching failed" line in the log; Drydock's grey and white backdrops apply; the Star Map mod's full-screen map hides the panel and it is back about 2.5 s after closing (the status-line text was not checked).

Failed: with the Better Side Chat plugin, opening chat hid the panel until chat closed. The panel only knew the game's own chat window by name. Fixed: any focused window whose name contains "chat" no longer counts as a menu.

- [x] With Better Side Chat: open chat (Enter). The suit panel stays while you type and after chat closes. (passed in game 2026-12-12, reported by the testing session)
- [ ] Without it (the game's own chat): the same.

## Chat match by name ending (2026-12-12, hub review note)

- [x] With Better Side Chat: the panel stays while chat is open. (2026-12-12, Interim, seated; the log names the window "Better Side Chat")
- [ ] With the game's own chat: the panel stays while chat is open. (not run: Better Side Chat replaces the game's chat in the current profile)
- [x] With Chat Filter or Resizable Chat: the panel is not drawn while that plugin's settings window is open in a world. (2026-12-12, both checked, opened from the pause menu's plugin list)
