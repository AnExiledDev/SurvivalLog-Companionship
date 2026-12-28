using ExiledToolkit.Kit;

namespace Companionship.Core;

/// <summary>The words for the Farm jobs in Up next and Where things went, in English and Simplified Chinese.</summary>
public static class FarmTexts
{
    // Why a planter needs her
    public static readonly Phrase Dry = new("The soil is dry.", "土壤缺水了。");
    public static readonly Phrase Weeds = new("Weeds are growing.", "长杂草了。");
    public static readonly Phrase Pests = new("There are pests.", "有虫害。");
    public static readonly Phrase Ripe = new("It's ripe.", "成熟了。");
    public static readonly Phrase Empty = new("The planter is empty.", "种植盆空着。");
    public static readonly Phrase NoFertilizerYet = new("It has no fertilizer yet.", "还没有施肥。");
    public static readonly Phrase WornOut = new("The soil is worn out.", "土壤贫瘠了。");

    // Compost
    public static readonly Phrase SpoiledToCompost = new("There's spoiled food to compost.", "有变质的食物可以堆肥。");
    public static readonly Phrase FoodToCompost = new("There's food to compost.", "有食物可以堆肥。");
    public static readonly Phrase FertilizerToTakeOut = new("There's fertilizer to take out.", "堆肥箱里有肥料可以取出。");

    // Waiting on you
    public static readonly Phrase NoSeeds = new(
        "No seeds to plant. Put seeds in a storage tagged for them.",
        "没有可种的种子。把种子放进贴了对应标签的储物家具。");
    public static readonly Phrase NoFertilizer = new(
        "Not enough fertilizer. Put some in a storage tagged for it.",
        "肥料不够。把肥料放进贴了对应标签的储物家具。");
    public static readonly Phrase FertilizerShort = new(
        "Not enough fertilizer. This planter takes {0} of one kind, and tagged storage has only {1} of any one kind.",
        "肥料不够。这个种植盆要用 {0} 份同一种肥料，贴了标签的储物家具里每种最多只有 {1} 份。");
    public static readonly Phrase FertilizerShortKeep = new(
        "Not enough fertilizer. This planter takes {0} of one kind, plus the {1} you set her to keep. Tagged storage has only {2} of any one kind.",
        "肥料不够。这个种植盆要用 {0} 份同一种肥料，另外还要留下你设的 {1} 份。贴了标签的储物家具里每种最多只有 {2} 份。");
    public static readonly Phrase ShortOf = new(
        "Not enough {0} in tagged storage.",
        "贴了标签的储物家具里「{0}」不够。");
    public static readonly Phrase NoRoomFor = new(
        "No tagged storage has room for {0}.",
        "贴了标签的储物家具都放不下「{0}」了。");

    // Why it went into a shopping bag
    public static readonly Phrase NoStorageTagged = new("no storage is tagged {0}", "没有储物家具贴着「{0}」标签");
    public static readonly Phrase StorageFull = new("the {0} storage is full", "「{0}」储物家具满了");

    // Why she can't
    public static readonly Phrase Locked = new("The game doesn't let her do this yet.", "游戏现在还不让她做这个。");
    public static readonly Phrase BinFull = new("The compost bin is full.", "堆肥箱满了。");

    // How it ended
    public static readonly Phrase DidNotTake = new("It didn't work. The planter is the same as before.", "没有成功，种植盆和之前一样。");
    public static readonly Counted Planters = new(new("{0} planter", "{0} 个种植盆"), new("{0} planters", "{0} 个种植盆"));
}
