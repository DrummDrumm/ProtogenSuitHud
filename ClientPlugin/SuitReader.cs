using System;
using Sandbox.Game;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.Entities.Character.Components;
using Sandbox.Game.GameSystems;
using Sandbox.Game.SessionComponents;
using Sandbox.Game.World;
using VRage.Game;
using VRage.Game.ObjectBuilders.Definitions;
using VRage.Input;
using VRage.Utils;

namespace ProtogenSuitHud;

/// <summary>Reads your character's suit: the values the game's own suit HUD shows when nothing scrambles it. Read only.</summary>
internal static class SuitReader
{
    private static readonly MyDefinitionId WaterId = new MyDefinitionId(typeof(MyObjectBuilder_GasProperties), "Water");
    private static readonly MyStringHash FoodId = MyStringHash.GetOrCompute("Food"), RadiationId = MyStringHash.GetOrCompute("Radiation");

    /// <summary>The gravity dial's values (see SuitState.GravFill), worked out as the game's own dial does. Every frame.</summary>
    public static void ReadDial(MyCharacter ch, SuitState s)
    {
        var m = ch.PositionComp.WorldMatrixRef;
        VRageMath.Vector3 g = MyGravityProviderSystem.CalculateTotalGravityInPoint(m.Translation);
        if (g.LengthSquared() < 1e-6f) return;
        g.Normalize();
        s.GravFill = (float)((m.Forward.Dot(g) + 1.0) / 2.0);
        s.GravX = (float)m.Right.Dot(g); s.GravY = -(float)m.Up.Dot(g);
    }

    // the keys of the suit's switches, as bound in the game's controls; looked up again every couple of seconds
    private static readonly string[] keys = { "", "", "", "", "" };
    private static DateTime nextKeys;

    private static void ReadKeys()
    {
        if (DateTime.UtcNow < nextKeys) return;
        nextKeys = DateTime.UtcNow.AddSeconds(2);
        var ids = new[] { MyControlsSpace.HELMET, MyControlsSpace.THRUSTS, MyControlsSpace.DAMPING, MyControlsSpace.BROADCASTING, MyControlsSpace.HEADLIGHTS };
        for (int i = 0; i < ids.Length; i++)
        {
            try { keys[i] = MyInput.Static?.GetGameControl(ids[i])?.GetControlButtonName(MyGuiInputDeviceEnum.Keyboard) ?? ""; }
            catch { keys[i] = ""; }
        }
    }

    public static SuitState Read(MyCharacter ch)
    {
        var s = new SuitState();
        var stat = ch.StatComp;
        if (stat?.Health != null && stat.Health.MaxValue > 0) s.Health = stat.Health.Value / stat.Health.MaxValue;
        try
        {
            if (stat != null && stat.TryGetStat(FoodId, out var food) && food != null && food.MaxValue > 0) s.Food = food.Value / food.MaxValue;
            if (stat != null && stat.TryGetStat(RadiationId, out var rad) && rad != null && rad.MaxValue > 0) s.Radiation = rad.Value / rad.MaxValue;
        }
        catch { }
        try { s.Power = ch.SuitEnergyLevel; } catch { }
        var ox = ch.OxygenComponent;
        if (ox != null)
        {
            s.Oxygen = ox.SuitOxygenLevel;
            // SDX2: the jetpack burns water, kept as the suit's Water gas; else vanilla hydrogen
            s.Water = HasWater(ch);
            s.Fuel = ox.GetGasFillLevel(s.Water ? WaterId : MyCharacterOxygenComponent.HydrogenId);
            s.Helmet = ox.HelmetEnabled;
        }
        s.Lights = ch.LightEnabled;
        ReadKeys();
        s.KeyHelmet = keys[0]; s.KeyJetpack = keys[1]; s.KeyDampers = keys[2]; s.KeyAntenna = keys[3]; s.KeyLights = keys[4];
        s.Jetpack = ch.JetpackComp?.TurnedOn == true;
        s.Dampeners = ch.JetpackComp?.DampenersTurnedOn == true;
        s.Magboots = ch.IsMagneticBootsEnabled;
        var radio = ch.RadioBroadcaster;
        s.Broadcasting = radio?.Enabled == true;
        s.AntennaRange = s.Broadcasting ? radio.BroadcastRadius : 0;
        s.EnvOxygen = ch.EnvironmentOxygenLevel;
        try
        {
            var level = MySectorWeatherComponent.TemperatureToLevel(ch.GetOutsideTemperature());
            s.TempValue = ((int)level + 0.5f) / 5f;
            s.Temp = level == MyTemperatureLevel.ExtremeFreeze ? "FREEZE" : level == MyTemperatureLevel.Freeze ? "COLD"
                : level == MyTemperatureLevel.Hot ? "HOT" : level == MyTemperatureLevel.ExtremeHot ? "BURN" : "OK";
        }
        catch { }
        var p = ch.PositionComp.GetPosition();
        s.Gravity = (MyGravityProviderSystem.CalculateNaturalGravityInPoint(p) + MyGravityProviderSystem.CalculateArtificialGravityInPoint(p)).Length() / 9.81f;
        try
        {
            var controlled = MySession.Static?.ControlledEntity;
            var top = controlled?.Entity?.GetTopMostParent() ?? ch;
            if (top is VRage.Game.ModAPI.IMyCubeGrid grid)
            {
                // in a seat: the ship's true speed, and the ship's dampeners
                s.Speed = (float)TrueVelocity.Of(grid).Length();
                // a turret has no dampeners of its own: as the game's HUD does, look at what you controlled before it
                if (controlled is Sandbox.Game.Weapons.MyLargeTurretBase turret && turret.PreviousControlledEntity != null)
                    controlled = turret.PreviousControlledEntity;
                // only a ship controller has the ship's dampeners; anything else keeps the suit's, and raises no alert
                if (controlled is Sandbox.Game.Entities.MyShipController)
                {
                    s.Dampeners = controlled.EnabledDamping;
                    s.DampAlert = !s.Dampeners;
                }
            }
            else if (top?.Physics != null) s.Speed = top.Physics.LinearVelocity.Length();
        }
        catch { }
        var input = MyInput.Static;
        if (input != null)
        {
            bool P(MyStringId c) => input.IsGameControlPressed(c);
            s.MoveX = (P(MyControlsSpace.STRAFE_RIGHT) ? 1 : 0) - (P(MyControlsSpace.STRAFE_LEFT) ? 1 : 0);
            s.MoveY = (P(MyControlsSpace.JUMP) ? 1 : 0) - (P(MyControlsSpace.CROUCH) ? 1 : 0);
        }
        ReadDial(ch, s);
        return s;
    }

    private static bool HasWater(MyCharacter ch)
    {
        var res = ch.Definition?.SuitResourceStorage;
        if (res == null) return false;
        foreach (var r in res) if (r.Id == WaterId) return true;
        return false;
    }
}

/// <summary>
/// A ship's true velocity. On SDX2 the Flip and Burn mod (workshop 2832248541) holds a grid's physics velocity at the world
/// speed limit and keeps the real, faster velocity itself, so the physics reads 1000 m/s at 47 km/s. Its public mod API
/// (mod-message channel 9806650: send "init", the reply is a Dictionary&lt;string, Delegate&gt; with "GetVelocity") gives
/// the real one; elsewhere, or until it answers, the physics velocity. Read only, client side.
/// </summary>
internal static class TrueVelocity
{
    private const long Channel = 9806650;
    private static object session;
    private static VRage.Game.ModAPI.IMyUtilities utilities;
    private static Func<VRage.Game.ModAPI.IMyCubeGrid, VRageMath.Vector3D> getVelocity;

    public static VRageMath.Vector3D Of(VRage.Game.ModAPI.IMyCubeGrid grid)
    {
        if (grid == null) return VRageMath.Vector3D.Zero;
        Hook();
        try { if (getVelocity != null) return getVelocity(grid); } catch { }
        return grid.Physics?.LinearVelocity ?? VRageMath.Vector3D.Zero;
    }

    /// <summary>Lets go of the world and of the mod's delegate. Called while no world is loaded.</summary>
    public static void Reset()
    {
        if (session == null && utilities == null && getVelocity == null) return;
        try { utilities?.UnregisterMessageHandler(Channel, OnMessage); } catch { }
        session = null; utilities = null; getVelocity = null;
    }

    /// <summary>Asks Flip and Burn for its API once per world (a new world drops the old one's).</summary>
    private static void Hook()
    {
        var s = MySession.Static;
        if (s == session) return;
        try { utilities?.UnregisterMessageHandler(Channel, OnMessage); } catch { }
        session = s; utilities = null; getVelocity = null;
        var u = Sandbox.ModAPI.MyAPIGateway.Utilities;
        if (s == null || u == null) return;
        try
        {
            u.RegisterMessageHandler(Channel, OnMessage);
            utilities = u;
            u.SendModMessage(Channel, "init");
        }
        catch { }
    }

    private static void OnMessage(object obj)
    {
        if (getVelocity == null && obj is System.Collections.Generic.Dictionary<string, Delegate> d && d.TryGetValue("GetVelocity", out var v))
            getVelocity = v as Func<VRage.Game.ModAPI.IMyCubeGrid, VRageMath.Vector3D>;
    }
}
