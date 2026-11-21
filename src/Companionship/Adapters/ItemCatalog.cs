using System;
using System.Collections.Generic;
using System.Linq;
using Companionship.Core;
using ExiledToolkit.Game;
using ExiledToolkit.Web;
using GameCore.HotUpdate;

namespace Companionship.Adapters;

/// <summary>
/// The lists the + Add buttons open, read from the game's item tables with names in the game's language. Seeds are what
/// the game's plant panel lists (Category 10 with a Plant). Craftable is the first thing each workbench recipe makes.
/// Foods are Category 1, the codex's Food tab.
/// </summary>
internal static class ItemCatalog
{
    private const int FoodCategory = 1;
    private const int SeedCategory = 10;

    /// <summary>The list for a picker, sorted by name; empty while the tables aren't loaded.</summary>
    public static IReadOnlyList<PickItem> For(ItemPicker picker)
    {
        if (GameSingleton.Existing<ConfigManager>() is not { } config) return Array.Empty<PickItem>();

        var ids = picker switch
        {
            ItemPicker.Seeds => ItemIds(config, item => item.Category == SeedCategory && item.Plant > 0),
            ItemPicker.Foods => ItemIds(config, item => item.Category == FoodCategory),
            _ => CraftedIds(config),
        };
        var found = new List<PickItem>();

        foreach (var id in ids.Distinct())
        {
            if (Look(config, id) is { } item) found.Add(item);
        }

        return found.OrderBy(item => item.Name, StringComparer.CurrentCulture).ToList();
    }

    // The game's tables are Il2Cpp collections, which foreach can walk but LINQ can't.
    private static List<int> ItemIds(ConfigManager config, Func<Config_Item, bool> isWanted)
    {
        var ids = new List<int>();

        if (config._Config_Item_Dict is not { } items) return ids;

        foreach (var item in items.Values)
        {
            if (item != null && isWanted(item)) ids.Add(item.ID);
        }

        return ids;
    }

    private static List<int> CraftedIds(ConfigManager config)
    {
        var ids = new List<int>();

        if (config._Config_ProductionList_Dict is not { } recipes) return ids;

        foreach (var recipe in recipes.Values)
        {
            if (recipe?.ProductID is { Count: > 0 } made) ids.Add(made[0]);
        }

        return ids;
    }

    private static PickItem? Look(ConfigManager config, int id)
    {
        if (config._Config_Item_Dict is not { } items || !items.TryGetValue(id, out var item) || item == null) return null;

        var name = GameNames.ItemName(config, item);
        var icon = WebIcons.Icons.Resolve(GameNames.NonEmpty(item.WebIcon) ?? GameNames.NonEmpty(item.Icon)) ?? "";

        return name == null ? null : new PickItem(id, name, icon);
    }
}
