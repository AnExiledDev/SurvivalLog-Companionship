using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>
/// Her picks spend your seeds and fertilizer. The wrong seed fills a planter with a crop you didn't want, and a pick
/// that ignores Keep at least eats the last seeds you were saving.
/// </summary>
public class FarmPicksTests
{
    [Fact]
    public void SameCropAgainTriesTheLastCropOnly()
    {
        Assert.Equal(new[] { 15040 }, FarmPicks.SeedOrder("SameCropAgain", 15040, new[] { 15026, 15030 }));
    }

    [Fact]
    public void SameCropAgainGoesByTheListForANewPlanter()
    {
        Assert.Equal(new[] { 15026, 15030 }, FarmPicks.SeedOrder("SameCropAgain", 0, new[] { 15026, 15030 }));
    }

    [Fact]
    public void FromMyListIgnoresTheLastCrop()
    {
        Assert.Equal(new[] { 15026, 15030 }, FarmPicks.SeedOrder("FromMyList", 15040, new[] { 15026, 15030, 15026 }));
    }

    [Theory]
    [InlineData(4, 1, 4)]
    [InlineData(4, 2, 2)]
    [InlineData(4, 5, 0)]
    [InlineData(4, 0, 0)]
    public void SeedsForThePlanterSize(int capacity, int size, int seeds)
    {
        Assert.Equal(seeds, FarmPicks.SeedsFor(capacity, size));
    }

    [Fact]
    public void SeedPickKeepsTheSeedsYouSave()
    {
        var options = new[] { new SeedOption(15026, 1, 4), new SeedOption(15030, 1, 5) };

        Assert.Equal(new SeedPick(15030, 4), FarmPicks.Seed(options, 4, keepAtLeast: 1));
    }

    [Fact]
    public void SeedPickSkipsACropThatDoesNotFit()
    {
        var options = new[] { new SeedOption(15026, 6, 20), new SeedOption(15030, 2, 2) };

        Assert.Equal(new SeedPick(15030, 2), FarmPicks.Seed(options, 4, keepAtLeast: 0));
    }

    [Fact]
    public void NoSeedPickWhenStorageIsShort()
    {
        Assert.Null(FarmPicks.Seed(new[] { new SeedOption(15026, 1, 3) }, 4, keepAtLeast: 0));
    }

    private static readonly FertilizerOption[] Fertilizers =
    {
        new(15501, 10, 9),
        new(15502, 30, 9),
        new(15503, 60, 3),
    };

    [Fact]
    public void CheapestFirstUsesTheLowestValue()
    {
        Assert.Equal(15501, FarmPicks.Fertilizer(Fertilizers, "CheapestFirst", 4, keepAtLeast: 2));
    }

    [Fact]
    public void BestFirstUsesTheHighestValueThatHasEnough()
    {
        Assert.Equal(15502, FarmPicks.Fertilizer(Fertilizers, "BestFirst", 4, keepAtLeast: 2));
    }

    [Fact]
    public void NoFertilizerWhenNoneHasEnoughOverKeep()
    {
        Assert.Equal(0, FarmPicks.Fertilizer(Fertilizers, "CheapestFirst", 8, keepAtLeast: 2));
    }

    /// <summary>A big planter takes 4 of one kind, so 6 of it covers the planter and the 2 she keeps.</summary>
    [Fact]
    public void SixOfOneKindFeedsABigPlanterAndKeepsTwo()
    {
        Assert.Equal(15501, FarmPicks.Fertilizer(new[] { new FertilizerOption(15501, 8, 6) }, "CheapestFirst", 4, keepAtLeast: 2));
    }

    [Fact]
    public void FiveOfOneKindIsShortForABigPlanterThatKeepsTwo()
    {
        Assert.Equal(0, FarmPicks.Fertilizer(new[] { new FertilizerOption(15501, 8, 5) }, "CheapestFirst", 4, keepAtLeast: 2));
    }

    /// <summary>
    /// A player who sees only "not enough" thinks she can't find the fertilizer. The line says what the planter takes,
    /// what she keeps, and the most there is of one kind, so the player knows to add some or lower Keep at least.
    /// </summary>
    [Fact]
    public void ShortSaysWhatThePlanterTakesWhatSheKeepsAndWhatThereIs()
    {
        var why = FarmPicks.WhyNoFertilizer(new[] { new FertilizerOption(15501, 8, 5), new FertilizerOption(15502, 12, 3) }, 4, keepAtLeast: 2);

        Assert.Equal(string.Format(FarmTexts.FertilizerShortKeep.En, 4, 2, 5), why.En);
    }

    [Fact]
    public void ShortWithNothingKeptLeavesTheKeepOut()
    {
        var why = FarmPicks.WhyNoFertilizer(new[] { new FertilizerOption(15501, 8, 3) }, 4, keepAtLeast: 0);

        Assert.Equal(string.Format(FarmTexts.FertilizerShort.En, 4, 3), why.En);
    }

    /// <summary>Two kinds don't add up: the game puts only one kind in a planter.</summary>
    [Fact]
    public void ShortCountsOneKindAtATime()
    {
        var why = FarmPicks.WhyNoFertilizer(new[] { new FertilizerOption(15501, 8, 3), new FertilizerOption(15502, 12, 3) }, 4, keepAtLeast: 0);

        Assert.Equal(string.Format(FarmTexts.FertilizerShort.En, 4, 3), why.En);
    }

    [Fact]
    public void NoFertilizerAtAllAsksForSome()
    {
        var why = FarmPicks.WhyNoFertilizer(new[] { new FertilizerOption(15501, 8, 0) }, 4, keepAtLeast: 2);

        Assert.Equal(FarmTexts.NoFertilizer.En, why.En);
    }

    [Theory]
    [InlineData(true, true, true, false, true)]
    [InlineData(true, true, false, true, false)]
    [InlineData(false, true, true, false, false)]
    [InlineData(false, true, false, true, true)]
    [InlineData(false, false, true, true, false)]
    public void CompostTakesWhatTheSettingsSay(bool isSpoiled, bool isFreshCrop, bool useSpoiled, bool useFresh, bool goes)
    {
        Assert.Equal(goes, FarmPicks.IsForCompost(isSpoiled, isFreshCrop, useSpoiled, useFresh));
    }

    [Theory]
    [InlineData(1, 5, true, true)]
    [InlineData(1, 0, true, false)]
    [InlineData(1, 5, false, false)]
    [InlineData(10, 5, true, false)]
    [InlineData(11, 5, true, false)]
    [InlineData(16, 5, true, false)]
    public void OnlyFoodThatRotsCanGoInFresh(int category, int life, bool hasRotProduct, bool canSpoil)
    {
        Assert.Equal(canSpoil, FarmPicks.CanSpoil(category, life, hasRotProduct));
    }

    [Theory]
    [InlineData(true, false, false, 0, true)]
    [InlineData(false, false, false, 0, false)]
    [InlineData(true, true, false, 0, false)]
    [InlineData(true, false, true, 0, false)]
    [InlineData(true, false, false, 15501, false)]
    public void SheFertilizesAGrowingCropOnce(bool isGrowing, bool rejects, bool isFedDaily, int fertilizerId, bool wants)
    {
        Assert.Equal(wants, FarmPicks.WantsFertilizer(isGrowing, rejects, isFedDaily, fertilizerId));
    }

    /// <summary>Due with nothing she can do there makes her walk to the bin again and again.</summary>
    [Theory]
    [InlineData(true, false, false, true, true)]
    [InlineData(true, false, true, false, true)]
    [InlineData(true, false, true, true, false)]
    [InlineData(true, true, false, false, false)]
    [InlineData(false, false, false, false, false)]
    public void ABinIsStuckWhenTheFertilizerHasNowhereToGo(bool waitsForRoom, bool hasRoom, bool hasFood, bool binHasSpace, bool isStuck) =>
        Assert.Equal(isStuck, FarmPicks.IsBinStuck(waitsForRoom, hasRoom, hasFood, binHasSpace));
}
