using Companionship.Core;
using ExiledToolkit;
using Xunit;

namespace Companionship.Tests;

/// <summary>
/// Craft takes its materials from tagged storage before the bench starts. Counting them wrong starts a craft the game
/// then refuses, with your materials already moved onto the bench.
/// </summary>
public class CraftPicksTests
{
    [Fact]
    public void ARepeatedMaterialCountsOncePerUnit()
    {
        var needs = CraftPicks.Needs(new[] { 20001, 20003, 20001 });

        Assert.Equal(2, needs[20001]);
        Assert.Equal(1, needs[20003]);
    }

    [Fact]
    public void HasAllNeedsEveryAmount()
    {
        var needs = CraftPicks.Needs(new[] { 20001, 20001, 20003 });

        Assert.True(CraftPicks.HasAll(needs, id => 2));
        Assert.False(CraftPicks.HasAll(needs, id => id == 20001 ? 1 : 5));
    }

    [Fact]
    public void ARecipeWithNoMaterialsIsNeverMade()
    {
        Assert.False(CraftPicks.HasAll(CraftPicks.Needs(Array.Empty<int>()), id => 99));
    }

    [Fact]
    public void RecipePicksTheFirstOneStorageCanMake()
    {
        var recipes = new[]
        {
            new CraftRecipe(130, 20302, new[] { 20009 }),
            new CraftRecipe(102, 20302, new[] { 20001, 20002 }),
            new CraftRecipe(121, 20330, new[] { 20001 }),
        };

        Assert.Equal(102, CraftPicks.Recipe(recipes, 20302, id => id == 20009 ? 0 : 1)?.Id);
        Assert.Equal(130, CraftPicks.Recipe(recipes, 20302, id => id == 20002 ? 0 : 1)?.Id);
        Assert.Null(CraftPicks.Recipe(recipes, 2400, id => 9));
    }

    [Theory]
    [InlineData(30f, 30f, 20f, CraftTired.None)]
    [InlineData(10f, 30f, 20f, CraftTired.Her)]
    [InlineData(10f, 10f, 20f, CraftTired.Her)]
    [InlineData(30f, 10f, 20f, CraftTired.You)]
    [InlineData(0f, 0f, 0f, CraftTired.None)]
    public void BothNeedTheStaminaAndHersIsSaidFirst(float her, float player, float required, CraftTired tired)
    {
        Assert.Equal(tired, CraftPicks.Tired(her, player, required));
    }

    [Fact]
    public void MakesCountsTheProductOncePerUnit()
    {
        Assert.Equal(2, CraftPicks.Makes(new[] { 20302, 20302, 15501 }, 20302));
        Assert.Equal(1, CraftPicks.Makes(new[] { 20330 }, 20330));
        Assert.Equal(1, CraftPicks.Makes(Array.Empty<int>(), 20330));
    }

    [Fact]
    public void AnItemABenchIsMakingIsNotStartedAgain()
    {
        var low = new[] { new ItemCount(20302, 2), new ItemCount(20330, 1) };

        var toMake = CraftPicks.ToMake(low, new HashSet<int> { 20302 });

        Assert.Equal(new[] { new ItemCount(20330, 1) }, toMake);
    }
}
