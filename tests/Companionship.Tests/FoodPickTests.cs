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

    private static EatFood? Pick(TestSettings settings, int dishes, params EatFood[] food) => FoodPick.Pick(food, dishes, settings);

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

        Assert.Equal(Biscuit, Pick(settings, 0, Canned, Jerky, Biscuit));
    }

    [Fact]
    public void Spoils_soonest_first_takes_the_food_that_spoils_first()
    {
        var settings = new TestSettings().With(Settings.EatOrder, FoodPick.SpoilsSoonestFirst);

        Assert.Equal(Jerky, Pick(settings, 0, Canned, Biscuit, Jerky));
    }

    [Fact]
    public void Most_filling_first_takes_the_most_satiety()
    {
        var settings = new TestSettings().With(Settings.EatOrder, FoodPick.MostFillingFirst);

        Assert.Equal(Canned, Pick(settings, 0, Biscuit, Jerky, Canned));
    }

    [Fact]
    public void She_eats_only_from_storage_with_one_of_the_tags()
    {
        var settings = new TestSettings().With(Settings.EatTags, "1027");
        var snack = Food(4, 4, 15, 900, tag: 1027);

        Assert.Equal(snack, Pick(settings, 0, Biscuit, snack));
        Assert.Null(Pick(settings, 0, Biscuit));
    }

    [Fact]
    public void She_never_eats_a_food_on_the_never_list()
    {
        var settings = new TestSettings().With(Settings.EatNever, "1");

        Assert.Equal(Jerky, Pick(settings, 0, Biscuit, Jerky));
    }

    [Fact]
    public void She_never_eats_spoiled_food_or_food_that_gives_no_satiety()
    {
        var spoiled = Food(5, 5, 30, 1, daysLeft: 0);
        var water = Food(6, 6, 0, 1);

        Assert.Equal(Jerky, Pick(new TestSettings(), 0, spoiled, water, Jerky));
    }

    [Fact]
    public void She_leaves_you_the_dishes_the_setting_asks_for()
    {
        var settings = new TestSettings().With(Settings.EatLeaveDishes, 2).With(Settings.EatTags, "1002");
        var dish = Food(7, 7, 60, 50, tag: Dishes, isDish: true);

        Assert.Null(Pick(settings, 2, dish));
        Assert.Equal(dish, Pick(settings, 3, dish));
    }

    [Fact]
    public void With_leave_dishes_at_zero_she_may_eat_the_last_dish()
    {
        var settings = new TestSettings().With(Settings.EatLeaveDishes, 0).With(Settings.EatTags, "1002");
        var dish = Food(7, 7, 60, 50, tag: Dishes, isDish: true);

        Assert.Equal(dish, Pick(settings, 1, dish));
    }

    [Fact]
    public void The_meal_card_shows_the_food_and_where_it_is()
    {
        Assert.Equal(new MealView("Food 2", "food.png", "Pantry", 25, 300), FoodPick.ViewOf(Jerky));
    }
}
