using System;
using System.Collections.Generic;
using Companionship.Core;
using ExiledToolkit;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;

namespace Companionship.Adapters;

/// <summary>
/// The bookshelves and seats she can use for a pastime, and her two action rows for them (PastimeRows). The rows are
/// written the first time she wants one, not at load. Main thread only.
/// </summary>
internal static class PastimeFurniture
{
    private const string ModGuid = "com.dev.survivallog.companionship";

    /// <summary>The rows this mod wrote, so a row another mod wrote under the same id is never taken for ours.</summary>
    private static readonly HashSet<IntPtr> _ourRows = new();

    /// <summary>The bookshelves in the house that you aren't using or heading to, on any floor.</summary>
    public static List<long> FreeShelves() => Free(onHerFloor: false, (row, furniture, shows) => PastimeRows.IsShelf(shows));

    /// <summary>The sofas and armchairs on her floor that you aren't on or heading to.</summary>
    public static List<long> FreeSeats() =>
        Free(onHerFloor: true, (row, furniture, shows) => PastimeRows.IsSeat(row.ResName, shows, () => HasSeatPoint(furniture.InstanceId)));

    /// <summary>
    /// Writes her reading or sitting row into Config_Action if it isn't there yet: a copy of the stock row with the
    /// do-nothing effect, and no change to the furniture's look when it starts or ends. False when the stock row or the
    /// effect is missing, or another mod has the id.
    /// </summary>
    public static bool EnsureRow(PastimeKind kind)
    {
        var config = GameSingleton.Existing<ConfigManager>();
        var table = config?._Config_Action_Dict;
        var (id, copyFrom, during) = kind == PastimeKind.Read
            ? (PastimeRows.ReadId, PastimeRows.ReadFrom, PastimeRows.ReadFor)
            : (PastimeRows.SitId, PastimeRows.SitFrom, PastimeRows.SitFor);

        if (config == null || table == null || config._Config_Effect_Dict?.ContainsKey(PastimeRows.NothingEffect) != true) return false;

        if (!table.ContainsKey(copyFrom) || table[copyFrom] is not { } stock) return false;

        if (table.ContainsKey(id) && table[id] is { } existing) return _ourRows.Contains(existing.Pointer);

        var row = new Config_Action();

        HerRow.CopyAll(stock, row);
        row._ID_k__BackingField = id;
        row._EffectConfigID_k__BackingField = PastimeRows.NothingEffect;
        row._StartSetState_k__BackingField = "";
        row._EndSetState_k__BackingField = "";
        row._During_k__BackingField = during;

        if (kind == PastimeKind.Sit) row._NameDoing_k__BackingField = PastimeRows.SittingName;

        table[id] = row;
        _ourRows.Add(row.Pointer);
        Claims.AddedRows(ModGuid, nameof(Config_Action), new[] { id });

        return true;
    }

    /// <summary>
    /// Shown furniture on the home map that passes the test, isn't a target of yours and, when asked, is on her floor.
    /// The test gets the furniture's row and the poses its buttons play.
    /// </summary>
    private static List<long> Free(bool onHerFloor, Func<Config_Furniture, Furniture, List<int>, bool> isWanted)
    {
        var found = new List<long>();
        var world = GameSingleton.Existing<BattleLogicWorld>();
        var config = GameSingleton.Existing<ConfigManager>();
        var agents = world?._AgentManager;

        if (world == null || config == null || agents == null || GameCompanion.HerId == 0) return found;

        var all = agents.GetAllFurnitures();
        var herFloor = agents.GetAgentFloor(GameCompanion.HerId);
        var yours = Sleep.YourTargets(world, agents);

        for (var i = 0; all != null && i < all.Count; i++)
        {
            if (all[i] is not { } furniture || !furniture._IsShow_k__BackingField || !agents.IsHomeMap(furniture._MapConfigId_k__BackingField)) continue;

            if (yours.Contains(furniture.InstanceId) || (onHerFloor && agents.GetAgentFloor(furniture.InstanceId) != herFloor)) continue;

            if (!config._Config_Furniture_Dict.TryGetValue(furniture.AgentConfigId, out var row) || row?.FurnitureFunc is not { Count: > 0 } funcs) continue;

            if (isWanted(row, furniture, ButtonShows(config, funcs))) found.Add(furniture.InstanceId);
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
    private static bool HasSeatPoint(long furnitureId)
    {
        var models = GameSingleton.Existing<GameCore.HotUpdate.Battle.Show.BattleShowWorld>()?._AgentModelManager;
        var model = models?.GetAgentModelByLogicInstanceId(furnitureId)?.Obj;

        return model != null && model.transform.Find(PastimeRows.SeatPoint) != null;
    }
}
