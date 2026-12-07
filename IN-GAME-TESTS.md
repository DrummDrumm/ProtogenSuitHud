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
