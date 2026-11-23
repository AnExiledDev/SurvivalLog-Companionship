using System.Collections.Generic;
using System.Linq;

namespace Companionship.Core;

/// <summary>
/// One stack of food in a home storage she might eat. Tags are the storage's tags. Satiety is what one gives
/// (Config_Item ValueDisplay1). Worth is its trade value. DaysLeft is double.MaxValue for food that never spoils.
/// IsDish is true for a cooked dish, the kind she leaves some of for you. Count is how many the stack holds.
/// </summary>
public sealed record EatFood(long InstanceId, int ItemId, string Name, string Icon, long OwnerId, string Storage, IReadOnlyList<int> Tags, int Satiety, int Worth, double DaysLeft, bool IsDish)
{
    public int Count { get; init; } = 1;
}

/// <summary>
/// What she eats, from the [Eating] settings. She eats when her Satiety is under Below. She takes food only from
/// storage with one of the Tags, never a food on the Never list, never spoiled food, and never a dish that would leave
/// fewer than LeaveDishes dishes in that storage. A cooked dish always goes before anything else, since that is what
/// the cooking is for; Order says which goes first among the dishes, then among the rest.
/// </summary>
public static class FoodPick
{
    public const string CheapestFirst = "CheapestFirst";
    public const string SpoilsSoonestFirst = "SpoilsSoonestFirst";
    public const string MostFillingFirst = "MostFillingFirst";

    public static bool IsHungry(int satiety, ISettings settings) => satiety < settings.Number(Settings.EatBelow);

    /// <summary>The food she eats next, or null when there is nothing she may eat.</summary>
    public static EatFood? Pick(IReadOnlyList<EatFood> food, ISettings settings)
    {
        var tags = settings.Ids(Settings.EatTags);
        var never = settings.Ids(Settings.EatNever);
        var mayTake = food.Where(stack => stack.DaysLeft > 0 && stack.Tags.Any(tags.Contains)).ToList();
        // The dishes she leaves for you are counted where she could take them from, so a dish in Ready-to-Eat counts too.
        var dishes = mayTake.Where(stack => stack.IsDish).Sum(stack => stack.Count);
        var canEatDish = dishes - 1 >= settings.Number(Settings.EatLeaveDishes);
        var allowed = mayTake.Where(stack =>
            stack.Satiety > 0
            && !never.Contains(stack.ItemId)
            && (!stack.IsDish || canEatDish));

        return Order(allowed, settings.Choice(Settings.EatOrder)).FirstOrDefault();
    }

    public static MealView ViewOf(EatFood food) => new(food.Name, food.Icon, food.Storage, food.Satiety, food.Worth);

    private static IEnumerable<EatFood> Order(IEnumerable<EatFood> food, string order)
    {
        var dishesFirst = food.OrderByDescending(stack => stack.IsDish);

        return order switch
        {
            SpoilsSoonestFirst => dishesFirst.ThenBy(stack => stack.DaysLeft).ThenBy(stack => stack.Worth).ThenBy(stack => stack.InstanceId),
            MostFillingFirst => dishesFirst.ThenByDescending(stack => stack.Satiety).ThenBy(stack => stack.Worth).ThenBy(stack => stack.InstanceId),
            _ => dishesFirst.ThenBy(stack => stack.Worth).ThenByDescending(stack => stack.Satiety).ThenBy(stack => stack.InstanceId),
        };
    }
}
