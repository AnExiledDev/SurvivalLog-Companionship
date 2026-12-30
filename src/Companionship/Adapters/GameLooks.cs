using System;
using System.Collections.Generic;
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
        if (OwnJobs.Looks.TryGetValue(actionId, out var own)) return own.Name.Pick(GameLanguage.IsChinese());

        var englishName = Chores.TryFind(actionId, out var tab, out _, out var jobIndex) ? tab.Jobs[jobIndex].Name : "";

        return Button(actionId) is { } button && Config() is { } config ? GameNames.Translate(config, button.BtnName) ?? englishName : englishName;
    }

    public static string JobIcon(int actionId) => OwnJobs.Looks.TryGetValue(actionId, out var own) && own.Icon > 0
        ? Item(own.Icon)?.Icon ?? ""
        : Icon(GameNames.NonEmpty(Button(actionId)?.BtnIcon));

    /// <summary>A job's button: its name, icon and the game's tooltip, "" for a tooltip it doesn't have.</summary>
    public static JobLook Job(int actionId)
    {
        var tip = Button(actionId) is { } button && Config() is { } config ? GameNames.Translate(config, button.BtnTips) ?? "" : "";

        return new JobLook(JobName(actionId), JobIcon(actionId), tip);
    }

    /// <summary>Every storage tag in the game's tag table, by id, with its CSS color. Empty while the tables aren't loaded.</summary>
    public static IReadOnlyDictionary<int, TagLook> Tags(Func<int, string> tagName)
    {
        var tags = new Dictionary<int, TagLook>();

        if (Config() is not { } config || config._Config_FurnitureTag_Dict is not { } rows) return tags;

        foreach (var row in rows.Values)
        {
            if (row != null) tags[row.ID] = new TagLook(tagName(row.ID), GameNames.NonEmpty(row.Color) ?? "");
        }

        return tags;
    }

    /// <summary>A Config_Player row's name in the game's language, null when the row or its name is missing.</summary>
    public static string? PlayerName(int row)
    {
        if (Config() is not { } config || config._Config_Player_Dict is not { } players || !players.ContainsKey(row) || players[row] is not { } player) return null;

        return GameNames.Translate(config, player._Name_k__BackingField);
    }

    private static Config_FurnitureFunc? Button(int actionId)
    {
        if (Config() is not { } config || config._Config_FurnitureFunc_Dict is not { } buttons || !buttons.TryGetValue(actionId, out var button)) return null;

        return button;
    }

    private static string Icon(string? named) => WebIcons.Icons.Resolve(named) ?? "";

    private static ConfigManager? Config() => GameSingleton.Existing<ConfigManager>();
}
