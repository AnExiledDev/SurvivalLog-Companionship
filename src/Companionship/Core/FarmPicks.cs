using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Kit;

namespace Companionship.Core;

/// <summary>A seed she could plant: the seed item, how much room its crop takes, and how many tagged storage holds.</summary>
public sealed record SeedOption(int SeedId, int Size, int Have);

/// <summary>The seed she plants and how many go in the planter.</summary>
public sealed record SeedPick(int SeedId, int Count);

/// <summary>A fertilizer she could use: the item, what it trades for, and how many tagged storage holds.</summary>
public sealed record FertilizerOption(int ItemId, int Value, int Have);

/// <summary>
/// Which seed and which fertilizer she uses, and what goes in the compost bin. She never uses the last few you told
/// her to keep, so a pick needs the planter's full amount on top of Keep at least.
/// </summary>
public static class FarmPicks
{
    public const string SameCropAgain = "SameCropAgain";
    public const string BestFirst = "BestFirst";
    public const int SeedCategory = 10;
    public const int FertilizerCategory = 11;
    public const int SpoiledCategory = 16;

    /// <summary>
    /// The seeds to try, in order. Same crop again tries the seed of the crop the planter had last; when the planter
    /// never had one, she goes by your list.
    /// </summary>
    public static IReadOnlyList<int> SeedOrder(string plantWhat, int lastSeedId, IReadOnlyList<int> list) =>
        plantWhat == SameCropAgain && lastSeedId > 0 ? new[] { lastSeedId } : list.Distinct().ToList();

    /// <summary>How many seeds a planter takes for a crop: its capacity over the crop's size. 0 when the crop doesn't fit.</summary>
    public static int SeedsFor(int capacity, int size) => size > 0 && size <= capacity ? capacity / size : 0;

    /// <summary>The first seed in order that fits the planter and that storage has enough of. Null when none does.</summary>
    public static SeedPick? Seed(IReadOnlyList<SeedOption> inOrder, int capacity, int keepAtLeast)
    {
        foreach (var option in inOrder)
        {
            var count = SeedsFor(capacity, option.Size);

            if (count > 0 && option.Have - keepAtLeast >= count) return new SeedPick(option.SeedId, count);
        }

        return null;
    }

    /// <summary>
    /// The fertilizer for a planter that takes needed of it: cheapest first or best first by trade value, the first
    /// one storage has enough of. 0 when none is.
    /// </summary>
    public static int Fertilizer(IReadOnlyList<FertilizerOption> options, string which, int needed, int keepAtLeast)
    {
        var inOrder = which == BestFirst
            ? options.OrderByDescending(option => option.Value).ThenBy(option => option.ItemId)
            : options.OrderBy(option => option.Value).ThenBy(option => option.ItemId);

        return inOrder.FirstOrDefault(option => needed > 0 && option.Have - keepAtLeast >= needed)?.ItemId ?? 0;
    }

    /// <summary>
    /// Why no fertilizer has enough: how many the planter takes of one kind, how many she keeps, and the most tagged
    /// storage has of any one kind. A planter can't mix kinds, so having more of two kinds together doesn't help.
    /// </summary>
    public static FilledPhrase WhyNoFertilizer(IReadOnlyList<FertilizerOption> options, int needed, int keepAtLeast)
    {
        var most = options.Count == 0 ? 0 : options.Max(option => option.Have);

        if (most <= 0) return FarmTexts.NoFertilizer.With();

        return keepAtLeast > 0 ? FarmTexts.FertilizerShortKeep.With(needed, keepAtLeast, most) : FarmTexts.FertilizerShort.With(needed, most);
    }

    /// <summary>
    /// A planter she fertilizes: a crop is growing and has no fertilizer yet. A planter that refuses fertilizer, or
    /// whose crop is fed each day through the daily fertilizer window, is left to you.
    /// </summary>
    public static bool WantsFertilizer(bool isGrowing, bool rejectsFertilizer, bool isFedDaily, int fertilizerId) =>
        isGrowing && !rejectsFertilizer && !isFedDaily && fertilizerId <= 0;

    /// <summary>
    /// Whether an item goes in the compost bin. Spoiled food goes when Use spoiled is on. A crop that can
    /// still spoil goes only when Use fresh is on. Other food, like dishes and cans, never goes in fresh.
    /// </summary>
    public static bool IsForCompost(bool isSpoiled, bool isFreshCrop, bool useSpoiled, bool useFresh) =>
        isSpoiled ? useSpoiled : isFreshCrop && useFresh;

    /// <summary>
    /// A bin with fertilizer in it that she can't do anything at: Wait for room is set, no storage has room for the
    /// fertilizer, and there is no food to add or the bin has no space for it.
    /// </summary>
    public static bool IsBinStuck(bool waitsForRoom, bool hasRoomForFertilizer, bool hasFood, bool binHasSpace) =>
        waitsForRoom && !hasRoomForFertilizer && !(hasFood && binHasSpace);

    /// <summary>
    /// Food a compost bin can turn into fertilizer: it has a shelf life and the game lists what it rots into. Seeds
    /// (Category 10) and fertilizer (11) are what the farm needs, so they never go in, and Category 16 is the spoiled
    /// kind, which IsForCompost counts on its own.
    /// </summary>
    public static bool CanSpoil(int category, int life, bool hasRotProduct) =>
        life > 0 && hasRotProduct && category is not (SeedCategory or FertilizerCategory or SpoiledCategory);
}
