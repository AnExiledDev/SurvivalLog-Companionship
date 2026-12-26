using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

public class OwnDishTests
{
    private const long Stove = 4294976697;
    private const long Fridge = 900;
    private const int NeedsCold = 1006;
    private const int Dishes = 1002;

    // Egg Tart: Perfect, Good, Normal and Fail, as recipe 7514 makes them.
    private static readonly int[] EggTart = { 13068, 13069, 13070, 13071 };

    private static EatFood Stack(long id, int itemId, long ownerId, int tag = NeedsCold, double daysLeft = 3, int count = 1) =>
        new EatFood(id, itemId, "Egg Tart", "tart.png", ownerId, ownerId == Stove ? "Stove" : "Refrigerator", new[] { tag }, 60, 50, daysLeft, true) { Count = count };

    private static OwnDish CookedEggTart()
    {
        var own = new OwnDish();

        own.Cooked(Stove, EggTart);

        return own;
    }

    [Fact]
    public void She_eats_her_dish_after_Cooking_Hub_puts_it_in_a_storage_not_tagged_for_her_meals()
    {
        var own = CookedEggTart();
        var moved = Stack(1, 13068, Fridge, tag: NeedsCold);

        var look = own.Next(isStoveCooking: false, new[] { moved }, new TestSettings());

        Assert.Equal(OwnDishStep.Eat, look.Step);
        Assert.Equal(moved, look.Food);
        // The storage path would not have given it to her, which is why she used to cook again.
        Assert.Null(FoodPick.Pick(new[] { moved }, new TestSettings()));
    }

    [Fact]
    public void Her_own_dish_does_not_count_against_the_dishes_she_leaves_for_you()
    {
        var settings = new TestSettings().With(Settings.EatLeaveDishes, 2);
        var own = CookedEggTart();
        var moved = Stack(1, 13069, Fridge, tag: Dishes);

        var look = own.Next(isStoveCooking: false, new[] { moved }, settings);

        Assert.Equal(OwnDishStep.Eat, look.Step);
        Assert.Equal(moved, look.Food);
    }

    [Fact]
    public void She_eats_it_straight_from_the_stove_when_nothing_moved_it()
    {
        var own = CookedEggTart();
        var onStove = Stack(1, 13070, Stove);
        var older = Stack(2, 13070, Fridge, daysLeft: 1);

        var look = own.Next(isStoveCooking: false, new[] { older, onStove }, new TestSettings());

        Assert.Equal(onStove, look.Food);
    }

    [Fact]
    public void She_waits_while_her_stove_cooks_and_leaves_your_tarts_alone()
    {
        var own = CookedEggTart();
        var yours = Stack(2, 13068, Fridge);

        var look = own.Next(isStoveCooking: true, new[] { yours }, new TestSettings());

        Assert.Equal(OwnDishStep.Wait, look.Step);
        Assert.False(own.MayCook);
    }

    [Fact]
    public void Other_food_is_not_her_dish()
    {
        var own = CookedEggTart();
        var rice = Stack(3, 14001, Fridge);

        Assert.Equal(OwnDishStep.Gone, own.Next(isStoveCooking: false, new[] { rice }, new TestSettings()).Step);
    }

    [Fact]
    public void She_never_eats_her_dish_when_it_is_on_the_Never_list_and_she_does_not_cook_again()
    {
        var settings = new TestSettings().With(Settings.EatNever, "13068");
        var own = CookedEggTart();

        var look = own.Next(isStoveCooking: false, new[] { Stack(1, 13068, Fridge) }, settings);

        Assert.Equal(OwnDishStep.CantEat, look.Step);
        Assert.Contains("Never", look.Why);
        Assert.False(own.MayCook);
    }

    [Fact]
    public void A_spoiled_dish_is_not_eaten_and_she_does_not_cook_again()
    {
        var own = CookedEggTart();

        var look = own.Next(isStoveCooking: false, new[] { Stack(1, 13068, Fridge, daysLeft: 0) }, new TestSettings());

        Assert.Equal(OwnDishStep.CantEat, look.Step);
        Assert.Contains("spoiled", look.Why);
        Assert.False(own.MayCook);
    }

    [Fact]
    public void She_may_cook_only_once_more_when_her_dish_goes_missing()
    {
        var own = CookedEggTart();

        Assert.Equal(OwnDishStep.Gone, own.Next(isStoveCooking: false, Array.Empty<EatFood>(), new TestSettings()).Step);
        Assert.True(own.MayCook);

        own.Cooked(Stove, EggTart);

        Assert.Equal(OwnDishStep.Gone, own.Next(isStoveCooking: false, Array.Empty<EatFood>(), new TestSettings()).Step);
        Assert.False(own.MayCook);
        Assert.Equal(OwnDishStep.None, own.Next(isStoveCooking: false, Array.Empty<EatFood>(), new TestSettings()).Step);
    }

    [Fact]
    public void Eating_or_being_full_lets_her_cook_again()
    {
        var own = CookedEggTart();

        own.Next(isStoveCooking: false, Array.Empty<EatFood>(), new TestSettings());
        own.Cooked(Stove, EggTart);
        own.Reset();

        Assert.True(own.MayCook);
        Assert.Equal(0, own.Cooks);
        Assert.Equal(0, own.StoveId);
    }

    [Theory]
    [InlineData(100, false)]
    [InlineData(111.9, false)]
    [InlineData(112, true)]
    [InlineData(50, true)]
    public void A_dish_she_can_not_eat_stops_her_cooking_for_twelve_hours_and_not_for_good(double now, bool mayStartOver)
    {
        var own = new OwnDish();

        own.Cooked(Stove, EggTart, nowHours: 100);
        own.Next(isStoveCooking: false, new[] { Stack(1, 13068, Fridge, daysLeft: 0) }, new TestSettings());

        Assert.Equal(mayStartOver, own.MayStartOver(now));
    }

    [Fact]
    public void She_starts_over_twelve_hours_after_her_second_missing_dish()
    {
        var own = new OwnDish();

        foreach (var hour in new[] { 100, 105 })
        {
            own.Cooked(Stove, EggTart, hour);
            own.Next(isStoveCooking: false, Array.Empty<EatFood>(), new TestSettings());
        }

        Assert.False(own.MayStartOver(113));
        Assert.True(own.MayStartOver(117));
    }

    [Fact]
    public void She_does_not_cook_while_a_dish_of_hers_is_in_play()
    {
        var own = CookedEggTart();

        Assert.False(own.MayCook);
    }

    [Fact]
    public void She_does_not_cook_a_dish_that_might_turn_out_as_one_on_the_Never_list()
    {
        var settings = new TestSettings().With(Settings.EatNever, "2526,13071");

        Assert.False(OwnDish.MayCookDish(EggTart, settings));
        Assert.True(OwnDish.MayCookDish(EggTart, new TestSettings()));
    }
}
