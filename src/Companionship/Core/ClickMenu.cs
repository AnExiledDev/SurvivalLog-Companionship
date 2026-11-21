using System.Collections.Generic;
using System.Linq;
using ExiledToolkit;

namespace Companionship.Core;

/// <summary>
/// The click menu's "do it now" rows. Each one shows only when one of its jobs has something due, and asking for it
/// puts every due check of those jobs at the front of Up next, in Up next's order.
/// </summary>
public static class ClickMenu
{
    private const int HarvestId = 1617;
    private const int CraftId = 37;
    private const int BagsId = 1654;

    /// <summary>The menu's extra rows from Up next. Low is what Craft would make; bagCount is how many things are in the bags.</summary>
    public static ClickMenuView From(IReadOnlyList<UpNextRow> rows, IReadOnlyList<ItemCount> low, int bagCount)
    {
        var hasCraftDue = DueFor(AskKind.Craft, rows).Any();
        var hasBagsDue = DueFor(AskKind.Bags, rows).Any();

        return new ClickMenuView(
            FirstText(AskKind.Repair, rows),
            FirstText(AskKind.Harvest, rows),
            hasCraftDue ? low : new List<ItemCount>(),
            hasBagsDue ? bagCount : 0);
    }

    /// <summary>The keys a menu row asks for.</summary>
    public static IReadOnlyList<string> KeysFor(AskKind kind, IReadOnlyList<UpNextRow> rows) =>
        DueFor(kind, rows).Select(check => check.Key).ToList();

    private static string FirstText(AskKind kind, IReadOnlyList<UpNextRow> rows) =>
        DueFor(kind, rows).FirstOrDefault() is { } check ? Text(check) : "";

    private static string Text(JobCheck check) => check.MenuText != "" ? check.MenuText : check.Why;

    /// <summary>Due checks of the kind's jobs, skipped ones too: asking for it brings them back today.</summary>
    private static IEnumerable<JobCheck> DueFor(AskKind kind, IReadOnlyList<UpNextRow> rows) =>
        rows.Select(row => row.Check).Where(check => check.State == JobState.Due && IsKind(kind, check.ActionId));

    private static bool IsKind(AskKind kind, int actionId) => kind switch
    {
        AskKind.Repair => Chores.TryFind(actionId, out var tab, out _, out _) && tab == Chores.Repairs,
        AskKind.Harvest => actionId == HarvestId,
        AskKind.Craft => actionId == CraftId,
        AskKind.Bags => actionId == BagsId,
        _ => false,
    };
}
