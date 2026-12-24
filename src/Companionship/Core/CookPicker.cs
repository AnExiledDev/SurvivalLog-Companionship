using System;
using System.Collections.Generic;
using System.Linq;

namespace Companionship.Core;

/// <summary>A dish a recipe makes and what one serving gives (Config_Item ValueDisplay 1, 3, 2 and 4).</summary>
public sealed record CookDish(int Id, string Name, string Icon, int Satiety, int Stamina, int Morale, int Life)
{
    public int Gain(CookStat stat) => stat switch
    {
        CookStat.Satiety => Satiety,
        CookStat.Stamina => Stamina,
        CookStat.Morale => Morale,
        _ => Life,
    };
}

/// <summary>One ingredient of a recipe. Worth is the item's trade value.</summary>
public sealed record CookIngredient(int Id, string Name, string Icon, int Worth);

/// <summary>
/// An exact recipe (Config_CookingRecipe SpecificItems): one of each item in Items makes Dish. MinLevel is the
/// Cooking level it needs. Seconds is its CookTime before the stove's speed.
/// </summary>
public sealed record CookRecipe(int Id, IReadOnlyList<CookIngredient> Items, CookDish Dish, int MinLevel, int Seconds);

/// <summary>
/// One stack of food in tagged food storage. DaysLeft is double.MaxValue for food that never spoils. Worth is the
/// item's trade value, for one.
/// </summary>
public sealed record FoodStack(long InstanceId, int ItemId, string Name, string Icon, int Count, long OwnerId, string Storage, double DaysLeft, int Worth);

/// <summary>
/// One of her stoves. Allowed is its AllowedRecipes, empty for every recipe. IsReady: nothing in it, not cooking,
/// and it has power or fuel. SpeedRate divides the cook time. MaxFood is how many ingredients its pot takes; the game
/// skips a recipe with more.
/// </summary>
public sealed record CookStove(long Id, string Name, IReadOnlyCollection<int> Allowed, bool IsReady, double SpeedRate)
{
    public int MaxFood { get; init; } = int.MaxValue;

    public bool Allows(CookRecipe recipe) => (Allowed.Count == 0 || Allowed.Contains(recipe.Id)) && recipe.Items.Count <= MaxFood;
}

/// <summary>What she can cook with: the recipes she knows, the food in tagged food storage, her stoves and the Cooking level.</summary>
public sealed record CookKitchen(IReadOnlyList<CookRecipe> Recipes, IReadOnlyList<FoodStack> Food, IReadOnlyList<CookStove> Stoves, int Level);

/// <summary>The dish she would cook: the recipe, the stove and the stack she takes each ingredient from, in recipe order.</summary>
public sealed record CookChoice(CookRecipe Recipe, CookStove Stove, IReadOnlyList<FoodStack> Uses);

/// <summary>
/// Picks what she cooks. Cook a Meal, the Cooking job and her cooking for herself all use it, so the card shows the
/// dish she really makes. A recipe counts when the Cooking level reaches it and one of her stoves allows it. For each
/// stat the best dish is the one that gives the most of it with what is in storage, ties going to the cheaper
/// ingredients. The near dish is a better one she is short of a single ingredient for.
/// </summary>
public static class CookPicker
{
    public static readonly IReadOnlyList<CookStat> Stats = new[] { CookStat.Satiety, CookStat.Stamina, CookStat.Morale, CookStat.Life };

    /// <summary>The dish to cook now for this stat, on a ready stove, or null when there is none.</summary>
    public static CookChoice? Best(CookStat stat, CookKitchen kitchen, bool spoilsSoonestFirst)
    {
        var pantry = Pantry(kitchen.Food, spoilsSoonestFirst);

        foreach (var recipe in Ready(stat, kitchen, pantry))
        {
            if (kitchen.Stoves.FirstOrDefault(stove => stove.IsReady && stove.Allows(recipe)) is { } stove)
            {
                return new CookChoice(recipe, stove, Uses(recipe, pantry));
            }
        }

        return null;
    }

    /// <summary>
    /// One Cook a Meal card per stat. Its stove is a ready one that allows the dish, else the first that does, so the
    /// card still names a stove while every stove is busy.
    /// </summary>
    public static IReadOnlyList<CookOption> Options(CookKitchen kitchen, bool spoilsSoonestFirst)
    {
        var pantry = Pantry(kitchen.Food, spoilsSoonestFirst);
        var options = new List<CookOption>();

        foreach (var stat in Stats)
        {
            var ready = Ready(stat, kitchen, pantry).ToList();
            // Best cooks only on a stove with heat, so the card shows that dish. With no such stove it shows what she could cook.
            var best = ready.FirstOrDefault(recipe => kitchen.Stoves.Any(stove => stove.IsReady && stove.Allows(recipe))) ?? ready.FirstOrDefault();
            var near = Near(stat, kitchen, pantry, best?.Dish.Gain(stat) ?? 0);
            var option = best == null ? new CookOption(stat.ToString(), "", "", 0, "", 0) : Card(stat, best, kitchen, pantry);

            if (near != null) option = WithNear(option, stat, near, pantry);

            options.Add(option);
        }

        return options;
    }

    /// <summary>How many minutes a recipe takes on a stove, rounded up. The game's talent and dish-order changes aren't counted.</summary>
    public static int Minutes(CookRecipe recipe, CookStove stove)
    {
        var rate = stove.SpeedRate > 0 ? stove.SpeedRate : 1;

        return (int)Math.Ceiling(recipe.Seconds / rate / 60);
    }

    private static CookOption Card(CookStat stat, CookRecipe best, CookKitchen kitchen, IReadOnlyDictionary<int, List<FoodStack>> pantry)
    {
        var stove = kitchen.Stoves.FirstOrDefault(s => s.IsReady && s.Allows(best)) ?? kitchen.Stoves.First(s => s.Allows(best));
        var others = Stats.Where(other => other != stat && best.Dish.Gain(other) != 0).ToDictionary(other => other.ToString(), other => best.Dish.Gain(other));
        var parts = Needs(best).Select(need =>
        {
            var item = best.Items.First(i => i.Id == need.Key);

            return new CookPart(item.Name, item.Icon, need.Value, pantry[need.Key][0].Storage);
        }).ToList();

        return new CookOption(stat.ToString(), best.Dish.Name, best.Dish.Icon, Minutes(best, stove), stove.Name, best.Dish.Gain(stat))
        {
            Others = others,
            Parts = parts,
        };
    }

    private static CookOption WithNear(CookOption option, CookStat stat, CookRecipe near, IReadOnlyDictionary<int, List<FoodStack>> pantry)
    {
        var missing = Shortfall(near, pantry).First();

        return option with
        {
            NearDish = near.Dish.Name,
            NearGain = near.Dish.Gain(stat),
            NearNeeds = near.Items.First(item => item.Id == missing.ItemId).Name,
            NearCount = missing.Count,
        };
    }

    /// <summary>The recipes she can cook now with what is in storage, best first.</summary>
    private static IEnumerable<CookRecipe> Ready(CookStat stat, CookKitchen kitchen, IReadOnlyDictionary<int, List<FoodStack>> pantry) =>
        Cookable(kitchen)
            .Where(recipe => recipe.Dish.Gain(stat) > 0 && !Shortfall(recipe, pantry).Any())
            .OrderByDescending(recipe => recipe.Dish.Gain(stat))
            .ThenBy(Cost)
            .ThenBy(recipe => recipe.Id);

    private static CookRecipe? Near(CookStat stat, CookKitchen kitchen, IReadOnlyDictionary<int, List<FoodStack>> pantry, int bestGain) =>
        Cookable(kitchen)
            .Where(recipe => recipe.Dish.Gain(stat) > bestGain && Shortfall(recipe, pantry).Count() == 1)
            .OrderByDescending(recipe => recipe.Dish.Gain(stat))
            .ThenBy(Cost)
            .ThenBy(recipe => recipe.Id)
            .FirstOrDefault();

    private static IEnumerable<CookRecipe> Cookable(CookKitchen kitchen) =>
        kitchen.Recipes.Where(recipe => recipe.MinLevel <= kitchen.Level && recipe.Items.Count > 0 && kitchen.Stoves.Any(stove => stove.Allows(recipe)));

    /// <summary>Item id to how many of it the recipe takes.</summary>
    private static Dictionary<int, int> Needs(CookRecipe recipe)
    {
        var needs = new Dictionary<int, int>();

        foreach (var item in recipe.Items) needs[item.Id] = needs.TryGetValue(item.Id, out var n) ? n + 1 : 1;

        return needs;
    }

    private static IEnumerable<(int ItemId, int Count)> Shortfall(CookRecipe recipe, IReadOnlyDictionary<int, List<FoodStack>> pantry) =>
        Needs(recipe)
            .Select(need => (ItemId: need.Key, Count: need.Value - (pantry.TryGetValue(need.Key, out var stacks) ? stacks.Sum(s => s.Count) : 0)))
            .Where(missing => missing.Count > 0);

    /// <summary>What the ingredients are worth together.</summary>
    private static int Cost(CookRecipe recipe) => recipe.Items.Sum(item => item.Worth);

    /// <summary>The stack each ingredient comes from, in recipe order. A stack gives as many as it holds before the next one is used.</summary>
    private static IReadOnlyList<FoodStack> Uses(CookRecipe recipe, IReadOnlyDictionary<int, List<FoodStack>> pantry)
    {
        var taken = new Dictionary<long, int>();
        var uses = new List<FoodStack>();

        foreach (var item in recipe.Items)
        {
            var stack = pantry[item.Id].First(s => Taken(taken, s) < s.Count);

            taken[stack.InstanceId] = Taken(taken, stack) + 1;
            uses.Add(stack);
        }

        return uses;
    }

    private static int Taken(Dictionary<long, int> taken, FoodStack stack) => taken.TryGetValue(stack.InstanceId, out var n) ? n : 0;

    /// <summary>Item id to its stacks, in the order she takes from them: the one that spoils first, or storage order.</summary>
    private static IReadOnlyDictionary<int, List<FoodStack>> Pantry(IReadOnlyList<FoodStack> food, bool spoilsSoonestFirst)
    {
        var pantry = new Dictionary<int, List<FoodStack>>();

        foreach (var stack in food.Where(s => s.Count > 0))
        {
            if (!pantry.TryGetValue(stack.ItemId, out var stacks)) pantry[stack.ItemId] = stacks = new List<FoodStack>();

            stacks.Add(stack);
        }

        if (spoilsSoonestFirst)
        {
            foreach (var stacks in pantry.Values) stacks.Sort((a, b) => a.DaysLeft.CompareTo(b.DaysLeft));
        }

        return pantry;
    }
}
