using System.Collections.Generic;
using Companionship.Core;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using Quaternion = UnityEngine.Quaternion;
using Vector3 = UnityEngine.Vector3;

namespace Companionship.Adapters;

/// <summary>A spot in the house by a piece of furniture, and the way she faces there.</summary>
internal sealed record HomePlace(long FurnitureId, Vector3 Position, Quaternion Facing);

/// <summary>
/// The places on her floor of the house she can go to, read once per think. A piece of furniture with a spot to
/// stand at (Config_Furniture.ActionPos, the one a click on it walks you to) gives one: a step back from it for a walk,
/// or the spot itself for a window. Beds, doors and stairs give none. They are places to keep clear of, with you.
/// Spots outside (EnvAreaHelper: terrace and backyard) are left out. Main thread only.
/// </summary>
internal sealed record HomeSpots(Vector3 Her, FloorSpot? You, IReadOnlyList<HomePlace> Open, IReadOnlyList<HomePlace> Windows, IReadOnlyList<FloorSpot> Avoid)
{
    /// <summary>Config_SlotType ids.</summary>
    private const int BedSlot = 7;
    private const int DoorSlot = 8;
    private const int WindowSlot = 9;
    private const int YardSlot = 10;

    /// <summary>How far back from a piece of furniture's spot she stops on a walk, in metres, so she doesn't stand on it.</summary>
    private const float StepBack = 0.6f;

    /// <summary>How far the walkable spot nearest to where she wants to go may be from it.</summary>
    private const float SnapWithin = 0.75f;

    /// <summary>Her floor of the house, or null when she or the game isn't there.</summary>
    public static HomeSpots? Read()
    {
        var world = GameSingleton.Existing<BattleLogicWorld>();
        var config = GameSingleton.Existing<ConfigManager>();
        var agents = world?._AgentManager;
        var her = GameCompanion.HerId == 0 ? null : agents?.GetAgent(GameCompanion.HerId);
        var herPlace = her == null ? null : AgentTools.GetAgentComponent<TransformComponent>(her);

        if (world == null || config == null || agents == null || herPlace == null) return null;

        var herFloor = agents.GetAgentFloor(GameCompanion.HerId);
        var open = new List<HomePlace>();
        var windows = new List<HomePlace>();
        var avoid = new List<FloorSpot>();
        var all = agents.GetAllFurnitures();

        for (var i = 0; all != null && i < all.Count; i++)
        {
            if (all[i] is not { } furniture || !furniture._IsShow_k__BackingField || !agents.IsHomeMap(furniture._MapConfigId_k__BackingField)) continue;

            if (agents.GetAgentFloor(furniture.InstanceId) != herFloor) continue;

            if (!config._Config_Furniture_Dict.TryGetValue(furniture.AgentConfigId, out var row) || row == null || row.SlotType == YardSlot) continue;

            var spot = ActionSpot(world, furniture.InstanceId, row);

            if (row.SlotType is BedSlot or DoorSlot || IsStairs(config, row))
            {
                if (AgentTools.GetAgentComponent<TransformComponent>(furniture) is { } at) avoid.Add(Flat(at.Position));

                if (spot is { } kept) avoid.Add(Flat(kept.Position));

                continue;
            }

            if (spot is not { } place || IsOutside(place.Position)) continue;

            if (row.SlotType == WindowSlot) windows.Add(new HomePlace(furniture.InstanceId, place.Position, place.Facing));
            else open.Add(new HomePlace(furniture.InstanceId, place.Position - place.Facing * Vector3.forward * StepBack, place.Facing));
        }

        return new HomeSpots(herPlace.Position, YourSpot(agents, herFloor), open, windows, avoid);
    }

    /// <summary>The spot a click on the furniture walks you to, and the way you face there. Null when it has none.</summary>
    public static (Vector3 Position, Quaternion Facing)? ActionSpot(BattleLogicWorld world, long furnitureId, Config_Furniture row)
    {
        if (string.IsNullOrEmpty(row.ActionPos)) return null;

        SmartRecommendManager.ResolveFurnitureActionPos(world, furnitureId, row, out var position, out var rotation);

        return position == Vector3.zero ? null : (position, rotation);
    }

    public static FloorSpot Flat(Vector3 position) => new(position.x, position.z);

    /// <summary>
    /// The walkable spot nearest to this one that she can get to from where she is, or null when there is none close
    /// by. TransformComponent.TryGetNearestReachableSameFloor only reads the nav mesh and logs nothing.
    /// </summary>
    public Vector3? Reachable(Vector3 spot)
    {
        if (!TransformComponent.TryGetNearestReachableSameFloor(Her, spot, out var nearest)) return null;

        return Flat(nearest).DistanceTo(Flat(spot)) <= SnapWithin ? nearest : null;
    }

    /// <summary>Stairs: a button that takes you to another floor (Config_FurnitureFunc.JumpMapId).</summary>
    private static bool IsStairs(ConfigManager config, Config_Furniture row)
    {
        var funcs = row.FurnitureFunc;

        for (var i = 0; funcs != null && i < funcs.Count; i++)
        {
            if (config._Config_FurnitureFunc_Dict.TryGetValue(funcs[i], out var func) && func is { JumpMapId: > 0 }) return true;
        }

        return false;
    }

    private static bool IsOutside(Vector3 position) => EnvAreaHelper.IsOutdoorArea(EnvAreaHelper.GetAreaId(position));

    /// <summary>Where you stand, when you are on her floor.</summary>
    private static FloorSpot? YourSpot(AgentManager agents, int herFloor)
    {
        if (agents.GetLeadingRole() is not { } you || agents.GetAgentFloor(you.InstanceId) != herFloor) return null;

        var at = AgentTools.GetAgentComponent<TransformComponent>(you);

        return at == null ? null : Flat(at.Position);
    }
}
