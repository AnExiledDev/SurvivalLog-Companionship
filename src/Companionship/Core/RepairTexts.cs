using ExiledToolkit.Kit;

namespace Companionship.Core;

/// <summary>The words the Repairs jobs put on screen. Names of doors, windows, items and buttons come from the game's tables.</summary>
public static class RepairTexts
{
    /// <summary>A repair that is due. {0} is how whole it is now.</summary>
    public static readonly Phrase Worn = new("It's at {0}%.", "耐久剩 {0}%。");

    /// <summary>A repair above the line. {0} is how whole it is, {1} the line.</summary>
    public static readonly Phrase AboveLine = new("It's at {0}%. She fixes it below {1}%.", "耐久 {0}%，低于 {1}% 时她才修。");

    /// <summary>A fix that needs items nobody has. {0} is the item's name, {1} how many one fix uses.</summary>
    public static readonly Phrase Needs = new("Needs {0} x{1}.", "需要「{0}」x{1}。");

    /// <summary>A fix the game won't let her pay for and gives no reason.</summary>
    public static readonly Phrase NeedsMaterials = new("Not enough materials.", "材料不够。");

    /// <summary>Advanced Repair or a reinforce held back by the keep line. {0} is the item, {1} how many to keep.</summary>
    public static readonly Phrase KeepingSome = new("Keeping at least {1} {0}.", "至少留 {1} 个「{0}」。");

    /// <summary>A reinforce that can go now.</summary>
    public static readonly Phrase CanReinforce = new("It can be reinforced.", "可以加固。");

    /// <summary>A fix for the workbench, the stairs or the entrance that can go now.</summary>
    public static readonly Phrase Broken = new("It's broken.", "坏了。");

    /// <summary>A fix that the game says can't be done now and gives no reason.</summary>
    public static readonly Phrase NotNow = new("Not now.", "现在不行。");

    /// <summary>The Repairs tab line for a fix she finished. {0} is the game day.</summary>
    public static readonly Phrase DoneOnDay = new("Done Day {0}", "第 {0} 天修好");

    public static readonly Phrase Done = new("Done", "已修好");
    public static readonly Phrase NotFixedYet = new("Not fixed yet", "还没修");

    /// <summary>The Last line after a repair. {0} is the thing's name, {1} and {2} the percent before and after.</summary>
    public static readonly Phrase Fixed = new("{0} {1}% to {2}%", "{0} {1}% 到 {2}%");

    /// <summary>The Last line after a reinforce. {0} is the thing's name, {1} and {2} its max durability before and after.</summary>
    public static readonly Phrase Reinforced = new("{0} max {1} to {2}", "{0} 上限 {1} 到 {2}");

    /// <summary>The Last line after a workbench, stairs or entrance fix. {0} is the thing's name.</summary>
    public static readonly Phrase FixedThing = new("{0} fixed", "{0} 已修好");

    /// <summary>FailWhy when the action ended but the durability didn't move.</summary>
    public static readonly Phrase DidNotTake = new("The repair didn't take.", "没修上。");
}
