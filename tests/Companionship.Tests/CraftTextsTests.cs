using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>
/// The Craft row says how short storage is. If the numbers swap places, "Storage has 5. You want 1." tells you the
/// opposite of what she is about to do.
/// </summary>
public class CraftTextsTests
{
    [Fact]
    public void LowSaysHaveThenWant()
    {
        Assert.Equal("Storage and the shopping bags have 1. You want 4.", CraftTexts.Low.Say(false, 1, 4));
        Assert.Equal("储物家具和购物袋里共有 1 个，你想要 4 个。", CraftTexts.Low.Say(true, 1, 4));
    }

    /// <summary>A wrong reason sends you to learn a recipe you already know when it is your level that is short.</summary>
    [Theory]
    [InlineData(1, "Your crafting level is too low for this recipe.")]
    [InlineData(2, "You haven't learned the recipe yet.")]
    [InlineData(3, "The game doesn't let her do this yet.")]
    public void ALockedRecipeSaysWhy(int reason, string why)
    {
        Assert.Equal(why, CraftTexts.ForLock(reason).Pick(false));
    }

    [Fact]
    public void WhatNamesTheItemAndHowMany()
    {
        Assert.Equal("Craft: Repair Parts x2", CraftTexts.What.Say(false, "Repair Parts", 2));
    }
}
