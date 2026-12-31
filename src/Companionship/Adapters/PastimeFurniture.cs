using System;
using System.Collections.Generic;
using Companionship.Core;
using ExiledToolkit;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using GameObject = UnityEngine.GameObject;
using Quaternion = UnityEngine.Quaternion;
using Transform = UnityEngine.Transform;
using Vector3 = UnityEngine.Vector3;

namespace Companionship.Adapters;

/// <summary>
/// The furniture she can use for a pastime, and her own action rows for them (PastimeRows). A row is
/// written the first time she wants it, not at load. Main thread only.
/// </summary>
internal static class PastimeFurniture
{
    private const string ModGuid = "com.dev.survivallog.companionship";

    /// <summary>The rows this mod wrote, so a row another mod wrote under the same id is never taken for ours.</summary>
    private static readonly HashSet<IntPtr> _ourRows = new();

    /// <summary>The bookshelves in the house that you aren't using or heading to, on any floor.</summary>
    public static List<long> FreeShelves() => Free(onHerFloor: false, (row, furniture, shows) => shows() is { } buttons && PastimeRows.IsShelf(buttons));

    /// <summary>
    /// The sofas, armchairs, chairs and stools on her floor that you aren't on or heading to. A chair counts with no
    /// buttons too; a sofa still needs one, as before.
    /// </summary>
    public static List<long> FreeSeats() =>
        Free(onHerFloor: true, (row, furniture, shows) =>
            PastimeRows.IsChair(row.ResName) || (shows() is { } buttons && PastimeRows.IsSeat(row.ResName, buttons, () => HasSeatPoint(furniture.InstanceId))));

    /// <summary>
    /// Where she stands to sit on a plain chair or stool (ChairSeats), in front of the seat, and the way she faces
    /// there: towards the chair, like the spot a click on a sofa walks you to. Null when the furniture isn't one of
    /// those chairs.
    /// </summary>
    public static (Vector3 Stand, Quaternion Facing)? ChairStand(long furnitureId)
    {
        if (Chair(furnitureId) is not { } chair) return null;

        var (x, y, z) = chair.Seat.Stand;

        return (chair.Place.Position + chair.Place.Rotation * new Vector3(x, y, z), chair.Place.Rotation);
    }

    /// <summary>
    /// Gives a plain chair or stool's model a SitPoint on its seat if it has none, so the sitting pose can line her up.
    /// False when it isn't one of those chairs or its model isn't there. Nothing but the poses played on that furniture
    /// reads a SitPoint, so it stays on the model. If the game makes a new model for the chair, the next sit adds one.
    /// </summary>
    public static bool GiveSeatPoint(long furnitureId)
    {
        if (Chair(furnitureId) is not { } chair || Model(furnitureId) is not { } model) return false;

        if (model.transform.Find(PastimeRows.SeatPoint) == null) AddSeatPoint(model.transform, chair.Seat);

        return true;
    }

    /// <summary>The potted plants and growing planters inside on her floor.</summary>
    public static List<long> FreePlants() =>
        Free(onHerFloor: true, (row, furniture, shows) =>
            PastimeRows.IsPlant(row.ResName, () => row.PlantFurnitureID > 0 && IsGrowing(furniture)) && IsInside(furniture));

    /// <summary>The pictures and drawing boards inside on her floor.</summary>
    public static List<long> FreeArt() =>
        Free(onHerFloor: true, (row, furniture, shows) =>
            PastimeRows.IsArt(row.ResName, !string.IsNullOrEmpty(row.ActionPos), row.SlotType == 0) && IsInside(furniture));

    /// <summary>The storages, sinks, baths and toilets inside on her floor.</summary>
    public static List<long> FreeToTidy() =>
        Free(onHerFloor: true, (row, furniture, shows) => shows() is { } buttons && PastimeRows.IsTidied(row.ResName, buttons) && IsInside(furniture));

    /// <summary>The yoga mats inside on her floor.</summary>
    public static List<long> FreeMats() =>
        Free(onHerFloor: true, (row, furniture, shows) => PastimeRows.IsYogaMat(row.ResName) && IsInside(furniture));

    /// <summary>
    /// Writes one of her pastime rows into Config_Action if it isn't there yet: a copy of the stock row with the
    /// do-nothing effect, no hold on her stats, and no change to the furniture's look when it starts or ends. False
    /// when the stock row or the effect is missing, or another mod has the id.
    /// </summary>
    public static bool EnsureRow(PastimeRow wanted)
    {
        var config = GameSingleton.Existing<ConfigManager>();
        var table = config?._Config_Action_Dict;

        if (config == null || table == null || config._Config_Effect_Dict?.ContainsKey(PastimeRows.NothingEffect) != true) return false;

        if (!table.ContainsKey(wanted.CopyFrom) || table[wanted.CopyFrom] is not { } stock) return false;

        if (table.ContainsKey(wanted.Id) && table[wanted.Id] is { } existing) return _ourRows.Contains(existing.Pointer);

        var row = new Config_Action();

        HerRow.CopyAll(stock, row);
        row._ID_k__BackingField = wanted.Id;
        row._EffectConfigID_k__BackingField = PastimeRows.NothingEffect;
        row._StartSetState_k__BackingField = "";
        row._EndSetState_k__BackingField = "";
        row._AttributeHold_k__BackingField = new Il2CppSystem.Collections.Generic.List<int>();
        row._During_k__BackingField = wanted.During;

        if (wanted.Doing != null) row._NameDoing_k__BackingField = wanted.Doing;

        table[wanted.Id] = row;
        _ourRows.Add(row.Pointer);
        Claims.AddedRows(ModGuid, nameof(Config_Action), new[] { wanted.Id });

        return true;
    }

    private static bool IsGrowing(Furniture furniture) =>
        AgentTools.GetAgentComponent<PlantComponent>(furniture) is { } plant && plant.State != PlantState.Idle;

    private static bool IsInside(Furniture furniture) =>
        AgentTools.GetAgentComponent<TransformComponent>(furniture) is { } place && !HomeSpots.IsOutside(place.Position);

    /// <summary>
    /// Shown furniture on the home map that passes the test, isn't a target of yours, isn't somewhere she just couldn't
    /// get to and, when asked, is on her floor.
    /// The test gets the furniture's row and a way to read the poses its buttons play, null when it has no buttons.
    /// </summary>
    private static List<long> Free(bool onHerFloor, Func<Config_Furniture, Furniture, Func<List<int>?>, bool> isWanted)
    {
        var found = new List<long>();
        var world = GameSingleton.Existing<BattleLogicWorld>();
        var config = GameSingleton.Existing<ConfigManager>();
        var agents = world?._AgentManager;

        if (world == null || config == null || agents == null || GameCompanion.HerId == 0) return found;

        var all = HomePass.Furniture(agents);
        var herFloor = agents.GetAgentFloor(GameCompanion.HerId);
        var yours = Sleep.YourTargets(world, agents);

        for (var i = 0; i < all.Count; i++)
        {
            var furniture = all[i];

            if (!furniture._IsShow_k__BackingField || !agents.IsHomeMap(furniture._MapConfigId_k__BackingField)) continue;

            if (yours.Contains(furniture.InstanceId) || (onHerFloor && agents.GetAgentFloor(furniture.InstanceId) != herFloor)) continue;

            if (!config._Config_Furniture_Dict.TryGetValue(furniture.AgentConfigId, out var row) || row == null) continue;

            List<int>? Shows() => row.FurnitureFunc is { Count: > 0 } funcs ? ButtonShows(config, funcs) : null;

            if (isWanted(row, furniture, Shows) && !JobRunner.IsBlocked(furniture.InstanceId)) found.Add(furniture.InstanceId);
        }

        return found;
    }

    /// <summary>The pose (Config_Show) of every action on the furniture's buttons.</summary>
    private static List<int> ButtonShows(ConfigManager config, Il2CppSystem.Collections.Generic.List<int> funcs)
    {
        var shows = new List<int>();

        for (var i = 0; i < funcs.Count; i++)
        {
            if (!config._Config_FurnitureFunc_Dict.TryGetValue(funcs[i], out var func) || func?.ActionIds is not { } actionIds) continue;

            for (var j = 0; j < actionIds.Count; j++)
            {
                if (config._Config_Action_Dict.TryGetValue(actionIds[j], out var action) && action != null) shows.Add(action.ShowConfigID);
            }
        }

        return shows;
    }

    /// <summary>
    /// Whether the furniture's model has a SitPoint right under its root, where the sitting pose looks for it
    /// (LieDownPhaseArgs.GetAlignPoint). Without one the game skips the pose and logs an error.
    /// </summary>
    private static bool HasSeatPoint(long furnitureId) => Model(furnitureId) is { } model && model.transform.Find(PastimeRows.SeatPoint) != null;

    /// <summary>The furniture's place and seat when it is a plain chair or stool, or null.</summary>
    private static (TransformComponent Place, ChairSeats.Seat Seat)? Chair(long furnitureId)
    {
        var config = GameSingleton.Existing<ConfigManager>();
        var furniture = GameSingleton.Existing<BattleLogicWorld>()?._AgentManager?.GetAgent(furnitureId);
        var place = furniture == null ? null : AgentTools.GetAgentComponent<TransformComponent>(furniture);

        if (config == null || furniture == null || place == null) return null;

        if (!config._Config_Furniture_Dict.TryGetValue(furniture.AgentConfigId, out var row)) return null;

        return ChairSeats.Find(row?.ResName) is { } seat ? (place, seat) : null;
    }

    /// <summary>The furniture's model in the scene, or null when it has none right now.</summary>
    private static GameObject? Model(long furnitureId)
    {
        var models = GameSingleton.Existing<GameCore.HotUpdate.Battle.Show.BattleShowWorld>()?._AgentModelManager;
        var model = models?.GetAgentModelByLogicInstanceId(furnitureId)?.Obj;

        return model == null ? null : model;
    }

    /// <summary>
    /// A SitPoint right under the model's root, where the sitting pose looks for it, turned the way the chair faces
    /// like the sofas' own.
    /// </summary>
    private static void AddSeatPoint(Transform model, ChairSeats.Seat seat)
    {
        var point = new GameObject(PastimeRows.SeatPoint).transform;
        var (x, y, z) = seat.Point;

        point.SetParent(model, false);
        point.localPosition = new Vector3(x, y, z);
        point.localRotation = Quaternion.identity;
    }
}
