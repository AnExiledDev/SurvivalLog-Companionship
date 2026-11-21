using System.Collections.Generic;
using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>
/// Uninstall prep. Her bag must end up somewhere you can get at before she leaves, since a game without the mod drops
/// her saved entry and everything in it. Only her entry may come out of the save.
/// </summary>
public sealed class UninstallTests
{
    private const int HerRow = 7700;

    [Fact]
    public void TurningItOnAtHomeSweepsRightAway()
    {
        Assert.Equal(UninstallStep.Sweep, Uninstall.OnSettingChanged(true, true));
    }

    [Fact]
    public void TurningItOnAwayWaitsForTheHomeToLoad()
    {
        Assert.Equal(UninstallStep.WaitForHome, Uninstall.OnSettingChanged(true, false));
        Assert.Equal(UninstallStep.Sweep, Uninstall.OnHomeLoaded(true));
    }

    [Fact]
    public void TurningItOffAtHomeRunsTheMoveInCheck()
    {
        Assert.Equal(UninstallStep.MoveInCheck, Uninstall.OnSettingChanged(false, true));
    }

    [Fact]
    public void WhileItIsOffNothingHappens()
    {
        Assert.Equal(UninstallStep.Nothing, Uninstall.OnSettingChanged(false, false));
        Assert.Equal(UninstallStep.Nothing, Uninstall.OnHomeLoaded(false));
    }

    [Fact]
    public void OnlyHerSavedEntryIsHers()
    {
        Assert.True(Uninstall.IsHers(Uninstall.DynamicNpc, HerRow, HerRow));
        Assert.False(Uninstall.IsHers(Uninstall.DynamicNpc, 2, HerRow));
        Assert.False(Uninstall.IsHers(1, HerRow, HerRow));
        Assert.False(Uninstall.IsHers(4, HerRow, HerRow));
    }

    [Fact]
    public void WhatTaggedStorageTakesNeverGoesFurther()
    {
        var places = new FakePlaces { Tagged = { [1] = 5 } };

        var emptied = Uninstall.EmptyBag(new[] { new BagStack(1, 5) }, places);

        Assert.Equal(new BagEmptied(5, 0, 0, 0), emptied);
        Assert.Empty(places.AskedAny);
        Assert.Empty(places.AskedFloor);
    }

    [Fact]
    public void WhatTaggedStorageCantTakeGoesToAnyStorageThenTheFloor()
    {
        var places = new FakePlaces { Tagged = { [1] = 2 }, Any = { [1] = 3 }, Floor = { [1] = 10 } };

        var emptied = Uninstall.EmptyBag(new[] { new BagStack(1, 10) }, places);

        Assert.Equal(new BagEmptied(2, 3, 5, 0), emptied);
        Assert.Equal(new[] { 8 }, places.AskedAny);
        Assert.Equal(new[] { 5 }, places.AskedFloor);
    }

    [Fact]
    public void WhatNothingTakesIsCountedAsLeft()
    {
        var places = new FakePlaces();

        var emptied = Uninstall.EmptyBag(new[] { new BagStack(1, 4), new BagStack(2, 3) }, places);

        Assert.Equal(new BagEmptied(0, 0, 0, 7), emptied);
    }

    [Fact]
    public void APlaceThatSaysItTookMoreThanWasLeftIsCappedAtWhatWasLeft()
    {
        var places = new FakePlaces { Tagged = { [1] = 50 } };

        var emptied = Uninstall.EmptyBag(new[] { new BagStack(1, 5) }, places);

        Assert.Equal(new BagEmptied(5, 0, 0, 0), emptied);
    }

    [Fact]
    public void EachStackIsEmptiedOnItsOwn()
    {
        var places = new FakePlaces { Tagged = { [1] = 4 }, Floor = { [2] = 3 } };

        var emptied = Uninstall.EmptyBag(new[] { new BagStack(1, 4), new BagStack(2, 3) }, places);

        Assert.Equal(new BagEmptied(4, 0, 3, 0), emptied);
        Assert.Equal(new[] { 3 }, places.AskedFloor);
    }

    /// <summary>Each place takes up to what its table says for a stack id, or nothing.</summary>
    private sealed class FakePlaces : IBagPlaces
    {
        public Dictionary<long, int> Tagged { get; } = new();

        public Dictionary<long, int> Any { get; } = new();

        public Dictionary<long, int> Floor { get; } = new();

        public List<int> AskedAny { get; } = new();

        public List<int> AskedFloor { get; } = new();

        public int ToTagged(BagStack stack) => Tagged.TryGetValue(stack.Id, out var room) ? room : 0;

        public int ToAnyStorage(BagStack stack, int count)
        {
            AskedAny.Add(count);

            return Any.TryGetValue(stack.Id, out var room) ? System.Math.Min(room, count) : 0;
        }

        public int ToFloor(BagStack stack, int count)
        {
            AskedFloor.Add(count);

            return Floor.TryGetValue(stack.Id, out var room) ? System.Math.Min(room, count) : 0;
        }
    }
}
