using System;
using System.Collections.Generic;
using System.Linq;
using Companionship.Core;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using Vector2Int = UnityEngine.Vector2Int;
using PollutedCells = Il2CppSystem.Collections.Generic.HashSet<UnityEngine.Vector2Int>;

namespace Companionship.Adapters.Jobs;

/// <summary>
/// Disinfect, button 2006 on a storage during the food mold crisis. The game sprays one cell at a time
/// (FoodPollutionManager.OnSprayRequest): a moldy item gets cleaned, an empty moldy cell gets sprayed with the cells
/// around it, and a moldy cell with clean food on it is refused. So she cleans the moldy food when CleanFood is on,
/// moves what is on a moldy cell to tagged storage, then sprays the empty moldy cells. SprayPlan keeps her from
/// moving food when there is no spray left for the cells under it. The button opens the storage, so the work happens when she gets there.
/// </summary>
internal sealed class Disinfect : IChoreJob
{
    private const int Button = 2006;
    private const int SprayItem = 2164;
    private const string StorageStart = "2006:mold:";

    private readonly TaggedStorage _tagged;
    private readonly GameKitchen _kitchen;
    private readonly Action<string> _log;
    private readonly Dictionary<string, Result> _results = new();
    private readonly HashSet<string> _reported = new();

    public Disinfect(TaggedStorage tagged, GameKitchen kitchen, Action<string> log)
    {
        _tagged = tagged;
        _kitchen = kitchen;
        _log = log;
    }

    /// <summary>Where the food she moved went, or why she couldn't spray.</summary>
    private sealed record Result(IReadOnlyList<WentEntry> Went, Phrase? Failed);

    /// <summary>A storage with mold. HasWork is false when all of it is under moldy food she leaves alone, HasSpray when there is too little spray to do any of it.</summary>
    private sealed record MoldyStorage(long Id, string Name, bool HasWork, bool HasSpray);

    private sealed record Scene(BattleLogicWorld World, ConfigManager Config, AgentManager Agents, ItemManager Items, FoodPollutionManager Mold);

    public int ActionId => Button;

    public IReadOnlyList<JobCheck> Check(ISettings settings)
    {
        var checks = new List<JobCheck>();

        if (!_kitchen.IsAtHome() || Read() is not { } game) return checks;

        var isChinese = GameLanguage.IsChinese();
        var what = GameLooks.JobName(Button);
        var isCleaning = settings.IsOn(Settings.DisinfectCleanFood);

        foreach (var storage in Safe("mold read", () => Storages(game, isCleaning), new List<MoldyStorage>()))
        {
            checks.Add(CheckStorage(storage, what, isChinese));
        }

        return checks;
    }

    public JobPlan? Plan(JobCheck check, ISettings settings)
    {
        _results.Remove(check.Key);

        if (check.State != JobState.Due || !TryStorage(check.Key, out var storageId)) return null;

        return new JobPlan(storageId, Button) { OnArrive = () => Clean(check.Key, storageId, settings) };
    }

    public JobOutcome Finish(JobCheck check, bool ranToEnd, ISettings settings)
    {
        var isChinese = GameLanguage.IsChinese();
        var result = _results.TryGetValue(check.Key, out var found) ? found : null;

        _results.Remove(check.Key);

        if (ranToEnd && result is { Failed: null }) return new JobOutcome(true, result.Went, "") { Detail = KitchenTexts.Sprays.Say(isChinese, check.Where) };

        var why = result?.Failed ?? HerTexts.Interrupted;

        return new JobOutcome(false, result?.Went ?? Array.Empty<WentEntry>(), why.Pick(isChinese));
    }

    /// <summary>Waits when the only mold left is under moldy food she leaves alone, or for you when the spray runs out.</summary>
    private JobCheck CheckStorage(MoldyStorage storage, string what, bool isChinese)
    {
        var key = StorageStart + storage.Id;

        if (!storage.HasWork) return new JobCheck(Button, key, JobState.Waiting, what, storage.Name, KitchenTexts.MoldyFoodOnly.Say(isChinese, storage.Name));

        if (!storage.HasSpray) return new JobCheck(Button, key, JobState.Waiting, what, storage.Name, KitchenTexts.NoSpray.Say(isChinese, GameKitchen.Look(SprayItem).Name)) { NeedsYou = true };

        return new JobCheck(Button, key, JobState.Due, what, storage.Name, KitchenTexts.Moldy.Say(isChinese, storage.Name));
    }

    /// <summary>The three steps at the storage she walked to. True when the storage has no mold left she could reach.</summary>
    private bool Clean(string key, long storageId, ISettings settings) => Safe("disinfect", () =>
    {
        if (Read() is not { } game || FoodPollutionManager.IsSprayOwnerLocked(storageId))
        {
            _results[key] = new Result(Array.Empty<WentEntry>(), KitchenTexts.NotSprayed);

            return false;
        }

        var plan = PlanFor(game, storageId, settings.IsOn(Settings.DisinfectCleanFood));

        CleanMoldyFood(game, storageId, plan.Clean);

        var went = MoveOffMold(game, storageId, plan.Move, settings);
        var isSprayed = SprayEmptyCells(game, storageId);

        _results[key] = new Result(went, isSprayed ? null : KitchenTexts.NotSprayed);

        return isSprayed;
    }, false);

    /// <summary>One spray on each moldy item. The cells under it stay moldy until it is moved.</summary>
    private static void CleanMoldyFood(Scene game, long storageId, IReadOnlyList<long> ids)
    {
        foreach (var item in Held(game.Items, storageId).Where(item => item.Polluted && ids.Contains(item.InstanceId)))
        {
            var cell = item.BagPos;

            game.Mold.OnSprayRequest(storageId, cell.x, cell.y);
        }
    }

    /// <summary>The planned items go to tagged storage, so the moldy cells under them can be sprayed. One that is still moldy stays.</summary>
    private List<WentEntry> MoveOffMold(Scene game, long storageId, IReadOnlyList<long> ids, ISettings settings)
    {
        var went = new List<WentEntry>();
        var isChinese = GameLanguage.IsChinese();
        var onMold = Held(game.Items, storageId).Where(item => !item.Polluted && ids.Contains(item.InstanceId)).ToList();

        foreach (var item in onMold)
        {
            var itemId = item.ItemConfigId;
            var look = GameKitchen.Look(itemId);

            went.AddRange(CookWent.From(_tagged.Move(item.InstanceId, storageId, GameKitchen.NoRoom(settings)), itemId, look.Name, look.Icon, isChinese));
        }

        return went;
    }

    /// <summary>
    /// Sprays empty moldy cells, one at a time, until none are left. Each spray covers the cells around it too, so the
    /// cells are read again after each one. Stops when a spray changes nothing, which is how the game says the spray ran
    /// out. True when no empty moldy cell is left.
    /// </summary>
    private static bool SprayEmptyCells(Scene game, long storageId)
    {
        var size = game.Items.GetOwnerBagSize(storageId);
        var guard = Math.Max(1, size.x * size.y);

        for (var i = 0; i < guard; i++)
        {
            var empty = EmptyMoldyCells(game, storageId, size);

            if (empty.Count == 0) return true;

            var before = MoldCount(game, storageId, size);

            game.Mold.OnSprayRequest(storageId, empty[0].x, empty[0].y);

            if (MoldCount(game, storageId, size) >= before) return false;
        }

        return EmptyMoldyCells(game, storageId, size).Count == 0;
    }

    /// <summary>The storages at home with mold, minus the ones the game won't spray.</summary>
    private static List<MoldyStorage> Storages(Scene game, bool isCleaning)
    {
        var storages = new List<MoldyStorage>();
        var found = game.Agents.GetFurnituresWithBag(game.Agents.GetHomeMapId(), true, true);

        for (var i = 0; found != null && i < found.Count; i++)
        {
            if (found[i] is not { } furniture || FoodPollutionManager.IsSprayOwnerLocked(furniture.InstanceId)) continue;

            var id = furniture.InstanceId;
            var size = game.Items.GetOwnerBagSize(id);
            var held = Held(game.Items, id);
            var moldyFood = held.Count(item => item.Polluted);

            if (MoldCount(game, id, size) == 0 && moldyFood == 0) continue;

            var hasWork = (isCleaning && moldyFood > 0) || held.Any(item => !item.Polluted && game.Mold.IsItemOnPollutedCells(item)) || EmptyMoldyCells(game, id, size).Count > 0;

            storages.Add(new MoldyStorage(id, GameKitchen.FurnitureName(game.Config, furniture), hasWork, hasWork && PlanFor(game, id, isCleaning).HasWork));
        }

        return storages;
    }

    /// <summary>What the spray at home is enough for in this storage.</summary>
    private static SprayPlan PlanFor(Scene game, long ownerId, bool isCleaning)
    {
        var size = game.Items.GetOwnerBagSize(ownerId);
        var mold = new List<(int X, int Y)>();

        if (Cells(game, ownerId) is { } cells)
        {
            for (var y = 0; y < size.y; y++)
            {
                for (var x = 0; x < size.x; x++)
                {
                    if (cells.Contains(new Vector2Int(x, y))) mold.Add((x, y));
                }
            }
        }

        var items = Held(game.Items, ownerId).Select(item => new MoldItem(item.InstanceId, item.Polluted, Covered(new[] { item }).ToList())).ToList();

        return SprayPlan.Make(mold, items, game.Mold.CountSprayCharges(), FoodPollutionManager.GetSprayItemCost(), FoodPollutionManager.GetSprayRadius(), isCleaning);
    }

    /// <summary>The moldy cells no item covers, by the footprint FoodPollutionManager.BuildOccupancy gives each item.</summary>
    private static List<Vector2Int> EmptyMoldyCells(Scene game, long ownerId, Vector2Int size)
    {
        var empty = new List<Vector2Int>();

        if (Cells(game, ownerId) is not { } cells) return empty;

        var covered = Covered(Held(game.Items, ownerId));

        for (var y = 0; y < size.y; y++)
        {
            for (var x = 0; x < size.x; x++)
            {
                var cell = new Vector2Int(x, y);

                if (cells.Contains(cell) && !covered.Contains((x, y))) empty.Add(cell);
            }
        }

        return empty;
    }

    private static int MoldCount(Scene game, long ownerId, Vector2Int size)
    {
        if (Cells(game, ownerId) is not { } cells) return 0;

        var count = 0;

        for (var y = 0; y < size.y; y++)
        {
            for (var x = 0; x < size.x; x++)
            {
                if (cells.Contains(new Vector2Int(x, y))) count++;
            }
        }

        return count;
    }

    /// <summary>The moldy cells of a storage, null when it has none.</summary>
    private static PollutedCells? Cells(Scene game, long ownerId) => game.Mold.GetPollutedCells(ownerId)?.TryCast<PollutedCells>();

    private static HashSet<(int X, int Y)> Covered(IEnumerable<ItemData> items)
    {
        var covered = new HashSet<(int X, int Y)>();

        foreach (var item in items)
        {
            var at = item.BagPos;
            var size = item.ItemSize;

            if (at.x < 0 || at.y < 0) continue;

            for (var dx = 0; dx < size.x; dx++)
            {
                for (var dy = 0; dy < size.y; dy++) covered.Add((at.x + dx, at.y + dy));
            }
        }

        return covered;
    }

    private static List<ItemData> Held(ItemManager items, long ownerId)
    {
        var list = new List<ItemData>();
        var held = items.GetItemDataList(ownerId);

        for (var i = 0; held != null && i < held.Count; i++)
        {
            if (held[i] is { ItemCount: > 0 } item) list.Add(item);
        }

        return list;
    }

    /// <summary>The run while the game's mold manager is there and not locked.</summary>
    private static Scene? Read()
    {
        var world = GameSingleton.Existing<BattleLogicWorld>();
        var config = GameSingleton.Existing<ConfigManager>();
        var agents = world?._AgentManager;
        var items = world?._ItemManager;
        var mold = world?._FoodPollutionManager;

        if (world == null || config == null || agents == null || items == null || mold == null || mold.IsLocked) return null;

        return new Scene(world, config, agents, items, mold);
    }

    private static bool TryStorage(string key, out long storageId)
    {
        storageId = 0;

        return key.StartsWith(StorageStart, StringComparison.Ordinal) && long.TryParse(key.Substring(StorageStart.Length), out storageId);
    }

    private T Safe<T>(string doing, Func<T> read, T fallback)
    {
        try
        {
            return read();
        }
        catch (Exception ex)
        {
            if (_reported.Add(doing)) _log($"disinfect failed at {doing}: {ex}");

            return fallback;
        }
    }
}
