using ExiledToolkit.Kit;

namespace Companionship.Core;

/// <summary>The words for the Craft job in Up next and Where things went, in English and Simplified Chinese.</summary>
public static class CraftTexts
{
    public static readonly Phrase Low = new("Storage and the shopping bags have {0}. You want {1}.", "储物家具和购物袋里共有 {0} 个，你想要 {1} 个。");
    public static readonly Phrase NotLearned = new("You haven't learned the recipe yet.", "你还没学会这个配方。");
    public static readonly Phrase NoMaterials = new(
        "Tagged storage doesn't have the materials.",
        "贴了标签的储物家具里材料不够。");
    public static readonly Phrase NoBench = new("No workbench is free.", "没有空闲的工作台。");
    public static readonly Phrase Failed = new("The craft failed.", "制作失败了。");
    public static readonly Phrase Made = new("Made {0}", "做了{0}");
    public static readonly Phrase Started = new("Started {0}", "开始做{0}");
    public static readonly Phrase Ready = new("It's done. She takes it off the bench.", "做好了，她去工作台取出来。");
    public static readonly Phrase LevelTooLow = new("Your crafting level is too low for this recipe.", "你的制作等级不够做这个。");
    public static readonly Phrase TooTired = new("She's too tired to craft.", "她太累了，做不了。");
    public static readonly Phrase YouAreTired = new(
        "You're too tired. The game checks your stamina before a craft starts.",
        "你太累了。开始制作前，游戏会看你的精力。");
    public static readonly Phrase What = new("Craft: {0} x{1}", "制作：{0} x{1}");
    public static readonly Phrase TakeOff = new("Take off the bench: {0}", "从工作台取出：{0}");
    public static readonly Phrase ClearBench = new("Clear the workbench", "清空工作台");
    public static readonly Phrase Stopped = new(
        "Loading a save or taking a trip stops her craft. She puts her things on the bench back in storage.",
        "读取存档或外出会中断她的制作。她会把工作台上属于她的东西放回储物柜。");
    public static readonly Phrase Then = new("{0}, then {1}", "{0}，然后{1}");
    public static readonly Phrase BenchFull = new("The workbench has no room for the materials.", "工作台放不下这些材料。");

    /// <summary>
    /// Why a recipe that storage has the materials for can't be made, by the game's ProductionCraftLockReason: 1 is
    /// your crafting level, 2 is a recipe you haven't learned, and anything else is a rule of the run.
    /// </summary>
    public static Phrase ForLock(int reason) => reason switch
    {
        1 => LevelTooLow,
        2 => NotLearned,
        _ => FarmTexts.Locked,
    };
}
