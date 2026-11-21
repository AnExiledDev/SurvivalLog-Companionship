using System.Collections.Generic;
using System.Linq;

namespace Companionship.Core;

/// <summary>
/// One stack of food in a home storage she might eat. Tags are the storage's tags. Satiety is what one gives
/// (Config_Item ValueDisplay1). Worth is its trade value. DaysLeft is double.MaxValue for food that never spoils.
/// IsDish is true for a cooked dish, the kind she leaves some of for you.
/// </summary>
public sealed record EatFood(long InstanceId, int ItemId, string Name, string Icon, long OwnerId, string Storage, IReadOnlyList<int> Tags, int Satiety, int Worth, double DaysLeft, bool IsDish);

/// <summary>
/// What she eats, from the [Eating] settings. She eats when her Satiety is under Below. She takes food only from
/// storage with one of the Tags, never a food on the Never list, never spoiled food, and never a dish that would leave
/// fewer than LeaveDishes dishes in storage. Order says which food goes first.
/// </summary>
public static class FoodPick
{
    public const string CheapestFirst = "CheapestFirst";
    public const string SpoilsSoonestFirst = "SpoilsSoonestFirst";
    public const string MostFillingFirst = "MostFillingFirst";

    public static bool IsHungry(int satiety, ISettings settings) => satiety < settings.Number(Settings.EatBelow);

    /// <summary>The food she eats next, or null when there is nothing she may eat. DishesInStorage counts every dish in home storage.</summary>
    public static EatFood? Pick(IReadOnlyList<EatFood> food, int dishesInStorage, ISettings settings)
    {
        var tags = settings.Ids(Settings.EatTags);
        var never = settings.Ids(Settings.EatNever);
        var canEatDish = dishesInStorage - 1 >= settings.Number(Settings.EatLeaveDishes);
        var allowed = food.Where(stack =>
            stack.Satiety > 0
            && stack.DaysLeft > 0
            && stack.Tags.Any(tags.Contains)
            && !never.Contains(stack.ItemId)
            && (!stack.IsDish || canEatDish));

        return Order(allowed, settings.Choice(Settings.EatOrder)).FirstOrDefault();
    }

    public static MealView ViewOf(EatFood food) => new(food.Name, food.Icon, food.Storage, food.Satiety, food.Worth);

    private static IEnumerable<EatFood> Order(IEnumerable<EatFood> food, string order) => order switch
    {
        SpoilsSoonestFirst => food.OrderBy(stack => stack.DaysLeft).ThenBy(stack => stack.Worth).ThenBy(stack => stack.InstanceId),
        MostFillingFirst => food.OrderByDescending(stack => stack.Satiety).ThenBy(stack => stack.Worth).ThenBy(stack => stack.InstanceId),
        _ => food.OrderBy(stack => stack.Worth).ThenByDescending(stack => stack.Satiety).ThenBy(stack => stack.InstanceId),
    };
}
