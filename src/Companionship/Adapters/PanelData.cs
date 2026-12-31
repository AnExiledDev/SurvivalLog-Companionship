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
    private SlowParts? _slow;
    private string _slowLanguage = "";
    private GameTables? _tables;

    public PanelData(CompanionWork work, HomeStorage home, SettingsBinding settings, PanelParts parts, ModLog log)
    {
        _work = work;
        _home = home;
        _settings = settings;
        _parts = parts;
        _log = log;
    }

    /// <summary>
    /// The panel's view. With slow false, the storages, the bags, Cook a Meal and the other parts that look through every storage are
    /// the ones read last time, and only her, the clock and her work are read again (PanelRefresh says when). A change
    /// of language reads everything again.
    /// </summary>
    public PanelView Build(bool slow)
    {
        var isChinese = GameLanguage.IsChinese();
        var language = GameLanguage.Code();
        var clock = GameTime.Read();
        var day = clock?.Day ?? 0;
        var parts = slow || _slow == null || _slowLanguage != language ? ReadSlow(isChinese, language) : _slow;
        var tables = Tables(isChinese, language);

        return new PanelView(
            Her(isChinese),
            _work.Rows,
            _work.Went.Today(day),
            _work.Needs.Select(need => need.Item).ToList(),
            parts.Storages,
            parts.Bags,
            _settings.Snapshot(),
            _work.LastLines(isChinese),
            parts.Menu,
            day,
            clock is { } now ? GameClock.Time(now.Now) : "")
        {
            Jobs = tables.Jobs,
            Items = parts.Items,
            Tags = tables.Tags,
            Models = tables.Models,
            Cook = parts.Cook,
            CookLevel = parts.CookLevel,
            DishesTo = parts.DishesTo,
            TagUses = parts.TagUses,
            Places = parts.Places,
            NextMeal = parts.NextMeal,
            Fixes = parts.Fixes,
            SaveNote = Read("the save line", () => SaveLine(isChinese), ""),
            CanAskMoveIn = Read("whether your neighbor can move in", NeighborOffer.CanAsk, false),
        };
    }

    /// <summary>Drops what was read, for when the page reloads.</summary>
    public void Forget()
    {
        _slow = null;
        _tables = null;
    }

    private SlowParts ReadSlow(bool isChinese, string language)
    {
        using var pass = HomePass.Open();

        var bags = Read("the shopping bags", _home.Bags, Array.Empty<BagItem>());
        var menu = Read("the click menu", _work.Menu, NoMenu);

        _slowLanguage = language;
        _slow = new SlowParts(
            Read("the home storages", _home.Storages, Array.Empty<StorageView>()),
            bags,
            menu,
            Read("the item names", () => Items(bags, menu), new Dictionary<int, ItemLook>()),
            Read("Cook a Meal", () => _parts.Cook(isChinese), Array.Empty<CookOption>()),
            Read("the Cooking level", _parts.CookLevel, 0),
            Read("where dishes go", _parts.DishesTo, ""),
            Read("the tag table", _home.Uses, Array.Empty<TagUse>()),
            Read("where items go", () => _parts.Places(PlaceIds(bags)), new Dictionary<int, ItemPlace>()),
            Read("her next meal", () => _parts.NextMeal(isChinese), null),
            Read("the fixes", () => _parts.Fixes(isChinese), Array.Empty<FixView>()));

        return _slow;
    }

    /// <summary>
    /// The game's tables never change in a session, so job buttons, tags and models are read once per language. An empty
    /// tag table means the tables weren't loaded yet, so it is read again next time.
    /// </summary>
    private GameTables Tables(bool isChinese, string language)
    {
        if (_tables is { } tables && tables.Language == language && tables.Tags.Count > 0) return tables;

        _tables = new GameTables(
            language,
            Read("the job buttons", Jobs, new Dictionary<int, JobLook>()),
            Read("the storage tags", () => GameLooks.Tags(_home.TagName), new Dictionary<int, TagLook>()),
            Read("the models", () => ModelCards.All(GameLooks.PlayerName, isChinese), Array.Empty<ModelCard>()));

        return _tables;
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

    private sealed record SlowParts(
        IReadOnlyList<StorageView> Storages,
        IReadOnlyList<BagItem> Bags,
        ClickMenuView Menu,
        IReadOnlyDictionary<int, ItemLook> Items,
        IReadOnlyList<CookOption> Cook,
        int CookLevel,
        string DishesTo,
        IReadOnlyList<TagUse> TagUses,
        IReadOnlyDictionary<int, ItemPlace> Places,
        MealView? NextMeal,
        IReadOnlyList<FixView> Fixes);

    private sealed record GameTables(
        string Language,
        IReadOnlyDictionary<int, JobLook> Jobs,
        IReadOnlyDictionary<int, TagLook> Tags,
        IReadOnlyList<ModelCard> Models);
}
