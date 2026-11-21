using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>How the runner reads her queue: the walk, then the button's actions, and only her own list counts.</summary>
public sealed class HerRunTests
{
    private const long List = 501;
    private const int Walk = 2;
    private const int Tidy = 117;

    [Fact]
    public void FinishingTheWalkIsArriving()
    {
        var run = new HerRun(List, Walk, new[] { Tidy });

        Assert.False(run.HasArrived);
        Assert.Equal(RunStep.Arrived, run.OnActionEnded(List, Walk, isBroken: false));
        Assert.True(run.HasArrived);
        Assert.False(run.RanToEnd);
    }

    [Fact]
    public void FinishingTheButtonsActionIsRunningToTheEnd()
    {
        var run = new HerRun(List, Walk, new[] { Tidy });

        run.OnActionEnded(List, Walk, false);

        Assert.Equal(RunStep.WorkDone, run.OnActionEnded(List, Tidy, false));
        Assert.True(run.RanToEnd);
    }

    [Fact]
    public void ABrokenOffActionIsNotDone()
    {
        var run = new HerRun(List, Walk, new[] { Tidy });

        run.OnActionEnded(List, Walk, false);

        Assert.Equal(RunStep.None, run.OnActionEnded(List, Tidy, isBroken: true));
        Assert.False(run.RanToEnd);
    }

    [Fact]
    public void ABrokenOffWalkIsNotArriving()
    {
        var run = new HerRun(List, Walk, new[] { Tidy });

        Assert.Equal(RunStep.None, run.OnActionEnded(List, Walk, isBroken: true));
        Assert.False(run.HasArrived);
    }

    [Fact]
    public void ActionsFromAnotherListDoNotCount()
    {
        // Her own needs (sleep, the toilet) run in lists of their own.
        var run = new HerRun(List, Walk, new[] { Tidy });

        Assert.Equal(RunStep.None, run.OnActionEnded(List + 1, Walk, false));
        Assert.Equal(RunStep.None, run.OnActionEnded(List + 1, Tidy, false));
        Assert.False(run.HasArrived);
        Assert.False(run.RanToEnd);
    }

    [Fact]
    public void EveryActionOfTheButtonHasToFinish()
    {
        var run = new HerRun(List, Walk, new[] { 40, 41, 40 });

        Assert.Equal(RunStep.None, run.OnActionEnded(List, 40, false));
        Assert.Equal(RunStep.None, run.OnActionEnded(List, 41, false));
        Assert.False(run.RanToEnd);
        Assert.Equal(RunStep.WorkDone, run.OnActionEnded(List, 40, false));
    }

    [Fact]
    public void FurnitureWithNoWalkCountsAsArrivedFromTheStart()
    {
        var run = new HerRun(List, approachActionId: 0, new[] { Tidy });

        Assert.True(run.HasArrived);
        Assert.Equal(RunStep.WorkDone, run.OnActionEnded(List, Tidy, false));
    }
}
