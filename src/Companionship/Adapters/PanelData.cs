using System;
using System.Collections.Generic;
using System.Linq;
using Companionship.Core;
using ExiledToolkit;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;

namespace Companionship.Adapters;

/// <summary>
/// The parts of the panel that come from the chore code: Cook a Meal and the Cooking job's preview, what she eats
/// next, the fixes of Repair Workbench, Stairs and Entrance, and how many of each item storage has. Each one is empty
/// until its chore code fills it in. The bool is whether the game is in Chinese.
/// </summary>
internal sealed record PanelParts
{
    public Func<bool, IReadOnlyList<CookOption>> Cook { get; init; } = _ => Array.Empty<CookOption>();

    public Func<int> CookLevel { get; init; } = () => 0;

    /// <summary>The storage new dishes go to, "" for a shopping bag.</summary>
    public Func<string> DishesTo { get; init; } = () => "";

    public Func<bool, MealView?> NextMeal { get; init; } = _ => null;

    public Func<bool, IReadOnlyList<FixView>> Fixes { get; init; } = _ => Array.Empty<FixView>();

    /// <summary>For the item ids given (the stock list and the bags): how many storage has and where a new one goes.</summary>
    public Func<IReadOnlyCollection<int>, IReadOnlyDictionary<int, ItemPlace>> Places { get; init; } = _ => new Dictionary<int, ItemPlace>();
}

/// <summary>
/// Builds what the panel shows from her, her work, the home storages and the settings. A part that fails to read is
/// left empty and logged once, so one broken read doesn't blank the whole panel.
/// </summary>
internal sealed class PanelData
{
    private static readonly ClickMenuView NoMenu = new("", "", Array.Empty<ItemCount>(), 0);

    private readonly CompanionWork _work;
    private readonly HomeStorage _home;
    private readonly SettingsBinding _settings;
    private readonly PanelParts _parts;
    private readonly ModLog _log;
    private readonly HashSet<string> _reported = new();

    public PanelData(CompanionWork work, HomeStorage home, SettingsBinding settings, PanelParts parts, ModLog log)
    {
        _work = work;
        _home = home;
        _settings = settings;
        _parts = parts;
        _log = log;
    }

    public PanelView Build()
    {
        var isChinese = GameLanguage.IsChinese();
        var clock = GameTime.Read();
        var day = clock?.Day ?? 0;
        var bags = Read("the shopping bags", _home.Bags, Array.Empty<BagItem>());
        var menu = Read("the click menu", _work.Menu, NoMenu);

        return new PanelView(
            Her(isChinese),
            _work.Rows,
            _work.Went.Today(day),
            _work.Needs.Select(need => need.Item).ToList(),
            Read("the home storages", _home.Storages, Array.Empty<StorageView>()),
            bags,
            _settings.Snapshot(),
            _work.LastLines(isChinese),
            menu,
            day,
            clock is { } now ? GameClock.Time(now.Now) : "")
        {
            Jobs = Read("the job buttons", Jobs, new Dictionary<int, JobLook>()),
            Items = Read("the item names", () => Items(bags, menu), new Dictionary<int, ItemLook>()),
            Tags = Read("the storage tags", () => GameLooks.Tags(_home.TagName), new Dictionary<int, TagLook>()),
            Models = Read("the models", () => ModelCards.All(GameLooks.PlayerName, isChinese), Array.Empty<ModelCard>()),
            Cook = Read("Cook a Meal", () => _parts.Cook(isChinese), Array.Empty<CookOption>()),
            CookLevel = Read("the Cooking level", _parts.CookLevel, 0),
            DishesTo = Read("where dishes go", _parts.DishesTo, ""),
            TagUses = Read("the tag table", _home.Uses, Array.Empty<TagUse>()),
            Places = Read("where items go", () => _parts.Places(PlaceIds(bags)), new Dictionary<int, ItemPlace>()),
            NextMeal = Read("her next meal", () => _parts.NextMeal(isChinese), null),
            Fixes = Read("the fixes", () => _parts.Fixes(isChinese), Array.Empty<FixView>()),
            SaveNote = Read("the save line", () => SaveLine(isChinese), ""),
        };
    }

    private HerView Her(bool isChinese)
    {
        if (GameCompanion.Her is { } her) return her with { PausedFor = _work.PausedFor(isChinese) };

        // Before she moves in, the Today tab still shows her name and model, and the save line says when she comes.
        return new HerView(GameLooks.PlayerName(HerRow.Id) ?? "", _settings.Choice(Settings.Model), "", "", 0, 0, 0);
    }

    private static IReadOnlyDictionary<int, JobLook> Jobs() =>
        Chores.Tabs.SelectMany(tab => tab.Jobs).ToDictionary(job => job.ActionId, job => GameLooks.Job(job.ActionId));

    /// <summary>Every item the panel can name: Where things went, the bags, what Craft would make, and each item list setting.</summary>
    private IReadOnlyDictionary<int, ItemLook> Items(IReadOnlyList<BagItem> bags, ClickMenuView menu)
    {
        var ids = new HashSet<int>(_work.Went.All.Select(entry => entry.ItemId));
        var looks = new Dictionary<int, ItemLook>();

        ids.UnionWith(bags.Select(bag => bag.ItemId));
        ids.UnionWith(menu.Low.Select(item => item.Id));

        foreach (var setting in Settings.All)
        {
            if (setting.Kind == SettingKind.Ids) ids.UnionWith(_settings.Ids(setting));

            if (setting.Kind == SettingKind.Counts) ids.UnionWith(_settings.Counts(setting).Select(item => item.Id));
        }

        foreach (var id in ids)
        {
            if (GameLooks.Item(id) is { } item) looks[id] = new ItemLook(item.Name, item.Icon);
        }

        return looks;
    }

    private IReadOnlyCollection<int> PlaceIds(IReadOnlyList<BagItem> bags) =>
        _settings.Counts(Settings.CraftKeepInStock).Select(item => item.Id).Concat(bags.Select(bag => bag.ItemId)).ToHashSet();

    private string SaveLine(bool isChinese) =>
        GameCompanion.RunState() is { } run ? SaveNote.For(_settings.Choice(Settings.MoveInWhen), run, isChinese) : "";

    private T Read<T>(string what, Func<T> read, T fallback)
    {
        try
        {
            return read();
        }
        catch (Exception ex)
        {
            if (_reported.Add(what)) _log.WriteError($"the panel could not read {what}: {ex}");

            return fallback;
        }
    }
}
