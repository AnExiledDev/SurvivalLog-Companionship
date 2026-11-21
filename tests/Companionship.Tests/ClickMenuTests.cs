using System.Collections.Generic;
using Companionship.Core;
using ExiledToolkit;
using Xunit;

namespace Companionship.Tests;

/// <summary>Repair now, Harvest now, Craft what's low and Put the shopping bags away show only when there's something to do.</summary>
public sealed class ClickMenuTests
{
    private static readonly ItemCount[] Low = { new(20330, 2) };

    [Fact]
    public void NothingDueHidesEveryRow()
    {
        var rows = Rows(Check(44, "window", JobState.NotDue, "It's at 90%"), Check(1617, "planter:3", JobState.Waiting, "Nothing is ripe"));

        var menu = ClickMenu.From(rows, Low, 3);

        Assert.Equal("", menu.RepairNow);
        Assert.Equal("", menu.HarvestNow);
        Assert.Empty(menu.Low);
        Assert.Equal(0, menu.BagCount);
    }

    [Fact]
    public void RepairNowNamesTheFirstDueRepairInUpNextOrder()
    {
        var rows = Rows(
            Check(1617, "planter:6", JobState.Due, "Corn is ripe") with { MenuText = "Corn in planter 6 is ripe" },
            Check(44, "window:kitchen", JobState.Due, "Kitchen Window is at 72%"),
            Check(30, "door:front", JobState.Due, "Front Door is at 40%"));

        var menu = ClickMenu.From(rows, Low, 0);

        Assert.Equal("Kitchen Window is at 72%", menu.RepairNow);
        Assert.Equal("Corn in planter 6 is ripe", menu.HarvestNow);
    }

    [Fact]
    public void RepairNowAsksForEveryDueRepairAndNothingElse()
    {
        var rows = Rows(
            Check(44, "window:kitchen", JobState.Due, ""),
            Check(1617, "planter:6", JobState.Due, ""),
            Check(220, "entrance", JobState.Waiting, ""),
            Check(30, "door:front", JobState.Due, ""));

        Assert.Equal(new[] { "window:kitchen", "door:front" }, ClickMenu.KeysFor(AskKind.Repair, rows));
    }

    [Fact]
    public void CraftAndBagsShowOnlyWhileTheirJobIsDue()
    {
        var rows = Rows(Check(37, "craft", JobState.Due, ""), Check(1654, "bags", JobState.Due, ""));

        var menu = ClickMenu.From(rows, Low, 3);

        Assert.Equal(Low, menu.Low);
        Assert.Equal(3, menu.BagCount);
    }

    private static JobCheck Check(int actionId, string key, JobState state, string why) => new(actionId, key, state, "", "", why);

    private static IReadOnlyList<UpNextRow> Rows(params JobCheck[] checks)
    {
        var rows = new List<UpNextRow>();

        foreach (var check in checks) rows.Add(new UpNextRow(check, check.State == JobState.Due ? UpNextGroup.Due : UpNextGroup.Waiting, false));

        return rows;
    }
}
