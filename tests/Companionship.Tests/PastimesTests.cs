using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>
/// What she does when nothing is due. She should vary it, never stand around while there is something
/// she can do, keep out of your way and keep clear of doors and beds. Getting it wrong has her pacing the same two
/// spots, or standing where you need to go.
/// </summary>
public sealed class PastimesTests
{
    /// <summary>A roll that always comes up lowest, so the chance always passes and the first choice wins.</summary>
    private static int Lowest(int max) => 0;

    /// <summary>A roll that always comes up highest.</summary>
    private static int Highest(int max) => max - 1;

    /// <summary>Settings with only these kinds on.</summary>
    private static TestSettings Only(params PastimeKind[] on) =>
        Pastimes.Kinds.Aggregate(new TestSettings(), (settings, kind) => settings.With(Pastimes.SettingOf(kind), on.Contains(kind)));

    /// <summary>The kind she tries first, or null when she stands still.</summary>
    private static PastimeKind? Pick(ISettings settings, PastimeKind? last, Func<int, int> roll) =>
        Pastimes.Order(settings, last, roll).Kinds is { Count: > 0 } order ? order[0] : null;

    [Fact]
    public void NothingWhenPastimesAreOff()
    {
        var settings = new TestSettings().With(Settings.PastimesOn, false);

        Assert.Null(Pick(settings, null, Lowest));
    }

    [Fact]
    public void AllOnAtFirst()
    {
        // She was asked to do something instead of standing around, so a fresh install has it all on.
        var settings = new TestSettings();

        Assert.True(settings.IsOn(Settings.PastimesOn));
        Assert.All(Pastimes.Kinds, kind => Assert.True(settings.IsOn(Pastimes.SettingOf(kind))));
    }

    [Fact]
    public void ChanceDecidesWhetherSheGoesSomewhere()
    {
        var settings = new TestSettings().With(Settings.PastimeChance, 70);

        Assert.False(Pastimes.Order(settings, null, max => max == 100 ? 69 : 0).StaysPut);
        Assert.True(Pastimes.Order(settings, null, max => max == 100 ? 70 : 0).StaysPut);
    }

    [Fact]
    public void StayingPutIsStillSomethingToDo()
    {
        var order = Pastimes.Order(new TestSettings(), null, Highest);

        Assert.True(order.StaysPut);
        Assert.Equal(new[] { PastimeKind.Stretch, PastimeKind.Dance, PastimeKind.SitOnFloor }, order.Kinds.OrderBy(kind => kind));
    }

    [Fact]
    public void WalksSomewhereWhenNothingFitsWhereSheIs()
    {
        var order = Pastimes.Order(Only(PastimeKind.Walk, PastimeKind.Read), null, Highest);

        Assert.False(order.StaysPut);
        Assert.Equal(new[] { PastimeKind.Walk, PastimeKind.Read }, order.Kinds.OrderBy(kind => kind));
        Assert.Equal(PastimeKind.Dance, Pick(Only(PastimeKind.Walk, PastimeKind.Dance), null, Highest));
    }

    [Fact]
    public void LastKindIsTheOneTriedLast()
    {
        for (var i = 0; i < Pastimes.Kinds.Count; i++)
        {
            var roll = i;
            var order = Pastimes.Order(new TestSettings(), PastimeKind.Rest, max => max == 100 ? 0 : roll % max);

            Assert.Equal(PastimeKind.Rest, order.Kinds[^1]);
            Assert.Equal(Pastimes.Kinds.Count, order.Kinds.Distinct().Count());
        }
    }

    [Fact]
    public void KindTurnedOffIsNeverPicked()
    {
        var settings = new TestSettings().With(Settings.PastimeWalk, false).With(Settings.PastimeRest, false);

        Assert.DoesNotContain(PastimeKind.Walk, Pastimes.Order(settings, null, Lowest).Kinds);
        Assert.DoesNotContain(PastimeKind.Rest, Pastimes.Order(settings, PastimeKind.Rest, Lowest).Kinds);
        Assert.False(Pastimes.IsAllowed(PastimeKind.Walk, settings));
        Assert.True(Pastimes.IsAllowed(PastimeKind.Window, settings));
    }

    [Fact]
    public void ReadingAndSittingEachHaveTheirOwnSwitch()
    {
        var noReading = new TestSettings().With(Settings.PastimeRead, false);
        var noSitting = new TestSettings().With(Settings.PastimeSit, false);

        Assert.False(Pastimes.IsAllowed(PastimeKind.Read, noReading));
        Assert.True(Pastimes.IsAllowed(PastimeKind.Sit, noReading));
        Assert.False(Pastimes.IsAllowed(PastimeKind.Sit, noSitting));
        Assert.True(Pastimes.IsAllowed(PastimeKind.Read, noSitting));
    }

    [Fact]
    public void ReadingAndSittingStartOn()
    {
        Assert.True(Pastimes.IsAllowed(PastimeKind.Read, new TestSettings()));
        Assert.True(Pastimes.IsAllowed(PastimeKind.Sit, new TestSettings()));
    }

    [Fact]
    public void TurningPastimesOffStopsEveryKind()
    {
        var settings = new TestSettings().With(Settings.PastimesOn, false);

        Assert.All(Pastimes.Kinds, kind => Assert.False(Pastimes.IsAllowed(kind, settings)));
    }

    [Fact]
    public void EveryPastimeSettingIsKnown()
    {
        Assert.True(Pastimes.IsPastimeSetting(Settings.PastimesOn));
        Assert.True(Pastimes.IsPastimeSetting(Settings.PastimeChance));
        Assert.All(Pastimes.Kinds, kind => Assert.True(Pastimes.IsPastimeSetting(Pastimes.SettingOf(kind))));
        Assert.False(Pastimes.IsPastimeSetting(Settings.SleepShareBed));
    }

    [Fact]
    public void LoneKindTakesEveryTurn()
    {
        // With only one kind on, "never the same twice" would leave her standing every other turn.
        var turns = new PastimeTurns();

        for (var i = 0; i < 3; i++) Assert.Equal(PastimeKind.Walk, turns.Next(Only(PastimeKind.Walk), Lowest, (_, _) => true));
    }

    [Fact]
    public void TurnsVaryWithEverythingOn()
    {
        var settings = new TestSettings();
        var turns = new PastimeTurns();
        PastimeKind? last = null;

        for (var i = 0; i < 6; i++)
        {
            var next = turns.Next(settings, Lowest, (_, _) => true);

            Assert.NotNull(next);
            Assert.NotEqual(last, next);
            last = next;
        }
    }

    [Fact]
    public void WalkSkipsSpotsByDoorsBedsAndYou()
    {
        var her = new FloorSpot(0, 0);
        var spots = new[]
        {
            new FloorSpot(1, 0), // too close to where she stands
            new FloorSpot(5, 0), // by a door
            new FloorSpot(0, 5), // next to you
            new FloorSpot(-5, 0), // fine
            new FloorSpot(0, -5), // where she stopped last time
        };

        var order = Pastimes.WalkSpots(spots, her, new FloorSpot(0, 5.5f), new FloorSpot(0, -5), new[] { new FloorSpot(5.5f, 0) }, Lowest);

        Assert.Equal(new[] { 3 }, order);
    }

    [Fact]
    public void WalkWithNobodyAroundCanGoAnywhereFarEnough()
    {
        var spots = new[] { new FloorSpot(3, 0), new FloorSpot(-3, 0), new FloorSpot(0, 3) };

        var order = Pastimes.WalkSpots(spots, new FloorSpot(0, 0), null, null, new FloorSpot[0], Lowest);

        Assert.Equal(new[] { 0, 1, 2 }, order.OrderBy(i => i));
    }

    [Fact]
    public void StepAwayGoesToTheNearestSpotClearOfTheBed()
    {
        var bed = new FloorSpot(0, 0);
        var spots = new[]
        {
            new FloorSpot(1, 0), // still in your way
            new FloorSpot(6, 0), // far
            new FloorSpot(3, 0), // nearest clear spot
            new FloorSpot(0, 2.5f), // by a door
        };

        var order = Pastimes.StepAwaySpots(spots, bed, new[] { new FloorSpot(0, 3) });

        Assert.Equal(new[] { 2, 1 }, order);
        Assert.All(order, i => Assert.True(spots[i].DistanceTo(bed) >= Pastimes.StepAwayDistance));
    }

    [Fact]
    public void SeatIsNotTheOneSheUsedLast()
    {
        Assert.Equal(8L, Pastimes.PickFurniture(new long[] { 7, 8 }, 7, Lowest));
        Assert.Equal(8L, Pastimes.PickFurniture(new long[] { 7, 8 }, 7, Highest));
    }

    [Fact]
    public void LoneSeatCanBeUsedAgain()
    {
        Assert.Equal(7L, Pastimes.PickFurniture(new long[] { 7 }, 7, Lowest));
        Assert.Null(Pastimes.PickFurniture(new long[0], 7, Lowest));
    }

    [Fact]
    public void WaitBetweenPastimesIsShort()
    {
        // Half a second to two and a half seconds at normal speed. Any longer and she is just standing there.
        Assert.Equal(60, Pastimes.PauseAfter(Lowest));
        Assert.Equal(300, Pastimes.PauseAfter(Highest));
        Assert.Equal(600, Pastimes.StandFor(Lowest));
        Assert.Equal(2400, Pastimes.StandFor(Highest));
    }

    [Theory]
    [InlineData(1200)]
    [InlineData(100000)]
    public void FastTimeDoesntMakeHerThinkEveryFrame(int timeScale)
    {
        // While you sleep a few game minutes are over within a frame, and each think looks over the whole house.
        Assert.Equal(29.5f, Pastimes.TimerFor(0f, 30f, 60, timeScale), 3);
    }

    [Theory]
    [InlineData(120, 30f)]
    [InlineData(240, 15f)]
    [InlineData(160, 22.5f)]
    public void PauseIsShorterThanTheHourBetweenThinks(int timeScale, float thinkTime)
    {
        // Her timer runs in real seconds. Taking game seconds off it did nothing, so she stood still for the whole hour.
        var shortest = thinkTime - Pastimes.TimerFor(0f, thinkTime, Pastimes.StandFor(Lowest), timeScale);
        var longest = thinkTime - Pastimes.TimerFor(0f, thinkTime, Pastimes.StandFor(Highest), timeScale);

        Assert.Equal(thinkTime / 6f, shortest, 3);
        Assert.Equal(thinkTime * 2f / 3f, longest, 3);
    }

    [Fact]
    public void ThinkingSoonerThanThePauseStays()
    {
        Assert.Equal(29f, Pastimes.TimerFor(29f, 30f, 600, 120));
        Assert.Equal(30f, Pastimes.TimerFor(4f, 30f, 0, 120));
    }

    [Fact]
    public void AnotherKindIsTriedWhenTheFirstHasNowhereToGo()
    {
        var turns = new PastimeTurns();
        var tried = new List<PastimeKind>();

        bool OnlyReading(PastimeKind kind, bool staysPut)
        {
            tried.Add(kind);

            return kind == PastimeKind.Read;
        }

        Assert.Equal(PastimeKind.Read, turns.Next(new TestSettings(), Lowest, OnlyReading));
        Assert.Equal(PastimeKind.Read, turns.Last);
        Assert.Equal(tried.Distinct(), tried);
    }

    [Fact]
    public void NothingThatStartsLeavesHerStanding()
    {
        var turns = new PastimeTurns();

        Assert.Null(turns.Next(new TestSettings(), Lowest, (_, _) => false));
        Assert.Null(turns.Last);
    }
}
