using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit;

namespace Companionship.Core;

/// <summary>A recipe as the game lists it: its id, what it makes, and one material entry per unit it uses.</summary>
public sealed record CraftRecipe(int Id, int ProductId, IReadOnlyList<int> Materials);

/// <summary>What one craft needs and which recipe she makes.</summary>
public static class CraftPicks
{
    /// <summary>The materials as item and count. A recipe lists an item once for each unit it uses.</summary>
    public static IReadOnlyDictionary<int, int> Needs(IEnumerable<int> materials) =>
        materials.Where(id => id > 0).GroupBy(id => id).ToDictionary(group => group.Key, group => group.Count());

    /// <summary>True when tagged storage has every material in the amount the recipe uses.</summary>
    public static bool HasAll(IReadOnlyDictionary<int, int> needs, Func<int, int> have) =>
        needs.Count > 0 && needs.All(need => have(need.Key) >= need.Value);

    /// <summary>
    /// The recipe she uses for an item: the first one, by recipe id, that makes it and that storage has the materials
    /// for. Null when none can be made now.
    /// </summary>
    public static CraftRecipe? Recipe(IEnumerable<CraftRecipe> recipes, int productId, Func<int, int> have) =>
        recipes.Where(recipe => recipe.ProductId == productId)
            .OrderBy(recipe => recipe.Id)
            .FirstOrDefault(recipe => HasAll(Needs(recipe.Materials), have));

    /// <summary>
    /// Who is too tired for a craft. The stamina is charged to her, but the game checks the player's before it starts
    /// the bench, so both need the craft's cost.
    /// </summary>
    public static CraftTired Tired(float her, float player, float required)
    {
        if (required <= 0) return CraftTired.None;

        if (her < required) return CraftTired.Her;

        return player < required ? CraftTired.You : CraftTired.None;
    }

    /// <summary>How many of the item one craft makes. The recipe lists a product once for each unit, so it is at least 1.</summary>
    public static int Makes(IEnumerable<int> products, int productId) => Math.Max(1, products.Count(id => id == productId));

    /// <summary>The low items she should start a craft for: the ones none of her benches is making now.</summary>
    public static IReadOnlyList<ItemCount> ToMake(IReadOnlyList<ItemCount> low, IReadOnlyCollection<int> making) =>
        low.Where(item => !making.Contains(item.Id)).ToList();
}

/// <summary>Who is too tired to start a craft.</summary>
public enum CraftTired
{
    None,
    Her,
    You,
}
