using System;
using System.Collections.Generic;
using Companionship.Core;
using ExiledToolkit;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using GameCore.HotUpdate.ReduxUI;
using Il2CppCounts = Il2CppSystem.Collections.Generic.Dictionary<int, int>;

namespace Companionship.Adapters;

/// <summary>
/// The game's planter effects take stamina and items from the player, and hand a harvest to the player, whoever does
/// the work (AE_CurePlantAnomaly, AE_HarvestPlant, AE_ConfirmPlantSeed, AE_AddFertilizer and AE_TillSoil all read
/// GetLeadingRole). While one of them runs for her, FarmStaminaMark is on, and these hooks turn the player's share into
/// hers: the stamina loss goes on her, items come out of tagged storage, and the harvest goes into tagged storage.
/// Her crafts use the same mark, and the craft's result window and pause are skipped for her benches. Every target
/// passes the Dobby rule.
/// </summary>
internal static class FarmHooks
{
    private static readonly Type[] LongCost =
    {
        typeof(AttrName), typeof(float), typeof(long), typeof(EffectArgsType), typeof(bool), typeof(bool), typeof(VitalityChangeSourceType), typeof(int),
    };

    private static readonly Dictionary<PlantAnomaly, (int ItemId, int Base)> _cureCost = new();
    private static readonly Dictionary<long, int> _cureShort = new();
    private static readonly List<WentEntry> _harvested = new();
    private static readonly HerBenches _herBenches = new();

    private static PatchKit? _hooks;
    private static TaggedStorage? _storage;
    private static bool _wasPaused;

    public static FarmStaminaMark Mark { get; } = new();

    /// <summary>The session's one tagged storage. Until it is set, the hooks leave the game alone.</summary>
    public static void Use(TaggedStorage storage) => _storage = storage;

    public static void Apply(PatchKit hooks, ModLog log)
    {
        _hooks = hooks;

        hooks.Patch(typeof(FarmHooks), typeof(AE_CurePlantAnomaly), nameof(AE_CurePlantAnomaly.Run), prefix: nameof(EnterCure), finalizer: nameof(Leave), consequence: "her water, weed and pest jobs charge you");
        hooks.Patch(typeof(FarmHooks), typeof(AE_HarvestPlant), nameof(AE_HarvestPlant.Run), prefix: nameof(Enter), finalizer: nameof(Leave), consequence: "her harvest goes to you");
        hooks.Patch(typeof(FarmHooks), typeof(AE_ConfirmPlantSeed), nameof(AE_ConfirmPlantSeed.Run), prefix: nameof(Enter), finalizer: nameof(Leave), consequence: "her planting uses your seeds");
        hooks.Patch(typeof(FarmHooks), typeof(AE_AddFertilizer), nameof(AE_AddFertilizer.Run), prefix: nameof(Enter), finalizer: nameof(Leave), consequence: "her fertilizing uses your fertilizer");
        hooks.Patch(typeof(FarmHooks), typeof(AE_TillSoil), nameof(AE_TillSoil.Run), prefix: nameof(Enter), finalizer: nameof(Leave), consequence: "her tilling charges you");
        hooks.Patch(typeof(FarmHooks), typeof(ItemManager), nameof(ItemManager.GetCostableItemCount), prefix: nameof(Costable), consequence: "she can't use tagged storage on the farm");
        hooks.Patch(typeof(FarmHooks), typeof(ItemManager), nameof(ItemManager.BatchCostItems), prefix: nameof(CostFromStorage), consequence: "her farm and craft jobs use your items");
        hooks.Patch(typeof(FarmHooks), typeof(AttributeComponent), nameof(AttributeComponent.CostAttrValue), LongCost, prefix: nameof(MoveStamina), consequence: "her farm and craft jobs use your stamina");
        hooks.Patch(typeof(FarmHooks), typeof(AE_HarvestPlant), nameof(AE_HarvestPlant.DeliverAll), prefix: nameof(StoreHarvest), consequence: "her harvest goes to you");
        hooks.Patch(typeof(FarmHooks), typeof(AE_CurePlantAnomaly), nameof(AE_CurePlantAnomaly.TryDropBugForLeadingRole), prefix: nameof(StoreBugs), consequence: "the bugs she takes off a plant go to you");
        hooks.Patch(typeof(FarmHooks), typeof(ToolTableManager), "TryCreateItem", prefix: nameof(BeforeCraftEnds), postfix: nameof(AfterCraftEnds), consequence: "her crafts pause the game");
        hooks.Patch(typeof(FarmHooks), typeof(LogicAdapter), "OnHandMadeResult", prefix: nameof(SkipHerResult), consequence: "her crafts open the craft result window");
        hooks.Patch(typeof(FarmHooks), typeof(LogicAdapter), "OnHandMadeCheckResult", prefix: nameof(SkipHerStart), consequence: "her crafts stop your workbench from laying out recipes");
    }

    /// <summary>The cost the game's cure effect showed last for an anomaly: item and count per unit of planter room. Null until one ran.</summary>
    public static (int ItemId, int Base)? CureCost(PlantAnomaly anomaly) => _cureCost.TryGetValue(anomaly, out var cost) ? cost : null;

    /// <summary>The item a cure on this planter was short of the last time she tried, 0 when it wasn't. Reading it clears it.</summary>
    public static int TakeCureShort(long potId) => _cureShort.Remove(potId, out var itemId) ? itemId : 0;

    /// <summary>Where her last harvest, or the bugs from her last pest job, went. Reading it clears it.</summary>
    public static IReadOnlyList<WentEntry> TakeHarvested()
    {
        var went = _harvested.ToArray();

        _harvested.Clear();

        return went;
    }

    /// <summary>
    /// Starts a bench as hers. Its start message, result window and pause are skipped until she takes the products off
    /// it. True when the bench started.
    /// </summary>
    public static bool StartHerBench(long benchId, Func<bool> start) => _herBenches.Start(benchId, start);

    public static void UnmarkBench(long benchId) => _herBenches.Forget(benchId);

    public static bool IsHerBench(long benchId) => _herBenches.IsHers(benchId);

    private static void Enter(EffectBtArgs __0, out bool __state)
    {
        __state = false;

        try
        {
            if (__0 == null || _storage == null || !FarmStaminaMark.IsHers(__0.OwnerId, GameCompanion.HerId)) return;

            Mark.Enter();
            __state = true;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("marking her farm job", ex);
        }
    }

    /// <summary>
    /// Marks her cure the same way, and remembers what the cure costs. The game takes the cost without checking that
    /// it is there, so when tagged storage is short the cure is skipped and the planter stays as it was.
    /// </summary>
    private static bool EnterCure(AE_CurePlantAnomaly __instance, EffectBtArgs __0, ref bool __result, out bool __state)
    {
        __state = false;

        try
        {
            var itemId = __instance.CostItemConfigId;
            var baseCount = __instance.CostBaseCount;

            if (itemId > 0 && baseCount > 0) _cureCost[__instance.AnomalyType] = (itemId, baseCount);

            if (__0 == null || _storage == null || !FarmStaminaMark.IsHers(__0.OwnerId, GameCompanion.HerId)) return true;

            if (itemId > 0 && baseCount > 0 && GameFarm.Scene() is { } scene)
            {
                var need = baseCount * Math.Max(1, CapacityOf(scene, __0.TargetId));

                if (GameFarm.Tagged(_storage, scene.Items, itemId) < need)
                {
                    _cureShort[__0.TargetId] = itemId;
                    __result = true;

                    return false;
                }
            }

            Mark.Enter();
            __state = true;

            return true;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("marking her cure", ex);

            return true;
        }
    }

    private static void Leave(bool __state)
    {
        if (__state) Mark.Leave();
    }

    /// <summary>While she works, the count the game checks for the player is what tagged storage holds.</summary>
    private static bool Costable(long __0, int __1, ref int __result)
    {
        try
        {
            if (!Mark.IsMarked || _storage == null || GameFarm.Scene() is not { } scene || !Mark.IsPlayersShare(__0, GameFarm.LeaderId(scene.Agents))) return true;

            __result = GameFarm.Tagged(_storage, scene.Items, __1);

            return false;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("counting tagged storage for her", ex);

            return true;
        }
    }

    /// <summary>While she works, what the game takes from the player comes out of tagged storage.</summary>
    private static bool CostFromStorage(long __0, Il2CppCounts __1)
    {
        // Once taking has started, the game must not charge the same items to the player too.
        var hasStarted = false;

        try
        {
            if (!Mark.IsMarked || _storage == null || __1 == null || GameFarm.Scene() is not { } scene || !Mark.IsPlayersShare(__0, GameFarm.LeaderId(scene.Agents))) return true;

            var costs = new List<(int ItemId, int Count)>();

            foreach (var pair in __1) costs.Add((pair.Key, pair.Value));

            foreach (var (itemId, count) in costs)
            {
                if (count <= 0) continue;

                hasStarted = true;

                var taken = GameFarm.Take(_storage, scene.Items, itemId, count);

                if (taken < count) _hooks?.Fail("taking from tagged storage for her", new InvalidOperationException($"took {taken} of {count} of item {itemId}"));
            }

            return false;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("taking from tagged storage for her", ex);

            return !hasStarted;
        }
    }

    /// <summary>While she works, a stamina loss the game puts on the player goes on her. Other needs stay where they are.</summary>
    private static bool MoveStamina(AttributeComponent __instance, AttrName __0, float __1, long __2, EffectArgsType __3, bool __4, bool __5, VitalityChangeSourceType __6, int __7)
    {
        try
        {
            if (!Mark.IsMarked || GameFarm.Scene() is not { } scene) return true;

            if (!Mark.ShouldMoveStamina(__0 == AttrName.Stamina, __instance.ownerInstanceId, GameFarm.LeaderId(scene.Agents))) return true;

            if (scene.Agents.GetAgent(GameCompanion.HerId) is not { } her || AgentTools.GetAgentComponent<AttributeComponent>(her) is not { } hers) return true;

            hers.CostAttrValue(__0, __1, __2, __3, __4, __5, __6, __7);

            return false;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("moving stamina to her", ex);

            return true;
        }
    }

    /// <summary>
    /// Her harvest goes into tagged storage, then a shopping bag. The game would put it in the player's bag. Only what
    /// no storage or shopping bag takes goes where the game sends it, so nothing she picks is lost. The game shows and
    /// counts the harvest from its own list, so what's left goes in a new one.
    /// </summary>
    private static void StoreHarvest(ref Il2CppCounts __0, PlantHarvestDeliver __1)
    {
        try
        {
            // Without a deliver call the game hands nothing out here. It drops the harvest somewhere else.
            if (!Mark.IsMarked || _storage is not { } storage || __0 == null || __1 == null) return;

            var picked = new List<(int ItemId, int Count)>();

            foreach (var pair in __0) picked.Add((pair.Key, pair.Value));

            var left = new Il2CppCounts();

            foreach (var (itemId, count) in picked)
            {
                var noRoom = StoreOne(storage, itemId, count);

                if (noRoom > 0) left[itemId] = noRoom;
            }

            __0 = left;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("storing her harvest", ex);
        }
    }

    /// <summary>How many of the item had no room. All of them when storing it fails, so the game delivers them.</summary>
    private static int StoreOne(TaggedStorage storage, int itemId, int count)
    {
        if (count <= 0) return 0;

        try
        {
            return PutAway(storage, itemId, count);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("storing her harvest", ex);

            return count;
        }
    }

    /// <summary>
    /// Clearing pests sometimes drops a bug, and the game puts it in the player's bag. Hers goes the way of a harvest.
    /// The roll is the game's RollBugDrop, the one its robots use, with the same odds.
    /// </summary>
    private static bool StoreBugs(AE_CurePlantAnomaly __instance)
    {
        // Once the roll is made, the game must not roll again for the player.
        var hasRolled = false;

        try
        {
            if (!Mark.IsMarked || _storage == null) return true;

            hasRolled = true;

            if (__instance.RollBugDrop(out var itemId, out var count) && itemId > 0 && count > 0) PutAway(_storage, itemId, count);

            return false;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("storing the bugs she found", ex);

            return !hasRolled;
        }
    }

    /// <summary>Puts something she picked into tagged storage, then a shopping bag, and notes where it went. Returns how many had no room in either.</summary>
    private static int PutAway(TaggedStorage storage, int itemId, int count)
    {
        var result = storage.Add(itemId, count, TaggedPut.NoRoom.ShoppingBag);

        // It's in storage by now. If the note fails, the count still has to be right, or the game hands it out again.
        try
        {
            var look = GameLooks.Item(itemId);
            var tags = storage.TagsOf(itemId);
            var tag = tags.Count > 0 ? storage.TagName(tags[0]) : "";
            var bagWhy = StockWent.BagWhy(result.Reason, tag, GameLanguage.IsChinese());

            _harvested.AddRange(StockWent.From(result, itemId, look?.Name ?? "", look?.Icon ?? "", bagWhy));
        }
        catch (Exception ex)
        {
            _hooks?.Fail("noting where her harvest went", ex);
        }

        return result.Count(TaggedPut.Where.Waiting);
    }

    private static void BeforeCraftEnds(long __0)
    {
        try
        {
            _wasPaused = GameSingleton.Existing<BattleLogicWorld>()?.IsPause ?? false;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("reading the pause before her craft ends", ex);
        }
    }

    /// <summary>The game pauses when a craft ends, for the result window. Hers shows no window, so the game goes on.</summary>
    private static void AfterCraftEnds(long __0)
    {
        try
        {
            if (!_herBenches.IsHers(__0) || _wasPaused) return;

            if (GameSingleton.Existing<BattleLogicWorld>() is { IsPause: true } world) world.OnResume();
        }
        catch (Exception ex)
        {
            _hooks?.Fail("going on after her craft", ex);
        }
    }

    private static bool SkipHerResult(long __0)
    {
        try
        {
            return !_herBenches.IsHers(__0);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("skipping her craft result window", ex);

            return true;
        }
    }

    /// <summary>
    /// The game sends a craft start to your open workbench screen whatever bench it was on. Hers would set your screen
    /// to crafting, and then the game ignores your recipe clicks until you close it. Her starts run under the mark, so
    /// one without it is yours.
    /// </summary>
    private static bool SkipHerStart(long __0)
    {
        try
        {
            return !_herBenches.Hides(__0, Mark.IsMarked);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("skipping her craft start on your workbench screen", ex);

            return true;
        }
    }

    /// <summary>How much the planter holds, read from its Config_FurniturePlant row the way the cure does.</summary>
    private static int CapacityOf(FarmScene scene, long potId)
    {
        if (scene.Agents.GetAgent(potId)?.TryCast<Furniture>() is not { } pot) return 1;

        var row = scene.Config.Get_Config_Furniture(pot.AgentConfigId);
        var potRows = scene.Config._Config_FurniturePlant_Dict;

        return row != null && potRows != null && potRows.TryGetValue(row.PlantFurnitureID, out var potRow) && potRow != null ? potRow.Capacity : 1;
    }
}
