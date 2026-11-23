using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

public class FoodPickTests
{
    private const int ReadyToEat = 1020;
    private const int Dishes = 1002;

    private static EatFood Food(long id, int itemId, int satiety, int worth, double daysLeft = 5, int tag = ReadyToEat, bool isDish = false) =>
        new(id, itemId, $"Food {itemId}", "food.png", 900, "Pantry", new[] { tag }, satiety, worth, daysLeft, isDish);

    private static readonly EatFood Biscuit = Food(1, 1, 10, 100, daysLeft: 20);
    private static readonly EatFood Jerky = Food(2, 2, 25, 300, daysLeft: 2);
    private static readonly EatFood Canned = Food(3, 3, 40, 500, daysLeft: double.MaxValue);
    private static readonly EatFood Marshmallow = Food(9, 9, 20, 10, daysLeft: 3, tag: 1027);

    private static EatFood Dish(long id, int count, int satiety = 60, int worth = 50, double daysLeft = 5, int tag = Dishes) =>
        Food(id, (int)id, satiety, worth, daysLeft, tag, isDish: true) with { Count = count };

    private static EatFood? Pick(TestSettings settings, params EatFood[] food) => FoodPick.Pick(food, settings);

    [Fact]
    public void She_is_hungry_only_under_the_setting()
    {
        var settings = new TestSettings().With(Settings.EatBelow, 40);

        Assert.True(FoodPick.IsHungry(39, settings));
        Assert.False(FoodPick.IsHungry(40, settings));
    }

    [Fact]
    public void Cheapest_first_takes_the_lowest_trade_value()
    {
        var settings = new TestSettings().With(Settings.EatOrder, FoodPick.CheapestFirst);

        Assert.Equal(Biscuit, Pick(settings, Canned, Jerky, Biscuit));
    }

    [Fact]
    public void Spoils_soonest_first_takes_the_food_that_spoils_first()
    {
        var settings = new TestSettings().With(Settings.EatOrder, FoodPick.SpoilsSoonestFirst);

        Assert.Equal(Jerky, Pick(settings, Canned, Biscuit, Jerky));
    }

    [Fact]
    public void Most_filling_first_takes_the_most_satiety()
    {
        var settings = new TestSettings().With(Settings.EatOrder, FoodPick.MostFillingFirst);

        Assert.Equal(Canned, Pick(settings, Biscuit, Jerky, Canned));
    }

    [Fact]
    public void She_eats_only_from_storage_with_one_of_the_tags()
    {
        var settings = new TestSettings().With(Settings.EatTags, "1027");
        var snack = Food(4, 4, 15, 900, tag: 1027);

        Assert.Equal(snack, Pick(settings, Biscuit, snack));
        Assert.Null(Pick(settings, Biscuit));
    }

    [Fact]
    public void She_never_eats_a_food_on_the_never_list()
    {
        var settings = new TestSettings().With(Settings.EatNever, "1");

        Assert.Equal(Jerky, Pick(settings, Biscuit, Jerky));
    }

    [Fact]
    public void She_never_eats_spoiled_food_or_food_that_gives_no_satiety()
    {
        var spoiled = Food(5, 5, 30, 1, daysLeft: 0);
        var water = Food(6, 6, 0, 1);

        Assert.Equal(Jerky, Pick(new TestSettings(), spoiled, water, Jerky));
    }

    [Fact]
    public void She_leaves_you_the_dishes_the_setting_asks_for()
    {
        var settings = new TestSettings().With(Settings.EatLeaveDishes, 2).With(Settings.EatTags, "1002");

        Assert.Null(Pick(settings, Dish(7, count: 2)));
        Assert.Equal(7, Pick(settings, Dish(7, count: 3))?.InstanceId);
    }

    [Fact]
    public void With_leave_dishes_at_zero_she_may_eat_the_last_dish()
    {
        var settings = new TestSettings().With(Settings.EatLeaveDishes, 0).With(Settings.EatTags, "1002");

        Assert.Equal(7, Pick(settings, Dish(7, count: 1))?.InstanceId);
    }

    [Fact]
    public void Dishes_she_may_not_take_from_do_not_count_as_left_for_you()
    {
        // Two dishes she can reach and four in storage she can't: eating one would leave only one where she eats from.
        var settings = new TestSettings().With(Settings.EatLeaveDishes, 2).With(Settings.EatTags, "1002");
        var elsewhere = Dish(8, count: 4, tag: 1004);

        Assert.Null(Pick(settings, Dish(7, count: 2), elsewhere));
    }

    [Fact]
    public void Dishes_in_ready_to_eat_storage_count_as_dishes_left_for_you()
    {
        var settings = new TestSettings().With(Settings.EatLeaveDishes, 2);

        Assert.Equal(7, Pick(settings, Dish(7, count: 5, tag: ReadyToEat), Marshmallow)?.InstanceId);
    }

    public static IEnumerable<object[]> Orders => new[] { FoodPick.CheapestFirst, FoodPick.SpoilsSoonestFirst, FoodPick.MostFillingFirst }.Select(order => new object[] { order });

    // The bug: with the default settings she ate marshmallows from Snacks while cooked dishes sat in storage.
    [Fact]
    public void With_the_default_settings_she_eats_a_cooked_dish_before_a_snack()
    {
        var dish = Dish(7, count: 5);

        Assert.Equal(dish, Pick(new TestSettings(), Marshmallow, Biscuit, dish));
    }

    [Theory]
    [MemberData(nameof(Orders))]
    public void Every_order_puts_a_cooked_dish_first(string order)
    {
        var settings = new TestSettings().With(Settings.EatOrder, order).With(Settings.EatLeaveDishes, 0);
        // The dish loses to the snack on every other count: dearer, less filling and spoils later.
        var dish = Dish(7, count: 1, satiety: 5, worth: 900, daysLeft: 30);

        Assert.Equal(dish, Pick(settings, Marshmallow, dish));
    }

    [Fact]
    public void Order_still_picks_between_dishes()
    {
        var settings = new TestSettings().With(Settings.EatOrder, FoodPick.MostFillingFirst).With(Settings.EatLeaveDishes, 0);
        var stew = Dish(7, count: 1, satiety: 30);
        var feast = Dish(8, count: 1, satiety: 70);

        Assert.Equal(feast, Pick(settings, stew, feast));
    }

    [Fact]
    public void The_meal_card_shows_the_food_and_where_it_is()
    {
        Assert.Equal(new MealView("Food 2", "food.png", "Pantry", 25, 300), FoodPick.ViewOf(Jerky));
    }
}
