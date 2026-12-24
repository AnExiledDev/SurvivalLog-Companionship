using System.Collections.Generic;
using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>
/// A load or a trip stops her craft and leaves the materials on the bench. If she forgets the bench was hers, it never
/// counts as free again and she can't craft there.
/// </summary>
public sealed class CraftMarksTests
{
    [Fact]
    public void AMarkedBenchIsFoundUnderItsNewId()
    {
        var newIds = new Dictionary<long, long> { [4294967350] = 4294999999 };
        var benches = CraftMarks.Follow(new[] { "Companionship_MovedIn", CraftMarks.Of(4294967350, 2400) }, id => newIds.TryGetValue(id, out var now) ? now : null);

        var bench = Assert.Single(benches);

        Assert.Equal(4294999999, bench.Key);
        Assert.Equal(2400, bench.Value.ProductId);
        Assert.Null(bench.Value.Hers);
    }

    [Fact]
    public void ABenchThatIsGoneIsLeftOut() =>
        Assert.Empty(CraftMarks.Follow(new[] { CraftMarks.Of(54, 2400) }, _ => null));

    [Theory]
    [InlineData("Companionship_Making_")]
    [InlineData("Companionship_Making_54")]
    [InlineData("Companionship_Making_54_x")]
    [InlineData("Companionship_Making_54_2400_1")]
    [InlineData("Companionship_Making_54_2400_")]
    [InlineData("Companionship_Making_54_2400_100x0")]
    [InlineData("Companionship_Making_54_2400_100x3_1")]
    [InlineData("Companionship_Making_54_99999999999")]
    [InlineData("SomeOtherMod_Making_54_2400")]
    public void ABadMarkIsLeftOut(string tag) =>
        Assert.Empty(CraftMarks.Follow(new[] { tag }, id => id));

    [Fact]
    public void ABenchFromBeforeALoadIsClearedWhileHerThingsAreOnIt() =>
        Assert.Equal(HerBenchNow.ToClear, CraftMarks.Now(isFromBeforeLoad: true, isMarked: true, isIdle: true, isMaking: false, holdsHers: true));

    [Theory]
    [InlineData(true, false, false)]
    [InlineData(false, true, true)]
    [InlineData(false, false, true)]
    public void ABenchFromBeforeALoadIsYoursOnceYouUsedIt(bool isIdle, bool isMaking, bool holdsHers) =>
        Assert.Equal(HerBenchNow.NotHers, CraftMarks.Now(isFromBeforeLoad: true, isMarked: true, isIdle, isMaking, holdsHers));

    [Fact]
    public void ACraftIsLeftAloneWhileItRuns() =>
        Assert.Equal(HerBenchNow.Busy, CraftMarks.Now(isFromBeforeLoad: false, isMarked: true, isIdle: false, isMaking: true, holdsHers: true));

    [Fact]
    public void AFinishedCraftIsTakenOff() =>
        Assert.Equal(HerBenchNow.ToClear, CraftMarks.Now(isFromBeforeLoad: false, isMarked: true, isIdle: false, isMaking: false, holdsHers: true));

    [Fact]
    public void ABenchYouEmptiedIsNotHersEvenWithYourThingsOnIt() =>
        Assert.Equal(HerBenchNow.NotHers, CraftMarks.Now(isFromBeforeLoad: false, isMarked: true, isIdle: true, isMaking: false, holdsHers: true));

    [Fact]
    public void ABenchYouStartedACraftOnIsYours() =>
        Assert.Equal(HerBenchNow.NotHers, CraftMarks.Now(isFromBeforeLoad: false, isMarked: false, isIdle: false, isMaking: false, holdsHers: true));

    [Fact]
    public void WhatIsHersOnAStoppedBenchSurvivesTheNextLoad()
    {
        var hers = new Dictionary<int, int> { [101] = 2, [100] = 3 };
        var mark = CraftMarks.Of(54, new MarkedBench(2400, hers));

        Assert.Equal("Companionship_Making_54_2400_100x3-101x2", mark);
        Assert.Equal(hers, CraftMarks.Follow(new[] { mark }, id => id)[54].Hers);
    }

    /// <summary>The bench held 3 planks of hers. You added 5 planks as their own stack, and a rope.</summary>
    [Fact]
    public void YourStacksStayOnTheBench()
    {
        var stacks = new[] { new BenchStack(1, 100, 5), new BenchStack(2, 100, 3), new BenchStack(3, 200, 1) };

        Assert.Equal(new[] { new BenchStack(2, 100, 3) }, CraftMarks.ToTake(stacks, new Dictionary<int, int> { [100] = 3 }));
    }

    [Fact]
    public void AStackYouAddedToIsSplit()
    {
        Assert.Equal(new[] { new BenchStack(1, 100, 3) }, CraftMarks.ToTake(new[] { new BenchStack(1, 100, 8) }, new Dictionary<int, int> { [100] = 3 }));
    }

    [Fact]
    public void SheTakesWhatIsLeftWhenYouTookSomeOfHers()
    {
        Assert.Equal(new[] { new BenchStack(1, 100, 2) }, CraftMarks.ToTake(new[] { new BenchStack(1, 100, 2) }, new Dictionary<int, int> { [100] = 3, [101] = 1 }));
    }

    [Fact]
    public void WhatDidNotFitInStorageIsStillHers()
    {
        var left = CraftMarks.After(new Dictionary<int, int> { [100] = 3, [101] = 2 }, new Dictionary<int, int> { [100] = 3, [101] = 1 });

        Assert.Equal(new Dictionary<int, int> { [101] = 1 }, left);
    }
}
