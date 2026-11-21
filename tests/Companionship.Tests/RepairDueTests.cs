using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>When a door, window or fixture repair is due, and what Repair Workbench, Stairs and Entrance shows.</summary>
public sealed class RepairDueTests
{
    [Fact]
    public void PercentRoundsDownTheWayTheGameReadsIt()
    {
        Assert.Equal(54, RepairDue.Percent(549, 1000));
        Assert.Equal(99, RepairDue.Percent(999, 1000));
        Assert.Equal(100, RepairDue.Percent(1000, 1000));
    }

    [Fact]
    public void SomethingWithNoMaxCountsAsWhole()
    {
        Assert.Equal(100, RepairDue.Percent(0, 0));
    }

    [Fact]
    public void PercentStaysBetweenNothingAndWhole()
    {
        Assert.Equal(0, RepairDue.Percent(-5, 100));
        Assert.Equal(100, RepairDue.Percent(150, 100));
    }

    [Fact]
    public void AWholeDoorHasNothingToDo()
    {
        Assert.Null(RepairDue.State(100, 80, true));
    }

    [Fact]
    public void ADoorUnderTheLineIsDueWhenSheCanPay()
    {
        Assert.Equal(JobState.Due, RepairDue.State(79, 80, true));
    }

    [Fact]
    public void ADoorUnderTheLineWaitsWhenSheCannotPay()
    {
        Assert.Equal(JobState.Waiting, RepairDue.State(79, 80, false));
    }

    [Fact]
    public void ADoorAtTheLineIsNotDueYet()
    {
        Assert.Equal(JobState.NotDue, RepairDue.State(80, 80, true));
        Assert.Equal(JobState.NotDue, RepairDue.State(99, 80, false));
    }

    [Fact]
    public void SheKeepsTheLineOfAnItemPicked()
    {
        Assert.True(RepairDue.CanSpare(10, 4, 6));
        Assert.False(RepairDue.CanSpare(10, 5, 6));
        Assert.True(RepairDue.CanSpare(0, 0, 6));
    }

    [Fact]
    public void SheNeedsAtLeastWhatOneFixUses()
    {
        Assert.True(RepairDue.HasEnough(3, 3));
        Assert.False(RepairDue.HasEnough(2, 3));
        Assert.True(RepairDue.HasEnough(0, 0));
    }

    [Fact]
    public void AFixedFixtureShowsTheDaySheDidIt()
    {
        var fix = RepairDue.Fix("Workbench", false, 12, "", false);

        Assert.True(fix.IsDone);
        Assert.Equal(RepairTexts.DoneOnDay.Say(false, 12), fix.State);
    }

    [Fact]
    public void AFixtureFixedBeforeSheCameShowsDone()
    {
        var fix = RepairDue.Fix("Workbench", false, 0, "", false);

        Assert.True(fix.IsDone);
        Assert.Equal(RepairTexts.Done.Pick(false), fix.State);
    }

    [Fact]
    public void ABrokenFixtureShowsWhatItWaitsFor()
    {
        Assert.Equal("Needs 3 Wooden Plank", RepairDue.Fix("Stairs", true, 0, "Needs 3 Wooden Plank", false).State);
        Assert.Equal(RepairTexts.NotFixedYet.Pick(false), RepairDue.Fix("Stairs", true, 0, "", false).State);
        Assert.False(RepairDue.Fix("Stairs", true, 0, "", false).IsDone);
    }
}
