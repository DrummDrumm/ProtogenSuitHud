# Protogen Systems Suit HUD

A Space Engineers client plugin (Pulsar). It draws a suit readout panel on the HUD while you are on foot (or in a seat too, if you choose), in one of six styles:
- **Wrist panel (cyan):** a row of state icons, tabs, and four bars with a warning row for a critical level.
- **Red drum:** two red wings either side of a tall oxygen drum, with a propellant / power counter, a health bar, a notice and state lamps.
- **Systems panel (columns):** a header bar, a tall coloured column for each reading, tab buttons down the right and the state icons along the foot.
- **Gauge panel (red frame):** switches you can click, a big speed readout, a green status line, thin bars and a ring gauge.
- **Lock reticle (Protogen):** four ring gauges round the speed, in the 3D Star Map's Protogen colours, with click switches and a readings panel.
- **Route strip (Belter):** a low, wide strip in the 3D Star Map's Belter colours, with block bars and click switches.

![The panel with its background](docs/panel-low-background.png)
![The panel without its background](docs/panel-low-transparent.png)
![The red style with its background](docs/red-ok-background.png)
![The red style without its background, oxygen critical](docs/red-low-transparent.png)

Made for the Sigma Draconis Expanse 2 server, and it works on any world. See [IN-GAME-TESTS.md](IN-GAME-TESTS.md) for what has and has not been checked in game.

## Install
Pulsar → Plugins → **Protogen Systems Suit HUD** → enable, restart the game. For a local build, run
`Deploy-LocalDev.ps1` (with the game closed), then enable it under Pulsar's local plugins.

**Bugs, questions and feature requests:** join the [Protogen Systems Discord](https://discord.gg/7385kKGj8T), or open an
[issue on GitHub](https://github.com/DrummDrumm/ProtogenSuitHud/issues). For a bug, say what you were doing and what happened, and
add a screenshot or your game log if you can (check the log for personal details before posting it).

## Use
- The panel sits in the bottom right corner while you walk or fly the suit. Untick **Only on foot** in the settings to keep it in a seat or cockpit; the speed is then the ship's.
- If the panel is missing, open the settings: the line under the preview heading says why it is hidden (in a seat, the game's HUD hidden or minimal, turned off, no living character, an EMP, the Star Map mod's full-screen map open). Under a menu or another full-screen window it is not drawn either.
- While an EMP scrambles the HUD (your suit, or the grid you sit on, is disrupted), the panel goes and the game's own suit HUD is back with its scrambled readings. The panel returns when the EMP wears off.
- Under the Protogen Systems 3D Star Map plugin's full-screen map the panel is not drawn, as under any menu, and the game's own suit HUD stays hidden with it; the panel is back when the map closes. The plugin's pinned map, map window and destination view show as outlines in the settings preview.
- The same goes for the full-screen map of the Protogen Star Map mod. That mod is still in development and not released; until it is, this does nothing.
- **Background** on: a dark plate behind the panel. Off: the panel is drawn straight over the game view.
- A level under 10 % turns its row yellow, and a warning blinks in its bar.
- On SDX2 the propellant row reads **H2O** (the suit's Water gas). Elsewhere it reads **H2**.

| Keys (unless changed) | What they do |
|---|---|
| Ctrl+Alt+' | settings (also Pulsar's Config button) |
| Ctrl+Shift+' | background on/off |
| Ctrl+Alt+= | next tab (every style but the red drum) |
| Ctrl+Shift+= | next style |
| hold Ctrl+Alt | the mouse cursor: click a tab to show it, or a switch (gauge, reticle and strip styles) to flip it; drag the panel to move it, mouse wheel to resize it, right click to hide it; let go to return to the game. This key is shared by all the Protogen Systems plugins and can be changed, also to a side mouse button |

Change these on the settings window's **Keys** tab: click a key's button, then press the new key with Ctrl, Alt or Shift held (Esc cancels, Delete clears it). The **Mouse cursor key** button there sets the key held for the cursor: press a key or a side mouse button, or hold modifiers and let go. The `'` and `=` keys are the defaults because the game binds nothing to them: its own controls fire whatever modifiers are held, so a key the game also uses triggers both. While Ctrl+Alt brings up the cursor, the game's own Ctrl+Alt+mouse wheel (your character's turning speed) does not reach the game; set another cursor key if you use it. These are the plugin's own keys; the suit's keys (helmet, jetpack and so on) are set in the game's controls, and the panels show whatever is bound there.

The settings window has three tabs, **Settings**, **Keys** and **Help** (what each style shows). Settings: on/off, style, background, only on foot, hide with the game's HUD, hide the game's suit HUD, tab, size, opacity and position. The preview is the whole screen, small, with the panel as it looks where it is on the HUD: drag the panel to move it, or the corner at its bottom right to size it. It also shows an outline for each HUD panel of the other Protogen plugins that are loaded (blue) and each part of the game's own HUD (grey), so you can keep them apart. An outline is faint while its panel is hidden, dashed for one that only comes up for a while (a target or docking picture, shown where it will be), and red while the suit panel covers it. The other plugins show this panel as an outline in their previews, and Virtual Displays' HUD tab can move and size it. They are saved in `%AppData%\SpaceEngineers\Storage\ProtogenSuitHud.ini`.

## Red drum style

| Part | Shows |
|---|---|
| Drum (centre) | oxygen: amber up to the level, pale when under 10 % |
| Counter (left) | propellant (H2O or H2) over suit power, each 00 to 99 (full reads 100) |
| Bar (right) | health, with its number beside it |
| ATMO pip (left) | air outside: green breathable, amber thin, red none |
| TEMP pip (left) | temperature: blue freezing, light blue cold, green fine, amber hot, red burning |
| VEL gauge (under the drum) | speed: 15 ticks, full at 100 m/s, with the number beside it |
| GRAV gauge (bottom right) | gravity: 15 ticks, full at 1 g, with the number beside it |
| Round dial (top left) | gravity as the game's own dial shows it: filled from the side gravity pulls to, half full when you look level, empty in zero g. The plate's corner gives it in g |
| Notice | **SUIT STATUS / NOMINAL**; under 25 %: **<level> LOW / LIMITED USE**; under 10 %: **WARNING / <level> CRITICAL**, blinking. It names the lowest of oxygen, propellant, suit power and health |
| Lamps | HELM, JET, DAMP, MAG (boots), ANT (suit antenna), LAMP (suit lights): filled when on. The letter at a lamp's right end is its key, read from the game's controls |

This style has no tabs.

## Systems panel style

![The systems panel](docs/deck-low-background.png)
![Its tabs](docs/deck-tabs.png)

- The header bar has the speed in m/s.
- Each reading of the tab is a tall column, filled from the bottom, with its value on a plate at the foot. Oxygen is blue, propellant red-orange, power tan, health green, temperature orange; the rest are teal.
- The tabs are the buttons down the right: SUIT, MED, THRUST, ENVIRO, COM. They show the same pages as the cyan style (below); the SUIT page also has a temperature column. Change tab with Ctrl+Alt+= or hold Ctrl+Alt and click one.
- A critical reading turns red and blinks, and its warning shows at the left of the foot.
- Along the foot are the same state icons as the cyan style, each with its key.

## Gauge panel style

![The gauge panel](docs/gauge-low-background.png)
![Its tabs](docs/gauge-tabs.png)

- **Switches** (top left): helmet, jetpack, dampeners, antenna and lights, each with its key. Hold Ctrl+Alt for the mouse cursor and click a switch to flip it; the plugin calls the same action as the game's key. Mag boots are shown only (the game has no switch for them).
- **Speed** (top right), with gravity, the air outside and the temperature under it.
- **Status line** (green): the first critical level of the tab, else of the suit's four levels, else NOMINAL; suit power in ten blocks at its right.
- **Tabs**: SUIT, MED, THRUST, ENVIRO, COM, the same pages as the cyan style, a thin bar for each reading.
- **Ring**: propellant; on MED health, on ENVIRO oxygen, on COM suit power.

## Lock reticle style

![The lock reticle](docs/reticle-low-background.png)
![Its tabs](docs/reticle-tabs.png)

- **Rings**, outside in: oxygen, propellant, suit power, health, each in 40 segments, round the speed. A critical ring turns red, and the dashed outer ring blinks red while any level is critical.
- **Systems** (left): the same click switches as the gauge style, each with its key.
- **Readings** (right): the tab's readings, then gravity, the air outside, temperature and antenna range, then the notice (gold when a level is critical).
- **Tabs**: the buttons along the foot.

## Route strip style

![The route strip](docs/strip-low-background.png)
![Its tabs](docs/strip-tabs.png)

- About half the height of the other styles.
- **Header**: the tabs as words (click one, or use the next-tab key) and the notice at the right.
- **Left**: speed, gravity, the air outside, temperature and antenna range.
- **Middle**: the tab's readings as block bars with a marker.
- **Right**: the click switches, two to a row.
- Along the foot: a red tick ruler over a row of small lights, yellow to pale green. The lights blink red while a level is critical.

## Tabs (cyan style)

| Tab | Rows |
|---|---|
| SUIT | oxygen, propellant, suit power, health |
| MED | health, food and radiation (when the world has those stats), oxygen |
| THRUST | propellant, speed (bar full at 100 m/s), jetpack, dampeners |
| ENVIRO | air outside, gravity (bar full at 1 g), temperature, helmet seal |
| COM1 | suit antenna on/off, its range (bar full at 500 m), suit power |
| COM2 | no page yet (drawn dim and skipped) |

## Icons (cyan style)

Your speed in m/s is at the top left. Then the icons, lit when on and dim when off, left to right. The small letter at an icon's top right is the key that switches it, read from the game's controls (so it follows a rebind):

1. Helmet closed.
2. Magnetic boots.
3. Dampeners (the game's triangle sign).
4. Breathable air outside.
5. Suit antenna broadcasting.
6. Jetpack.
7. Suit lights.
8. In gravity.

## How it works
- `ClientPlugin/Core/SuitPanel.cs` draws the panel in the mock-up's 560 x 260 units on a small canvas interface. It has no game code, so the preview tool draws it too.
- `ClientPlugin/Core/RedPanel.cs` draws the red style in 600 x 280 units. Its fixed line work (outlines, glow, plates) is painted once by `Raster.cs` into one mask per colour and tinted when drawn; the readings are drawn live over it.
- `ClientPlugin/Core/DeckPanel.cs`, `GaugePanel.cs`, `ReticlePanel.cs` and `StripPanel.cs` draw the other styles the same way. Ring segments are baked as small masks, because the canvas draws only rectangles, text and tinted pictures.
- `ClientPlugin/Core/SuitArt.cs` makes the icons and the bars' static in code and writes them as PNG files to `%AppData%\SpaceEngineers\Storage\ProtogenSuitHud` on first load.
- `ClientPlugin/SuitReader.cs` reads your character ten times a second: the values the game's own suit HUD shows when nothing scrambles it.
- The plugin only reads and draws. Nothing is sent to the server.
- The panel reads the suit directly, so it is not drawn while the game scrambles the HUD's readings (`MyHudEmpDistortion.IsActive`); the game's suit HUD is then left as it is.
- While the panel shows, the game's own suit HUD is not drawn: the four bars (health, suit power, oxygen, propellant), the speed dial, state icons and their key hints, the "Cycle HUD" hint (the key still works), gravity dial and the air, temperature and gravity lines under the toolbar, and on foot the dampeners too (in a seat they are the ship's and stay). The draw of those HUD parts is skipped; the HUD definition isn't changed, so they are back when the panel goes. The toolbar, inventory bar, build hints and warnings stay.
- What to hide is worked out from what each HUD element reads (its stat and the stats in its show condition), not from where it sits, so it fits the game's HUD and a mod's or server's own HUD definition alike. A block made only of suit elements is skipped whole; in a mixed block only the suit elements are left out. A mod's own suit stat (any `player_` stat) counts as a suit level.
- The panels also follow the world: the propellant reads H2O when the suit carries Water and H2 otherwise, and food and radiation rows appear only when the world has those stats.

## Build / deploy
`.\Deploy-LocalDev.ps1` builds net10.0 and copies it to Pulsar's `Local\ProtogenSuitHud` folder. Select the plugin in Pulsar and restart the game.

## Preview tool
`Preview/` draws the panel with GDI+ into PNG files (every style, with and without its background, every tab, and in the corner of a 1920 x 1080 screen):

```powershell
dotnet build Preview/Preview.csproj -c Release; Preview\bin\Release\net48\SuitHudPreview.exe docs\preview-out
```

The preview uses the Bahnschrift font. The game draws the text in its own font.

## Changes

### 0.2.0
- In a seat: true speed with Flip and Burn, the ship's dampeners (a turret reads the ship it sits on).
- The panel is laid out only when what it shows changes; in between the recorded sprites are replayed.
- Settings: the preview is the whole screen, small. Drag the panel to move it, drag its corner to size it. Other plugins' HUD panels and the game's HUD parts show as outlines. A status line under the preview heading says whether the panel is drawn in game, and why not.
- The panel is not drawn under a menu or another full-screen window (pause menu, plugin list, terminal, the 3D Star Map plugin's full map). Chat, also a chat plugin's window, doesn't count.
- The panel is not drawn under the Star Map mod's full-screen map (that mod is still in development and not released).
- A click on the panel no longer goes to another plugin's screen under it.
- The patches are applied at the plugin's first update, so plugins that load later and patch small game methods keep working on .NET 10.
- A move made from another plugin's layout view is saved, also when the game closes right after.

### 0.1.0
- First release.

## Disclaimer

Protogen Systems is an unofficial fan project. I made these plugins for my own personal use on the Sigma Draconis
Expanse 2 server; they are free, and anyone is welcome to use and enjoy them. The name is a nod to *The Expanse*.
This project is not affiliated with, endorsed by or sponsored by the creators or rights holders of *The Expanse*,
Keen Software House (Space Engineers), or the Sigma Draconis server. All trademarks belong to their respective owners.
