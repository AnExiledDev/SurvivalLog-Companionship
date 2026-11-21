using Companionship.Core;
using ExiledToolkit.Game;
using ExiledToolkit.Web;
using GameCore.HotUpdate;

namespace Companionship.Adapters;

/// <summary>
/// Names in the game's language and web UI pictures for items, furniture and her jobs, read from the game's tables.
/// Every read gives null or "" while the tables aren't loaded.
/// </summary>
internal static class GameLooks
{
    /// <summary>An item's name and icon, null for an item the game doesn't have.</summary>
    public static (string Name, string Icon)? Item(int itemId)
    {
        if (Config() is not { } config || config._Config_Item_Dict is not { } items || !items.TryGetValue(itemId, out var row) || row == null) return null;

        var name = GameNames.ItemName(config, row);

        return name == null ? null : (name, Icon(GameNames.NonEmpty(row.WebIcon) ?? GameNames.NonEmpty(row.Icon)));
    }

    public static string FurnitureIcon(int furnitureConfigId)
    {
        if (Config() is not { } config || config._Config_Furniture_Dict is not { } rows || !rows.TryGetValue(furnitureConfigId, out var row) || row == null) return "";

        return Icon(GameNames.NonEmpty(row.ICON));
    }

    /// <summary>A job's name as its furniture button shows it, or our English name when the game has none.</summary>
    public static string JobName(int actionId)
    {
        var englishName = Chores.TryFind(actionId, out var tab, out _, out var jobIndex) ? tab.Jobs[jobIndex].Name : "";

        return Button(actionId) is { } button && Config() is { } config ? GameNames.Translate(config, button.BtnName) ?? englishName : englishName;
    }

    public static string JobIcon(int actionId) => Icon(GameNames.NonEmpty(Button(actionId)?.BtnIcon));

    private static Config_FurnitureFunc? Button(int actionId)
    {
        if (Config() is not { } config || config._Config_FurnitureFunc_Dict is not { } buttons || !buttons.TryGetValue(actionId, out var button)) return null;

        return button;
    }

    private static string Icon(string? named) => WebIcons.Icons.Resolve(named) ?? "";

    private static ConfigManager? Config() => GameSingleton.Existing<ConfigManager>();
}
