using System.Collections.Generic;
using System.Linq;

namespace Companionship.Core;

/// <summary>
/// Up next, in the order she'll do it. Her brain takes Next and the panel shows Order, so the two always agree.
/// </summary>
public static class JobPicker
{
    /// <summary>
    /// Keeps a row when it is the job she is on, or you asked for it, or its tab and its job are both on. A NotDue row
    /// shows only when it is the current job or asked, and then counts as Due. Rows go Now, Due, Waiting, Skipped.
    /// Inside a group: asked first (newest ask first), then tab priority, then tab order, then job order.
    /// </summary>
    public static IReadOnlyList<UpNextRow> Order(PickerInput input)
    {
        var rows = new List<(UpNextRow Row, long Asked, int Rank, int Tab, int Job)>();

        foreach (var check in input.Checks)
        {
            var isNow = input.CurrentKey != null && check.Key == input.CurrentKey;
            var isAsked = input.AskedAt.TryGetValue(check.Key, out var askedAt);
            var isFound = Chores.TryFind(check.ActionId, out var tab, out var tabIndex, out var jobIndex);
            var isOn = isFound
                && input.Settings.IsOn(Settings.EnabledOf(tab))
                && input.Settings.IsOn(Settings.EnabledOf(tab.Jobs[jobIndex]));

            if (!isNow && !isAsked && !isOn) continue;
            if (check.State == JobState.NotDue && !isNow && !isAsked) continue;

            var group = isNow ? UpNextGroup.Now
                : input.SkippedToday.Contains(check.Key) ? UpNextGroup.Skipped
                : check.State == JobState.Waiting ? UpNextGroup.Waiting
                : UpNextGroup.Due;
            var rank = isFound ? (int)Settings.ParsePriority(input.Settings.Choice(Settings.PriorityOf(tab))) : int.MaxValue;

            rows.Add((new UpNextRow(check, group, isAsked), isAsked ? askedAt : 0, rank,
                isFound ? tabIndex : int.MaxValue, isFound ? jobIndex : int.MaxValue));
        }

        return rows
            .OrderBy(row => row.Row.Group)
            .ThenByDescending(row => row.Asked)
            .ThenBy(row => row.Rank)
            .ThenBy(row => row.Tab)
            .ThenBy(row => row.Job)
            .Select(row => row.Row)
            .ToList();
    }

    /// <summary>The first Due row: what she does once the job she is on ends. Null when nothing is due.</summary>
    public static JobCheck? Next(PickerInput input) =>
        Order(input).FirstOrDefault(row => row.Group == UpNextGroup.Due)?.Check;
}
