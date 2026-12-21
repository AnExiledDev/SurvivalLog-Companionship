using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>
/// The Housework and Kitchen rows about one thing read as one ("Food for 1 day."), and each number lands in its place.
/// If the numbers swap, "4 of 2 rats" looks like a full cage while she still has room to add rats.
/// </summary>
public class CountLinesTests
{
    [Theory]
    [InlineData(1, "1 thing in the bags has a storage.")]
    [InlineData(4, "4 things in the bags have a storage.")]
    public void Bags_read_as_one_thing_or_many(int count, string says) =>
        Assert.Equal(says, HouseTexts.BagsToPutAway.Say(false, count));

    /// <summary>The days are rounded to one decimal before the line is picked, so 0.96 shows as "1 day".</summary>
    [Theory]
    [InlineData(1.0, "Food for 1 day.")]
    [InlineData(0.96, "Food for 1 day.")]
    [InlineData(1.5, "Food for 1.5 days.")]
    [InlineData(3.0, "Food for 3 days.")]
    public void Cage_food_reads_in_days_with_one_decimal(double days, string says) =>
        Assert.Equal(says, HouseTexts.CageFine.SayAmount(false, days, 1));

    [Theory]
    [InlineData(1.0, "Only 1 hour of fuel left.")]
    [InlineData(0.5, "Only 0.5 hours of fuel left.")]
    public void Fuel_reads_in_hours_with_one_decimal(double hours, string says) =>
        Assert.Equal(says, HouseTexts.FuelLow.SayAmount(false, hours, 1));

    [Fact]
    public void A_cage_says_how_many_rats_it_has_then_how_many_it_holds()
    {
        Assert.Equal("0 of 1 rat. She adds more from storage.", HouseTexts.CageHasRoom.Say(false, 1, 0));
        Assert.Equal("2 of 4 rats. She adds more from storage.", HouseTexts.CageHasRoom.Say(false, 4, 2));
        Assert.Equal("老鼠 2/4 只，她会从储物柜里补。", HouseTexts.CageHasRoom.Say(true, 4, 2));
    }

    [Fact]
    public void Dishes_say_how_many_there_are_then_how_many_she_keeps()
    {
        Assert.Equal("Storage tagged Dishes has 0 of 1 dish.", KitchenTexts.DishesLow.Say(false, 1, 0, "Dishes"));
        Assert.Equal("Storage tagged Dishes has 1 of 3 dishes.", KitchenTexts.DishesLow.Say(false, 3, 1, "Dishes"));
        Assert.Equal("贴着「菜」标签的储物家具里有 1/3 份菜。", KitchenTexts.DishesLow.Say(true, 3, 1, "菜"));
    }

    [Theory]
    [InlineData(1, "1 hour left.")]
    [InlineData(5, "5 hours left.")]
    public void A_brewing_barrel_reads_in_hours(int hours, string says) =>
        Assert.Equal(says, KitchenTexts.BarrelBrewing.Say(false, hours));
}
