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
        Assert.Equal(2400, bench.Value);
    }

    [Fact]
    public void ABenchThatIsGoneIsLeftOut() =>
        Assert.Empty(CraftMarks.Follow(new[] { CraftMarks.Of(54, 2400) }, _ => null));

    [Theory]
    [InlineData("Companionship_Making_")]
    [InlineData("Companionship_Making_54")]
    [InlineData("Companionship_Making_54_x")]
    [InlineData("Companionship_Making_54_2400_1")]
    [InlineData("Companionship_Making_54_99999999999")]
    [InlineData("SomeOtherMod_Making_54_2400")]
    public void ABadMarkIsLeftOut(string tag) =>
        Assert.Empty(CraftMarks.Follow(new[] { tag }, id => id));

    [Fact]
    public void ABenchFromBeforeALoadIsClearedWhileHerThingsAreOnIt() =>
        Assert.Equal(HerBenchNow.ToClear, CraftMarks.Now(isFromBeforeLoad: true, isMarked: true, isIdle: true, isMaking: false, holdsAnything: true));

    [Theory]
    [InlineData(true, false, false)]
    [InlineData(false, true, true)]
    [InlineData(false, false, true)]
    public void ABenchFromBeforeALoadIsYoursOnceYouUsedIt(bool isIdle, bool isMaking, bool holdsAnything) =>
        Assert.Equal(HerBenchNow.NotHers, CraftMarks.Now(isFromBeforeLoad: true, isMarked: true, isIdle, isMaking, holdsAnything));

    [Fact]
    public void ACraftIsLeftAloneWhileItRuns() =>
        Assert.Equal(HerBenchNow.Busy, CraftMarks.Now(isFromBeforeLoad: false, isMarked: true, isIdle: false, isMaking: true, holdsAnything: true));

    [Fact]
    public void AFinishedCraftIsTakenOff() =>
        Assert.Equal(HerBenchNow.ToClear, CraftMarks.Now(isFromBeforeLoad: false, isMarked: true, isIdle: false, isMaking: false, holdsAnything: true));

    [Fact]
    public void ABenchYouEmptiedIsNotHersEvenWithYourThingsOnIt() =>
        Assert.Equal(HerBenchNow.NotHers, CraftMarks.Now(isFromBeforeLoad: false, isMarked: true, isIdle: true, isMaking: false, holdsAnything: true));

    [Fact]
    public void ABenchYouStartedACraftOnIsYours() =>
        Assert.Equal(HerBenchNow.NotHers, CraftMarks.Now(isFromBeforeLoad: false, isMarked: false, isIdle: false, isMaking: false, holdsAnything: true));
}
