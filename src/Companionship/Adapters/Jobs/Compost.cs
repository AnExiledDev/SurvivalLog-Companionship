using System;
using System.Collections.Generic;
using System.Linq;
using Companionship.Core;
using ExiledToolkit;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;

namespace Companionship.Adapters.Jobs;

/// <summary>
/// Compost, button 1704 on a compost bin (furniture 66000, 66202 and 66203, CompostConfig.IsCompostBin). The button
/// only opens the bin's bag for the player. The bin turns what rots in it into fertilizer on its own, so her job is to
/// fill it from tagged storage and take the fertilizer out to tagged storage. She walks to the bin and runs her copy
/// of the button with the game's do-nothing action 2, and the mod moves the items when she gets there.
/// </summary>
internal sealed class Compost : IChoreJob
{
    private const int Button = 1704;
    private const int BinRow = 7761003;
    private const int DoNothing = 2;
    private const string BinWord = "bin";

    private readonly TaggedStorage _storage;

    public Compost(TaggedStorage storage) => _storage = storage;

    public int ActionId => Button;

    public IReadOnlyList<JobCheck> Check(ISettings settings)
    {
        var checks = new List<JobCheck>();

        if (GameFarm.Scene() is not { } scene) return checks;

        var bins = Bins(scene);

        if (bins.Count == 0) return checks;

        var what = GameFarm.ButtonName(scene.Config, Button);
        var food = ForTheBin(scene, settings, bins);
        var why = food.Any(stack => stack.IsSpoiled) ? FarmTexts.SpoiledToCompost : FarmTexts.FoodToCompost;

        foreach (var (bin, button) in bins)
        {
            var fertilizer = Fertilizer(scene, bin);
            var hasFertilizer = fertilizer.Count > 0;

            if (!hasFertilizer && food.Count == 0) continue;

            var stuckId = StuckFertilizer(scene, bin, fertilizer, food.Count > 0, settings);

            if (stuckId > 0 && !button.IsLocked)
            {
                var where = GameFarm.FurnitureName(scene.Config, bin.AgentConfigId);

                checks.Add(new JobCheck(Button, GameFarm.Key(Button, BinWord, bin.InstanceId), JobState.Waiting, what, where, FarmTexts.NoRoomFor.Say(scene.IsChinese, GameFarm.ItemName(stuckId))) { NeedsYou = true });
                continue;
            }

            checks.Add(CheckBin(scene, bin, button, what, hasFertilizer ? FarmTexts.FertilizerToTakeOut : why));
        }

        return checks;
    }

    public JobPlan? Plan(JobCheck check, ISettings settings)
    {
        if (!GameFarm.TryId(check.Key, Button, BinWord, out var binId)) return null;

        if (GameFarm.Scene() is not { } scene || FindBin(scene, binId) == null) return null;

        if (!GameFarm.EnsureRow(scene.Config, BinRow, Button, DoNothing)) return null;

        return new JobPlan(binId, BinRow) { OnArrive = () => GameFarm.Scene() is { } now && FindBin(now, binId) != null };
    }

    /// <summary>Takes the fertilizer out first, so the room it frees is there for the food.</summary>
    public JobOutcome Finish(JobCheck check, bool ranToEnd, ISettings settings)
    {
        var isChinese = GameLanguage.IsChinese();

        if (!ranToEnd || !GameFarm.TryId(check.Key, Button, BinWord, out var binId)) return new JobOutcome(false, Array.Empty<WentEntry>(), "");

        if (GameFarm.Scene() is not { } scene || FindBin(scene, binId) is not { } bin) return new JobOutcome(false, Array.Empty<WentEntry>(), "");

        var went = new List<WentEntry>();
        var leftId = 0;

        foreach (var stack in Fertilizer(scene, bin))
        {
            var (stored, left) = GameFarm.Store(_storage, stack.InstanceId, stack.ItemConfigId, binId, settings);

            went.AddRange(stored);

            if (left > 0) leftId = stack.ItemConfigId;
        }

        var food = ForTheBin(scene, settings, Bins(scene));
        var filled = Fill(scene, bin, food);

        went.AddRange(filled);

        if (went.Count > 0) return new JobOutcome(true, went, "");

        var why = leftId > 0 ? FarmTexts.NoRoomFor.Say(isChinese, GameFarm.ItemName(leftId)) : food.Count > 0 ? FarmTexts.BinFull.Pick(isChinese) : "";

        return new JobOutcome(false, went, why);
    }

    /// <summary>The fertilizer that keeps her from doing anything at this bin, 0 when there is something she can do.</summary>
    private int StuckFertilizer(FarmScene scene, Furniture bin, List<ItemData> fertilizer, bool hasFood, ISettings settings)
    {
        if (fertilizer.Count == 0) return 0;

        var waits = StockWent.NoRoom(settings.Choice(Settings.StorageNoRoom)) == TaggedPut.NoRoom.WaitForRoom;
        var size = scene.Items.GetOwnerBagSize(bin.InstanceId);
        var used = GameFarm.AllStacks(scene.Items, bin.InstanceId).Sum(stack => stack.ItemSize.x * stack.ItemSize.y);
        var hasRoom = fertilizer.Any(stack => GameFarm.HasRoom(_storage, scene, stack.ItemConfigId));

        return FarmPicks.IsBinStuck(waits, hasRoom, hasFood, used < size.x * size.y) ? fertilizer[0].ItemConfigId : 0;
    }

    /// <summary>A stack in tagged storage that goes in the bin, where it is, and whether it is the spoiled kind.</summary>
    private sealed record FoodStack(long StackId, int ItemId, long OwnerId, bool IsSpoiled);

    private static JobCheck CheckBin(FarmScene scene, Furniture bin, ButtonState button, string what, Phrase why)
    {
        var key = GameFarm.Key(Button, BinWord, bin.InstanceId);
        var where = GameFarm.FurnitureName(scene.Config, bin.AgentConfigId);

        if (!button.IsLocked) return new JobCheck(Button, key, JobState.Due, what, where, why.Pick(scene.IsChinese));

        var lockWhy = string.IsNullOrWhiteSpace(button.LockText) ? FarmTexts.Locked.Pick(scene.IsChinese) : button.LockText;

        return new JobCheck(Button, key, JobState.Waiting, what, where, lockWhy);
    }

    /// <summary>Every compost bin at home whose button shows now.</summary>
    private static List<(Furniture Bin, ButtonState Button)> Bins(FarmScene scene)
    {
        var bins = new List<(Furniture, ButtonState)>();

        foreach (var furniture in GameFarm.HomeWith(scene, Button))
        {
            if (!CompostConfig.IsCompostBin(furniture.AgentConfigId)) continue;

            if (GameFarm.Button(scene, furniture, Button) is { } button) bins.Add((furniture, button));
        }

        return bins;
    }

    private static Furniture? FindBin(FarmScene scene, long binId) =>
        Bins(scene).Select(entry => entry.Bin).FirstOrDefault(bin => bin.InstanceId == binId);

    /// <summary>The fertilizer the bin has made (Category 11).</summary>
    private static List<ItemData> Fertilizer(FarmScene scene, Furniture bin) =>
        GameFarm.AllStacks(scene.Items, bin.InstanceId)
            .Where(stack => GameFarm.ItemRow(scene.Config, stack.ItemConfigId)?.Category == FarmPicks.FertilizerCategory)
            .ToList();

    /// <summary>
    /// The stacks in tagged storage that go in a bin, as the Use spoiled and Use fresh settings say. Spoiled is what
    /// the game lets only a compost bin take (FoodPreservationRules.IsCompostOnlyRotItem).
    /// </summary>
    private List<FoodStack> ForTheBin(FarmScene scene, ISettings settings, List<(Furniture Bin, ButtonState Button)> bins)
    {
        var food = new List<FoodStack>();
        var binIds = new HashSet<long>(bins.Select(entry => entry.Bin.InstanceId));
        var useSpoiled = settings.IsOn(Settings.CompostUseSpoiled);
        var useFresh = settings.IsOn(Settings.CompostUseFresh);
        var crops = useFresh ? GameFarm.Crops(scene.Config) : new HashSet<int>();

        foreach (var place in _storage.Storages())
        {
            if (place.Tags.Count == 0 || binIds.Contains(place.OwnerId) || GameKitchen.IsStoveOrBarrel(scene.Agents, place.OwnerId)) continue;

            foreach (var stack in GameFarm.AllStacks(scene.Items, place.OwnerId))
            {
                if (GameFarm.ItemRow(scene.Config, stack.ItemConfigId) is not { } row) continue;

                var isSpoiled = FoodPreservationRules.IsCompostOnlyRotItem(row);
                var isFreshCrop = crops.Contains(row.ID) && FarmPicks.CanSpoil(row.Category, row.Life, row.It_Rot_Product_Id is { Count: > 0 });

                if (FarmPicks.IsForCompost(isSpoiled, isFreshCrop, useSpoiled, useFresh)) food.Add(new FoodStack(stack.InstanceId, row.ID, place.OwnerId, isSpoiled));
            }
        }

        return food;
    }

    /// <summary>
    /// Moves the food into the bin with the game's quick move, which takes what fits. The bin takes any item
    /// (GetBagRejectReason only blocks other furniture), so what moved is read back from the stack.
    /// </summary>
    private static List<WentEntry> Fill(FarmScene scene, Furniture bin, List<FoodStack> food)
    {
        var went = new List<WentEntry>();
        var binName = GameFarm.FurnitureName(scene.Config, bin.AgentConfigId);

        foreach (var stack in food)
        {
            var before = GameFarm.CountAt(scene.Items, stack.StackId, stack.OwnerId);

            if (before == 0) continue;

            scene.Items.TryQuickMoveItem(stack.StackId, stack.OwnerId, bin.InstanceId, true, true);

            var moved = before - GameFarm.CountAt(scene.Items, stack.StackId, stack.OwnerId);

            if (moved <= 0) continue;

            var look = GameLooks.Item(stack.ItemId);

            went.Add(new WentEntry(0, "", 0, stack.ItemId, moved, look?.Name ?? "", look?.Icon ?? "", binName, ""));
        }

        return went;
    }
}
