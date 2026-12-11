using System;
using Sandbox.ModAPI;

namespace ProtogenSuitHud;

/// <summary>
/// Whether the Protogen Star Map mod has its full-screen map open. The mod says so with a mod message (true on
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
                return openAt != 0 && DateTime.UtcNow.Ticks - openAt < 2 * TimeSpan.TicksPerSecond;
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
        openAt = message is bool open && open ? DateTime.UtcNow.Ticks : 0;
    }
}
