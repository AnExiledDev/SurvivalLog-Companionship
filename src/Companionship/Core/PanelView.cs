using System.Collections.Generic;
using ExiledToolkit;

namespace Companionship.Core;

/// <summary>Her card on the Today tab and the top of the click menu. Words are in the game's language.</summary>
public sealed record HerView(string Name, string Model, string Doing, string Where, int Satiety, int Stamina, int Morale)
{
    /// <summary>"" while her chores run, otherwise what the pause is ("for 2 hours", "until tomorrow").</summary>
    public string PausedFor { get; init; } = "";

    /// <summary>Whether she has moved in. Before that the panel shows when she will.</summary>
    public bool IsHome { get; init; }
}

/// <summary>
/// One line of Where things went: what she made, picked or moved, and where it ended up. ItemId is 0 for a dish,
/// which has its own Icon. Storage is the storage's name, or "" when it went to a shopping bag for BagWhy.
/// </summary>
public sealed record WentEntry(int Day, string Time, int ActionId, int ItemId, int Count, string What, string Icon, string Storage, string BagWhy);

/// <summary>One card under Needs you. Tab is the panel tab its button opens ("settings", "repairs").</summary>
public sealed record NeedItem(string Title, string Text, string Icon, string Tab, string Button);

/// <summary>One home storage for the Settings tab: its name, icon, tags and how full it is.</summary>
public sealed record StorageView(long Id, string Name, string Icon, IReadOnlyList<int> Tags, int Used, int Cap);

/// <summary>One item in a shopping bag by the front door, and why it's there.</summary>
public sealed record BagItem(int Box, int ItemId, int Count, string Why);

/// <summary>
/// The click menu's extra rows, each shown only when there is something to do. RepairNow and HarvestNow are the
/// row's small text ("Kitchen Window is at 72%"), "" to hide the row. Low is what Craft would make.
/// </summary>
public sealed record ClickMenuView(string RepairNow, string HarvestNow, IReadOnlyList<ItemCount> Low, int BagCount);

/// <summary>
/// Everything the panel shows, sent to page.js as JSON when any of it changes. Settings maps Setting.Name to its cfg
/// value. LastDone maps an action id to the "Last" line on its job ("Today 08:00, Farm Breakfast").
/// </summary>
public sealed record PanelView(
    HerView Her,
    IReadOnlyList<UpNextRow> UpNext,
    IReadOnlyList<WentEntry> Went,
    IReadOnlyList<NeedItem> Needs,
    IReadOnlyList<StorageView> Storages,
    IReadOnlyList<BagItem> Bags,
    IReadOnlyDictionary<string, string> Settings,
    IReadOnlyDictionary<int, string> LastDone,
    ClickMenuView Menu,
    int Day,
    string Time)
{
    /// <summary>Each job's button name, icon and tip from the game's tables, by action id. A missing job shows its English name.</summary>
    public IReadOnlyDictionary<int, JobLook> Jobs { get; init; } = new Dictionary<int, JobLook>();

    /// <summary>Names and icons of every item the panel shows: item lists, stock, bags, Where things went.</summary>
    public IReadOnlyDictionary<int, ItemLook> Items { get; init; } = new Dictionary<int, ItemLook>();

    /// <summary>Storage tag names and colors from the game's tag table, by tag id.</summary>
    public IReadOnlyDictionary<int, TagLook> Tags { get; init; } = new Dictionary<int, TagLook>();

    /// <summary>The model cards on the Her tab, in order. Choice is the [Model] Model value the card sets.</summary>
    public IReadOnlyList<ModelCard> Models { get; init; } = new List<ModelCard>();

    /// <summary>The 4 cards of Cook a Meal, one per stat, Satiety first. The Cooking job's preview reads the same list.</summary>
    public IReadOnlyList<CookOption> Cook { get; init; } = new List<CookOption>();

    /// <summary>The Cooking level and the storage dishes go to ("" for a shopping bag), for Cook a Meal's text.</summary>
    public int CookLevel { get; init; }

    public string DishesTo { get; init; } = "";

    /// <summary>Which jobs fill each storage tag, for the Settings tab's tag table. Job names are in the game's language.</summary>
    public IReadOnlyList<TagUse> TagUses { get; init; } = new List<TagUse>();

    /// <summary>For each item in the stock table and the bags: how many storage has and where a new one would go.</summary>
    public IReadOnlyDictionary<int, ItemPlace> Places { get; init; } = new Dictionary<int, ItemPlace>();

    /// <summary>What she'd eat next under her food settings, or null when nothing she may eat is in storage.</summary>
    public MealView? NextMeal { get; init; }

    /// <summary>Each fix of Repair Workbench, Stairs and Entrance, and how it stands.</summary>
    public IReadOnlyList<FixView> Fixes { get; init; } = new List<FixView>();

    /// <summary>The line under When she moves in about this save ("Casual play after the Girl Next Door ending"), "" for none.</summary>
    public string SaveNote { get; init; } = "";

    /// <summary>Whether the Her tab shows the button that asks the neighbor to move in.</summary>
    public bool CanAskMoveIn { get; init; }
}

/// <summary>A job's button as the game shows it. Tip is the game's tooltip, "" when it has none.</summary>
public sealed record JobLook(string Name, string Icon, string Tip);

/// <summary>An item's name and icon, the icon as a path under WebUI ("Res/...png").</summary>
public sealed record ItemLook(string Name, string Icon);

/// <summary>A storage tag's name and its color as a CSS color.</summary>
public sealed record TagLook(string Name, string Color);

/// <summary>One look she can have. IsTried marks the models built for an NPC at home.</summary>
public sealed record ModelCard(string Choice, string Name, string Note, string Pic, bool IsTried);

/// <summary>An ingredient of a dish and the storage it comes from.</summary>
public sealed record CookPart(string Name, string Icon, int Count, string From);

/// <summary>
/// One Cook a Meal card. Stat is Satiety, Stamina, Morale or Life. Dish is "" when she can't cook anything for it.
/// Others holds the dish's other stat gains by stat name. NearDish is the better dish she is one item short of, "" for none.
/// </summary>
public sealed record CookOption(string Stat, string Dish, string Icon, int Minutes, string Station, int Gain)
{
    public IReadOnlyDictionary<string, int> Others { get; init; } = new Dictionary<string, int>();
    public IReadOnlyList<CookPart> Parts { get; init; } = new List<CookPart>();
    public string NearDish { get; init; } = "";
    public int NearGain { get; init; }
    public string NearNeeds { get; init; } = "";
    public int NearCount { get; init; }
}

/// <summary>A storage tag her jobs put things under, and the jobs that do.</summary>
public sealed record TagUse(int Tag, IReadOnlyList<string> Who);

/// <summary>How many of an item storage holds, and where a new one goes: Storage's name, or "" with the tag no storage has.</summary>
public sealed record ItemPlace(int Have, string Storage, int MissingTag);

/// <summary>What she'd eat next: the food, the storage it's in, what it gives and what it's worth.</summary>
public sealed record MealView(string Name, string Icon, string From, int Satiety, int Worth);

/// <summary>One fix and its state line ("Done Day 3", "Waiting for Wooden Plank x4").</summary>
public sealed record FixView(string Name, string State, bool IsDone);
