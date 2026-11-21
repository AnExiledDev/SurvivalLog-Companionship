using System.Linq;
using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>When the rat cages, the batteries and the evening chores are due, and which food goes into a cage.</summary>
public sealed class HouseDueTests
{
    private const long Day = GameClock.Day;

    [Fact]
    public void CageFoodLastsWhatTheRatsEatInADay()
    {
        Assert.Equal(2f, HouseDue.CageDays(2 * 3 * 0.5f * HouseDue.CageTicksPerDay, 3, 0.5f), 3);
    }

    [Fact]
    public void ACageWithNoLiveRatsNeverRunsOut()
    {
        Assert.Equal(float.MaxValue, HouseDue.CageDays(0, 0, 0.5f));
        Assert.False(HouseDue.IsCageDue(0, 0, 0.5f, 3));
    }

    [Fact]
    public void ACageIsDueWhenItsFoodLastsFewerDaysThanPicked()
    {
        var oneDay = HouseDue.CageTicksPerDay * 1f;

        Assert.True(HouseDue.IsCageDue(2.9f * oneDay, 1, 1, 3));
        Assert.False(HouseDue.IsCageDue(3 * oneDay, 1, 1, 3));
    }

    [Fact]
    public void FoodShortIsWhatTheCageStillNeedsForTheDaysPicked()
    {
        var oneDay = HouseDue.CageTicksPerDay * 1f;

        Assert.Equal(2 * oneDay, HouseDue.FoodShort(oneDay, 1, 1, 3), 3);
        Assert.Equal(0f, HouseDue.FoodShort(5 * oneDay, 1, 1, 3));
    }

    [Fact]
    public void SpoilsSoonestFirstFeedsWhatSpoilsFirstAndKeepsWhatNeverSpoilsForLast()
    {
        var food = new[] { Food(1, days: float.MaxValue, trade: 1), Food(2, days: 4, trade: 9), Food(3, days: 1, trade: 5) };

        Assert.Equal(new long[] { 3, 2, 1 }, HouseDue.PickFood(food, 1000, "SpoilsSoonestFirst").Select(stack => stack.ItemId));
    }

    [Fact]
    public void CheapestFirstFeedsWhatSellsForLeast()
    {
        var food = new[] { Food(1, days: 1, trade: 9), Food(2, days: 4, trade: 2), Food(3, days: 2, trade: 5) };

        Assert.Equal(new long[] { 2, 3, 1 }, HouseDue.PickFood(food, 1000, "CheapestFirst").Select(stack => stack.ItemId));
    }

    [Fact]
    public void SheStopsOnceTheStacksCoverWhatTheCageIsShort()
    {
        var food = new[] { Food(1, days: 1, trade: 1, each: 10, count: 3), Food(2, days: 2, trade: 1, each: 10, count: 3), Food(3, days: 3, trade: 1) };

        Assert.Equal(new long[] { 1, 2 }, HouseDue.PickFood(food, 31, "SpoilsSoonestFirst").Select(stack => stack.ItemId));
        Assert.Equal(new long[] { 1 }, HouseDue.PickFood(food, 30, "SpoilsSoonestFirst").Select(stack => stack.ItemId));
    }

    [Fact]
    public void FoodWithNoValueIsLeftOut()
    {
        var food = new[] { Food(1, days: 1, trade: 1, each: 0), Food(2, days: 1, trade: 1, count: 0), Food(3, days: 9, trade: 9) };

        Assert.Equal(new long[] { 3 }, HouseDue.PickFood(food, 1000, "SpoilsSoonestFirst").Select(stack => stack.ItemId));
    }

    [Fact]
    public void PowerPercentRoundsDown()
    {
        Assert.Equal(29, HouseDue.PowerPercent(299, 1000));
        Assert.Equal(0, HouseDue.PowerPercent(10, 0));
    }

    [Fact]
    public void PowerIsLowUnderTheLine()
    {
        Assert.True(HouseDue.IsPowerLow(299, 1000, 30));
        Assert.False(HouseDue.IsPowerLow(300, 1000, 30));
    }

    [Fact]
    public void WithNoBatteryThereIsNothingToCharge()
    {
        Assert.False(HouseDue.IsPowerLow(0, 0, 30));
    }

    [Fact]
    public void TheEveningStartsAtSixOClock()
    {
        Assert.False(HouseDue.IsEvening(3 * Day + HouseDue.EveningStartsAt - 1));
        Assert.True(HouseDue.IsEvening(3 * Day + HouseDue.EveningStartsAt));
        Assert.True(HouseDue.IsEvening(3 * Day + Day - 1));
        Assert.False(HouseDue.IsEvening(4 * Day));
    }

    [Fact]
    public void AnEveningChoreIsDoneOnceADay()
    {
        var evening = 3 * Day + HouseDue.EveningStartsAt;

        Assert.True(HouseDue.IsEveningDue(evening, 2));
        Assert.False(HouseDue.IsEveningDue(evening, 3));
        Assert.True(HouseDue.IsEveningDue(evening + Day, 3));
        Assert.False(HouseDue.IsEveningDue(3 * Day + 3600, 2));
    }

    private static RatFood Food(long id, float days, int trade, float each = 5, int count = 2) => new(id, 100, 20000 + (int)id, count, each, days, trade);
}
