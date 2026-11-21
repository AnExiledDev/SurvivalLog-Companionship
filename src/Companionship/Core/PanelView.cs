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
    string Time);
