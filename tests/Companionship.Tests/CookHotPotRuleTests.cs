using System.Linq;
using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

public class CookHotPotRuleTests
{
    private static FoodStack Stack(long id, int count, double daysLeft) => new(id, (int)id, $"Food {id}", "food.png", count, 900, "Pantry", daysLeft, 10);

    [Fact]
    public void She_fills_the_pot_no_further_than_it_takes()
    {
        var picked = CookHotPotRule.PickFood(new[] { Stack(1, 3, 5), Stack(2, 4, 5) }, 5, false);

        Assert.Equal(5, picked.Count);
        Assert.Equal(new long[] { 1, 1, 1, 2, 2 }, picked.Select(stack => stack.InstanceId));
    }

    [Fact]
    public void Spoils_soonest_first_takes_the_food_that_spoils_first()
    {
        var picked = CookHotPotRule.PickFood(new[] { Stack(1, 3, 9), Stack(2, 3, 2) }, 4, true);

        Assert.Equal(new long[] { 2, 2, 2, 1 }, picked.Select(stack => stack.InstanceId));
    }

    [Fact]
    public void Without_it_she_keeps_storage_order()
    {
        var picked = CookHotPotRule.PickFood(new[] { Stack(1, 3, 9), Stack(2, 3, 2) }, 4, false);

        Assert.Equal(new long[] { 1, 1, 1, 2 }, picked.Select(stack => stack.InstanceId));
    }
}
