namespace ProtogenSuitHud;

/// <summary>The Help tab's text: a title and its lines (split on \n) per topic. Lines are kept short: the box doesn't wrap.</summary>
public static class SuitHelp
{
    public static readonly string[][] Topics =
    {
        new[] { "What it does",
            "Draws a suit readout panel while you are on foot, in the bottom\n" +
            "right corner. It only reads your suit and draws: nothing is sent\n" +
            "to the server." },
        new[] { "Keys",
            "Change them on the Keys tab. Unless changed:\n" +
            "Ctrl+Alt+'   this window\n" +
            "Ctrl+Shift+'   background on / off\n" +
            "Ctrl+Alt+=   next tab (every style but the red drum)\n" +
            "Ctrl+Shift+=   next style\n" +
            "Hold Ctrl+Alt   mouse cursor: click a tab, or a switch of\n" +
            "the gauge, reticle or strip style; drag the panel to move\n" +
            "it, wheel to resize, right click to hide. Let go to return.\n" +
            "That key can be changed (a side mouse button works) and is\n" +
            "shared by all the Protogen plugins.\n" +
            "The ' and = keys are the defaults because the game binds\n" +
            "nothing to them. A key the game also uses does both things.\n" +
            "These are the plugin's keys. The suit's own keys (helmet,\n" +
            "jetpack...) are set in the game's controls." },
        new[] { "Background",
            "On: a dark plate sits behind the panel.\n" +
            "Off: the panel is drawn straight over the game view." },
        new[] { "Style: Wrist panel (cyan)",
            "Four bars a tab. Above them: your speed, then the state icons.\n" +
            "SUIT: oxygen, propellant, suit power, health.\n" +
            "MED: health, food and radiation (if the world has them), oxygen.\n" +
            "THRUST: propellant, speed, jetpack, dampeners.\n" +
            "ENVIRO: air outside, gravity, temperature, helmet seal.\n" +
            "COM1: suit antenna, its range, suit power.\n" +
            "A level under 10 % turns yellow and a warning blinks in its bar.\n" +
            "Icons, left to right: helmet, magnetic boots, dampeners,\n" +
            "breathable air, antenna, jetpack, lights, gravity.\n" +
            "The small letter by an icon is the key that switches it,\n" +
            "as bound in the game's controls." },
        new[] { "Style: Red drum",
            "One page, no tabs.\n" +
            "Drum: oxygen. Counter: propellant over suit power. Bar: health.\n" +
            "ATMO pip, left: air outside. Green breathable, amber thin,\n" +
            "red none.\n" +
            "TEMP pip: blue freezing, light blue cold, green fine, amber\n" +
            "hot, red burning.\n" +
            "VEL, under the drum: speed, full at 100 m/s.\n" +
            "GRAV, bottom right: gravity, full at 1 g.\n" +
            "Round dial, top left: gravity as the game's dial shows it. It\n" +
            "fills from the side gravity pulls to: half when you look level.\n" +
            "Notice: names the lowest of the four levels. LOW under 25 %,\n" +
            "a blinking WARNING under 10 %.\n" +
            "Lamps: HELM helmet, JET jetpack, DAMP dampeners, MAG boots,\n" +
            "ANT suit antenna, LAMP suit lights. Filled when on.\n" +
            "The letter at a lamp's right end is its key, as bound in\n" +
            "the game's controls." },
        new[] { "Style: Systems panel (columns)",
            "A tall coloured column for each reading, its value on a\n" +
            "plate at the foot. Speed is in the header bar.\n" +
            "Tabs are the buttons down the right: SUIT, MED, THRUST,\n" +
            "ENVIRO, COM. They show the same pages as the cyan panel;\n" +
            "SUIT also has a temperature column.\n" +
            "A critical reading turns red and blinks, and its warning\n" +
            "shows at the foot, left.\n" +
            "Along the foot: the same state icons as the cyan panel,\n" +
            "each with its key." },
        new[] { "Style: Gauge panel (red frame)",
            "Left: a switch for helmet, jetpack, dampeners, antenna and\n" +
            "lights, each with its key. Hold the cursor keys and click a\n" +
            "switch to flip it, as its key would. Mag boots only show.\n" +
            "Top right: speed, then gravity, air outside and temperature.\n" +
            "Green line: the suit's status, and suit power in ten blocks.\n" +
            "Tabs: SUIT, MED, THRUST, ENVIRO, COM, a thin bar a reading.\n" +
            "Ring: propellant; health on MED, oxygen on ENVIRO, suit\n" +
            "power on COM." },
        new[] { "Style: Lock reticle (Protogen)",
            "In the 3D Star Map's Protogen colours.\n" +
            "Rings, outside in: oxygen, propellant, suit power, health,\n" +
            "round your speed. A critical ring turns red, and the dashed\n" +
            "outer ring blinks red.\n" +
            "Left: the switches, clickable as on the gauge panel.\n" +
            "Right: the tab's readings, then gravity, air outside,\n" +
            "temperature and antenna range, then the notice.\n" +
            "Tabs: the buttons along the foot." },
        new[] { "Style: Route strip (Belter)",
            "Low and wide, in the 3D Star Map's Belter colours.\n" +
            "Tabs: the words on the header. The notice is at its right.\n" +
            "Left: speed, gravity, air outside, temperature, antenna.\n" +
            "Middle: the tab's readings as block bars.\n" +
            "Right: the switches, clickable as on the gauge panel.\n" +
            "Foot: a tick ruler over a row of lights. The lights blink\n" +
            "red while a level is critical." },
        new[] { "Propellant",
            "On Sigma Draconis Expanse 2 the suit burns water, so the row\n" +
            "reads H2O. Elsewhere it reads H2." },
        new[] { "The game's own suit HUD",
            "With \"Hide the game's suit HUD\" on, these are left out while\n" +
            "the panel shows: the health, suit power, oxygen and propellant\n" +
            "bars, the speed dial, state icons and their key hints, the\n" +
            "Cycle HUD hint (Tab still cycles), gravity dial and the air,\n" +
            "temperature and gravity lines, and the dampeners. In a seat\n" +
            "the panel shows the ship's speed and the ship's dampeners.\n" +
            "This is worked out from what each HUD element reads, so it\n" +
            "also fits a mod's or a server's own HUD layout.\n" +
            "The toolbar, inventory bar and build hints stay. Everything\n" +
            "comes back when the panel is hidden or turned off.\n" +
            "While an EMP scrambles the HUD the panel goes, and the\n" +
            "game's suit HUD is back with its scrambled readings.\n" +
            "Under the 3D Star Map plugin's full-screen map the panel\n" +
            "is not drawn, as under any menu. The same goes for the\n" +
            "Star Map mod's full-screen map (that mod is still in\n" +
            "development and not released). The game's suit HUD stays\n" +
            "away under both." },
        new[] { "The preview",
            "The Settings tab's preview is the whole screen, small, with\n" +
            "the panel as it looks, where it is on the HUD (sample values).\n" +
            "Drag the panel to move it. Drag the corner at its bottom\n" +
            "right to size it. The Size, Across and Down sliders follow.\n" +
            "Outlines: the HUD panels of the other Protogen plugins that\n" +
            "are loaded (blue) and the parts of the game's own HUD (grey).\n" +
            "Faint: hidden right now. Dashed: it only comes up for a\n" +
            "while (a target or docking picture), shown where it will be.\n" +
            "Red: the suit panel covers it.\n" +
            "The game's suit plate and gravity dial are left out while\n" +
            "\"Hide the game's suit HUD\" is on: the panel replaces them.\n" +
            "The other plugins show this panel as an outline in their\n" +
            "previews, and Virtual Displays' HUD tab can move and size it." },
        new[] { "Settings file",
            "Saved in Storage\\ProtogenSuitHud.ini in the Space Engineers\n" +
            "user folder. Defaults (Settings tab) resets everything,\n" +
            "the keys too." },
        new[] { "Bugs, questions and requests",
            "Join the Protogen Systems Discord with the button below,\n" +
            "or at discord.gg/7385kKGj8T. For a bug, say what you were\n" +
            "doing and what happened. A screenshot or your game log\n" +
            "helps; check the log for personal details first." },
    };
}
