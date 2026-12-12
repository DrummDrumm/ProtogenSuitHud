using System;
using Sandbox.ModAPI;

namespace ProtogenSuitHud;

/// <summary>
/// Whether the Protogen Star Map mod has its full-screen map open. That mod is still in development and not released;
/// until it is, nothing sends this. (The 3D Star Map plugin needs none of this: its full map is a game screen, and the
/// panel is not drawn under any screen that takes the focus, see Plugin.UnderMenu.) The mod says so with a mod message (true on
/// opening and twice a second while open, false on closing); two seconds without one counts as closed, so a world
/// that unloads with the map open does not leave this plugin's panels hidden. Without the mod nothing is ever heard
/// and this is always false.
/// </summary>
internal static class StarMapSignal
{
    private const long Channel = 40718001;
    private static bool listening;
    private static long openAt;

    public static bool MapOpen
    {
        get
        {
            try
            {
                if (!listening)
                {
                    var u = MyAPIUtilities.Static;
                    if (u == null) return false;
                    u.RegisterMessageHandler(Channel, Heard); // kept for the life of the game: the list is never cleared
                    listening = true;
                }
                if (openAt == 0) return false;
                // a clock that does not go back, so a stale "open" can't look fresh
                long age = System.Diagnostics.Stopwatch.GetTimestamp() - openAt;
                return age >= 0 && age < 2 * System.Diagnostics.Stopwatch.Frequency;
            }
            catch { return false; }
        }
    }

    /// <summary>Stops listening (the plugin is going).</summary>
    public static void Unlisten()
    {
        if (!listening) return;
        try { MyAPIUtilities.Static?.UnregisterMessageHandler(Channel, Heard); } catch { }
        listening = false; openAt = 0;
    }

    private static void Heard(object message)
    {
        openAt = message is bool open && open ? Math.Max(1, System.Diagnostics.Stopwatch.GetTimestamp()) : 0;
    }
}
