using System.Collections.Generic;
using System.Linq;
using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>When the pen jobs are due, which animals she takes out and what goes into the Feed Grinder.</summary>
public sealed class PenDueTests
{
    private static readonly Dictionary<int, int> EmptyBin = new();

    [Theory]
    [InlineData("AnyDung", 0, true)]
    [InlineData("SlightlyDirty", 0, false)]
    [InlineData("SlightlyDirty", 1, true)]
    [InlineData("VeryDirty", 1, false)]
    [InlineData("VeryDirty", 2, true)]
    public void APenIsCleanedOnceItIsAsDirtyAsPicked(string when, int tier, bool isDue) => Assert.Equal(isDue, PenDue.IsDirty(1, tier, when));

    [Fact]
    public void APenWithNoManureIsNeverCleaned() => Assert.False(PenDue.IsDirty(0, 2, "AnyDung"));

    [Fact]
    public void TheTroughIsEmptiedAtThePercentPicked()
    {
        Assert.False(PenDue.IsTroughDue(15, 20, 80));
        Assert.True(PenDue.IsTroughDue(16, 20, 80));
        Assert.False(PenDue.IsTroughDue(5, 0, 80));
    }

    [Fact]
    public void APenIsShortByWhatItsAnimalsEatInTheDaysPicked()
    {
        Assert.Equal(1.5f, PenDue.FoodDays(15, 10));
        Assert.Equal(5, PenDue.FoodShort(15, 10, 2));
        Assert.Equal(0, PenDue.FoodShort(30, 10, 2));
        Assert.Equal(float.MaxValue, PenDue.FoodDays(0, 0));
    }

    [Theory]
    [InlineData(1, 2406)]
    [InlineData(2, 2407)]
    [InlineData(3, 2405)]
    public void EachSicknessGetsItsMedicineBeforeVeterinaryMedicine(int sick, int medicine) => Assert.Equal(new[] { medicine, 30051 }, PenDue.Cures(sick));

    [Fact]
    public void PlagueOnlyLeavesAColdAlone()
    {
        Assert.False(PenDue.IsSickEnough(1, "PlagueOnly"));
        Assert.True(PenDue.IsSickEnough(3, "PlagueOnly"));
        Assert.True(PenDue.IsSickEnough(1, "AllSickness"));
        Assert.False(PenDue.IsSickEnough(0, "AllSickness"));
    }

    [Fact]
    public void ADisinfectedPenIsNotSprayedAgain()
    {
        Assert.False(PenDue.IsDisinfectDue(0.5f, true, "Always"));
        Assert.True(PenDue.IsDisinfectDue(0, false, "Always"));
        Assert.False(PenDue.IsDisinfectDue(0, false, "DirtyOrSick"));
        Assert.True(PenDue.IsDisinfectDue(0, true, "DirtyOrSick"));
    }

    [Fact]
    public void SheTakesTheOldestAndLeavesTheNumberPickedOfEachKind()
    {
        var grown = new[] { Animal(1, 1, 30), Animal(2, 1, 10), Animal(3, 1, 20), Animal(4, 2, 5), Animal(5, 2, 6) };

        Assert.Equal(new[] { 2 }, PenDue.TakeOut(grown, 2));
    }

    [Fact]
    public void KeptAndSickAnimalsStayAndCountTowardTheNumberLeft()
    {
        var grown = new[] { Animal(1, 1, 1, isKept: true), Animal(2, 1, 2, isSick: true), Animal(3, 1, 3), Animal(4, 1, 4) };

        Assert.Equal(new[] { 3, 4 }, PenDue.TakeOut(grown, 2));
        Assert.Equal(new[] { 3, 4 }, PenDue.TakeOut(grown, 0));
    }

    [Fact]
    public void ABatchHasEveryFoodKindTheRecipeNeeds()
    {
        var picked = PenDue.Ingredients(new[] { Stack(1, 7, 1), Stack(2, 7, 2), Stack(3, 7, 3), Stack(4, 8, 9) }, new[] { 7, 8 }, EmptyBin, 2);

        Assert.Equal(new long[] { 1, 4 }, picked!.Select(stack => stack.ItemId));
    }

    [Fact]
    public void NoBatchWhenAFoodKindIsMissing()
    {
        Assert.Null(PenDue.Ingredients(new[] { Stack(1, 7, 1) }, new[] { 7, 8 }, EmptyBin, 4));
        Assert.NotNull(PenDue.Ingredients(new[] { Stack(1, 7, 1) }, new[] { 7, 8 }, new Dictionary<int, int> { [8] = 1 }, 4));
    }

    [Fact]
    public void ABatchStopsAtTheMostIngredientsPicked()
    {
        var stacks = Enumerable.Range(1, 20).Select(id => Stack(id, 7, id)).ToList();

        Assert.Equal(5, PenDue.Ingredients(stacks, new[] { 7 }, EmptyBin, 5)!.Count);
        Assert.Equal(3, PenDue.Ingredients(stacks, new[] { 7 }, new Dictionary<int, int> { [7] = 2 }, 5)!.Count);
        Assert.Equal(20, PenDue.Ingredients(stacks, new[] { 7 }, EmptyBin, 36)!.Count);
    }

    [Fact]
    public void EveryFeedChoiceIsItsOwnFeed()
    {
        var feeds = Settings.GrindFeed.Choices.Where(choice => choice != "MyAnimals").Select(PenDue.Feed).ToList();

        Assert.Equal(Enumerable.Range(30070, 8), feeds.OrderBy(id => id));
        Assert.Equal(0, PenDue.Feed("MyAnimals"));
    }

    [Fact]
    public void SheGrindsForTheFirstPenThatIsShortAndHasIngredients()
    {
        var wants = new[] { new[] { 1, 2 }, new[] { 3, 4 }, new[] { 5 } };
        var ready = new Dictionary<int, int> { [1] = 1, [2] = 1, [3] = 1 };

        // The first pen has 2 between its two feeds, and feed 3 can't be made.
        Assert.Equal(new GrindNext(1, 4, 1), PenDue.NextFeed(wants, Count, 2, feed => feed != 3));
        Assert.Equal(new GrindNext(2, 5, 0), PenDue.NextFeed(wants, Count, 2, feed => feed == 5));

        int Count(int feed) => ready.TryGetValue(feed, out var count) ? count : 0;
    }

    [Fact]
    public void AShortPenWithNoIngredientsIsNamedAndAFullStockIsNot()
    {
        var wants = new[] { new[] { 1 }, new[] { 2 } };

        Assert.Equal(new GrindNext(0, 0, 0), PenDue.NextFeed(wants, _ => 0, 1, _ => false));
        Assert.Null(PenDue.NextFeed(wants, _ => 1, 1, _ => true));
    }

    [Fact]
    public void EveryAnimalJobStartsOffAndHasAName()
    {
        Assert.All(Chores.Animals.Jobs, job =>
        {
            Assert.Equal("false", Settings.EnabledOf(job).Default);
            Assert.True(OwnJobs.Looks.ContainsKey(job.ActionId));
        });
    }

    private static GrownAnimal Animal(int uid, int species, float daysLeft, bool isKept = false, bool isSick = false) => new(uid, species, daysLeft, isKept, isSick);

    private static GrindStack Stack(long id, int need, float daysLeft) => new(id, 100, (int)id, need, daysLeft, 1);
}
