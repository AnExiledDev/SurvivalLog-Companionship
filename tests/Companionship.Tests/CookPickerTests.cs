using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

public class CookPickerTests
{
    private static readonly CookIngredient Corn = new(10, "Corn", "corn.png", 5);
    private static readonly CookIngredient Egg = new(11, "Egg", "egg.png", 8);
    private static readonly CookIngredient Steak = new(12, "Steak", "steak.png", 40);
    private static readonly CookIngredient Salt = new(13, "Salt", "salt.png", 2);

    private static readonly CookRecipe CornSoup = new(1, new[] { Corn, Corn }, new CookDish(101, "Corn Soup", "soup.png", 30, 0, 5, 0), 1, 600);
    private static readonly CookRecipe Omelet = new(2, new[] { Egg, Salt }, new CookDish(102, "Omelet", "omelet.png", 30, 10, 0, 0), 1, 900);
    private static readonly CookRecipe SteakDinner = new(3, new[] { Steak, Salt }, new CookDish(103, "Steak Dinner", "steak.png", 60, 20, 10, 5), 3, 1200);
    private static readonly CookRecipe EggSoup = new(4, new[] { Egg, Corn }, new CookDish(104, "Egg Soup", "eggsoup.png", 45, 0, 0, 0), 1, 600);

    private static readonly CookStove Stove = new(500, "Gas Stove", Array.Empty<int>(), true, 1);

    private static FoodStack Stack(long id, CookIngredient item, int count = 1, double daysLeft = 5, string storage = "Fridge") =>
        new(id, item.Id, item.Name, item.Icon, count, 900, storage, daysLeft, item.Worth);

    private static CookKitchen Kitchen(IReadOnlyList<FoodStack> food, int level = 5, IReadOnlyList<CookStove>? stoves = null, params CookRecipe[] recipes) =>
        new(recipes.Length == 0 ? new[] { CornSoup, Omelet, SteakDinner, EggSoup } : recipes, food, stoves ?? new[] { Stove }, level);

    [Fact]
    public void Best_takes_the_dish_that_gives_the_most_of_the_stat()
    {
        var kitchen = Kitchen(new[] { Stack(1, Corn, 3), Stack(2, Egg), Stack(3, Salt), Stack(4, Steak) });

        Assert.Equal(SteakDinner, CookPicker.Best(CookStat.Satiety, kitchen, false)!.Recipe);
        Assert.Equal(SteakDinner, CookPicker.Best(CookStat.Stamina, kitchen, false)!.Recipe);
    }

    [Fact]
    public void A_tie_goes_to_the_cheaper_ingredients()
    {
        // Both give 30 Satiety. The omelet costs 10 (egg 8, salt 2) and the corn mash 7 (corn 5, salt 2).
        var cheap = new CookRecipe(5, new[] { Corn, Salt }, new CookDish(105, "Corn Mash", "mash.png", 30, 0, 0, 0), 1, 600);
        var kitchen = Kitchen(new[] { Stack(1, Corn, 3), Stack(2, Egg), Stack(3, Salt) }, 5, null, Omelet, cheap);

        Assert.Equal(cheap, CookPicker.Best(CookStat.Satiety, kitchen, false)!.Recipe);
    }

    [Fact]
    public void A_recipe_above_the_cooking_level_is_left_out()
    {
        var kitchen = Kitchen(new[] { Stack(1, Corn, 3), Stack(2, Egg), Stack(3, Salt), Stack(4, Steak) }, level: 2);

        Assert.Equal(EggSoup, CookPicker.Best(CookStat.Satiety, kitchen, false)!.Recipe);
    }

    [Fact]
    public void A_recipe_needs_every_ingredient_in_storage()
    {
        // Corn Soup takes two corn and there is one.
        var kitchen = Kitchen(new[] { Stack(1, Corn) }, 5, null, CornSoup);

        Assert.Null(CookPicker.Best(CookStat.Satiety, kitchen, false));
    }

    [Fact]
    public void Two_stacks_of_one_item_make_up_a_recipe()
    {
        var kitchen = Kitchen(new[] { Stack(1, Corn), Stack(2, Corn) }, 5, null, CornSoup);
        var best = CookPicker.Best(CookStat.Satiety, kitchen, false)!;

        Assert.Equal(new long[] { 1, 2 }, best.Uses.Select(stack => stack.InstanceId));
    }

    [Fact]
    public void A_dish_that_gives_nothing_for_the_stat_is_never_picked()
    {
        var kitchen = Kitchen(new[] { Stack(1, Corn, 3) }, 5, null, CornSoup);

        Assert.Null(CookPicker.Best(CookStat.Stamina, kitchen, false));
    }

    [Fact]
    public void Best_needs_a_ready_stove_that_allows_the_recipe()
    {
        var food = new[] { Stack(1, Corn, 3) };
        var busy = Stove with { IsReady = false };
        var onlyOmelet = new CookStove(501, "Grill", new[] { Omelet.Id }, true, 1);

        Assert.Null(CookPicker.Best(CookStat.Satiety, Kitchen(food, 5, new[] { busy }, CornSoup), false));
        Assert.Null(CookPicker.Best(CookStat.Satiety, Kitchen(food, 5, new[] { onlyOmelet }, CornSoup), false));
        Assert.Equal(502, CookPicker.Best(CookStat.Satiety, Kitchen(food, 5, new[] { busy, onlyOmelet with { Id = 502, Allowed = Array.Empty<int>() } }, CornSoup), false)!.Stove.Id);
    }

    [Fact]
    public void A_recipe_with_more_ingredients_than_the_pot_takes_is_skipped()
    {
        var kitchen = Kitchen(new[] { Stack(1, Corn, 3) }, 5, new[] { Stove with { MaxFood = 1 } }, CornSoup);

        Assert.Null(CookPicker.Best(CookStat.Satiety, kitchen, false));
        Assert.NotNull(CookPicker.Best(CookStat.Satiety, Kitchen(new[] { Stack(1, Corn, 3) }, 5, new[] { Stove with { MaxFood = 2 } }, CornSoup), false));
    }

    [Fact]
    public void Spoils_soonest_first_takes_the_stack_that_spoils_first()
    {
        var food = new[] { Stack(1, Corn, 1, daysLeft: 9), Stack(2, Corn, 1, daysLeft: 1), Stack(3, Corn, 1, daysLeft: 4) };
        var kitchen = Kitchen(food, 5, null, CornSoup);

        Assert.Equal(new long[] { 2, 3 }, CookPicker.Best(CookStat.Satiety, kitchen, true)!.Uses.Select(stack => stack.InstanceId));
        Assert.Equal(new long[] { 1, 2 }, CookPicker.Best(CookStat.Satiety, kitchen, false)!.Uses.Select(stack => stack.InstanceId));
    }

    [Fact]
    public void A_stack_with_uses_gives_one_use_per_ingredient()
    {
        var kitchen = Kitchen(new[] { Stack(1, Corn, 2) }, 5, null, CornSoup);

        Assert.Equal(new long[] { 1, 1 }, CookPicker.Best(CookStat.Satiety, kitchen, false)!.Uses.Select(stack => stack.InstanceId));
    }

    [Fact]
    public void Options_gives_one_card_per_stat_with_its_parts_and_other_gains()
    {
        var kitchen = Kitchen(new[] { Stack(1, Corn, 3, storage: "Pantry"), Stack(2, Egg), Stack(3, Salt), Stack(4, Steak) });
        var options = CookPicker.Options(kitchen, false);

        Assert.Equal(new[] { "Satiety", "Stamina", "Morale", "Life" }, options.Select(option => option.Stat));

        var satiety = options[0];

        Assert.Equal("Steak Dinner", satiety.Dish);
        Assert.Equal(60, satiety.Gain);
        Assert.Equal(20, satiety.Minutes);
        Assert.Equal("Gas Stove", satiety.Station);
        Assert.Equal(new[] { ("Life", 5), ("Morale", 10), ("Stamina", 20) }, satiety.Others.OrderBy(gain => gain.Key).Select(gain => (gain.Key, gain.Value)));
        Assert.Equal(new[] { "Steak", "Salt" }, satiety.Parts.Select(part => part.Name));
    }

    [Fact]
    public void A_card_groups_an_item_used_twice_and_names_its_storage()
    {
        var kitchen = Kitchen(new[] { Stack(1, Corn, 3, storage: "Pantry") }, 5, null, CornSoup);
        var part = Assert.Single(CookPicker.Options(kitchen, false)[0].Parts);

        Assert.Equal(new CookPart("Corn", "corn.png", 2, "Pantry"), part);
    }

    [Fact]
    public void A_card_with_nothing_to_cook_has_no_dish()
    {
        var option = CookPicker.Options(Kitchen(Array.Empty<FoodStack>()), false)[0];

        Assert.Equal("", option.Dish);
        Assert.Equal(0, option.Gain);
    }

    [Fact]
    public void The_near_dish_is_a_better_one_short_of_a_single_ingredient()
    {
        // Egg and corn are there: Egg Soup gives 45. Steak Dinner gives 60 and only the steak is missing.
        var kitchen = Kitchen(new[] { Stack(1, Corn), Stack(2, Egg), Stack(3, Salt) });
        var satiety = CookPicker.Options(kitchen, false)[0];

        Assert.Equal("Egg Soup", satiety.Dish);
        Assert.Equal("Steak Dinner", satiety.NearDish);
        Assert.Equal(60, satiety.NearGain);
        Assert.Equal("Steak", satiety.NearNeeds);
        Assert.Equal(1, satiety.NearCount);
    }

    [Fact]
    public void A_dish_short_of_two_kinds_of_ingredient_is_not_near()
    {
        var kitchen = Kitchen(new[] { Stack(1, Corn, 2) });
        var satiety = CookPicker.Options(kitchen, false)[0];

        Assert.Equal("Corn Soup", satiety.Dish);
        Assert.Equal("Egg Soup", satiety.NearDish);
        Assert.NotEqual("Steak Dinner", satiety.NearDish);
    }

    [Fact]
    public void A_card_still_names_a_stove_while_every_stove_is_busy()
    {
        var kitchen = Kitchen(new[] { Stack(1, Corn, 2) }, 5, new[] { Stove with { IsReady = false } }, CornSoup);

        Assert.Equal("Gas Stove", CookPicker.Options(kitchen, false)[0].Station);
    }

    [Fact]
    public void Minutes_divides_by_the_stove_speed_and_rounds_up()
    {
        Assert.Equal(10, CookPicker.Minutes(CornSoup, Stove));
        Assert.Equal(7, CookPicker.Minutes(CornSoup, Stove with { SpeedRate = 1.5 }));
    }

    [Fact]
    public void The_meal_card_shows_the_dish_a_ready_stove_can_cook()
    {
        // The better dish needs the big stove, and that one has no fuel.
        var bigOnly = new CookStove(500, "Big Stove", new[] { SteakDinner.Id }, false, 1);
        var small = new CookStove(501, "Small Stove", new[] { CornSoup.Id }, true, 1);
        var kitchen = Kitchen(new[] { Stack(1, Corn, 3), Stack(3, Salt), Stack(4, Steak) }, 5, new[] { bigOnly, small }, CornSoup, SteakDinner);

        Assert.Equal("Corn Soup", CookPicker.Options(kitchen, false)[0].Dish);
    }
}
