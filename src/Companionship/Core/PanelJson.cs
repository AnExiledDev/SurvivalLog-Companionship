using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace Companionship.Core;

/// <summary>One entry of a + Add list: an item id, its name in the game's language and its icon.</summary>
public sealed record PickItem(int Id, string Name, string Icon);

/// <summary>
/// The view as the JSON page.js draws from. Names and words in it are already in the game's language; the page adds
/// only its own labels (PanelTexts). Settings rows carry their kind and range, so the page needs no copy of Settings.
/// </summary>
public static class PanelJson
{
    /// <summary>The settings whose value is a list picked with + Add, and the list each one opens.</summary>
    public static readonly IReadOnlyDictionary<string, ItemPicker> Pickers = new Dictionary<string, ItemPicker>(StringComparer.Ordinal)
    {
        [Settings.PlantList.Name] = ItemPicker.Seeds,
        [Settings.CraftKeepInStock.Name] = ItemPicker.Craftable,
        [Settings.EatNever.Name] = ItemPicker.Foods,
    };

    /// <summary>The storage tag each job's results go under, for the Results go to line. Jobs that make nothing have none.</summary>
    public static readonly IReadOnlyDictionary<int, IReadOnlyList<int>> ResultTags = new Dictionary<int, IReadOnlyList<int>>
    {
        [1617] = new[] { 1004 },
        [1704] = new[] { 1019 },
        [OwnJobs.CleanPens] = new[] { 1019 },
        [OwnJobs.CollectEggs] = new[] { 1023 },
        [OwnJobs.RemoveDead] = new[] { 1021, 1022 },
        [OwnJobs.TakeOutGrown] = new[] { 1021, 1022 },
        [OwnJobs.GrindFeed] = new[] { 1018 },
        [1700] = new[] { 1002 },
        [1706] = new[] { 1008 },
    };

    /// <summary>The food tags Food she may eat offers, in the order the Her tab lists them.</summary>
    public static readonly IReadOnlyList<int> FoodTags = new[] { 1020, 1027, 1025, 1002, 1004, 1008, 1003 };

    // A row shows only while another setting has one value: My list only while Plant is set to From my list.
    private static readonly Dictionary<string, (string Setting, string Value)> ShowIf = new(StringComparer.Ordinal)
    {
        [Settings.PlantList.Name] = (Settings.PlantWhat.Name, "FromMyList"),
    };

    /// <summary>A job's settings rows, in the order Settings lists them, without its on/off.</summary>
    public static IReadOnlyList<Setting> RowsOf(ChoreTab tab, Job job) =>
        Settings.All.Where(setting => setting.Section == tab.Section && setting.Key.StartsWith(job.Key + ".", StringComparison.Ordinal) && setting != Settings.EnabledOf(job)).ToList();

    public static string Write(PanelView view) => Write(view, new PanelJsonParts());

    /// <summary>The view as JSON, with the parts that are still the same objects as last time taken from parts.</summary>
    public static string Write(PanelView view, PanelJsonParts parts) => Build(json => WriteView(json, view, parts));

    /// <summary>The click menu's extra rows. Item names come from the last view's items.</summary>
    public static string WriteMenu(ClickMenuView menu) => Build(json => WriteMenuRows(json, menu));

    public static string WriteItems(IReadOnlyList<PickItem> items) => Build(json =>
    {
        json.WriteStartArray();

        foreach (var item in items)
        {
            json.WriteStartObject();
            json.WriteNumber("id", item.Id);
            json.WriteString("name", item.Name);
            json.WriteString("icon", item.Icon);
            json.WriteEndObject();
        }

        json.WriteEndArray();
    });

    public static string GroupWord(UpNextGroup group) => group switch
    {
        UpNextGroup.Now => "now",
        UpNextGroup.Due => "due",
        UpNextGroup.Waiting => "wait",
        UpNextGroup.Skipped => "skip",
        _ => "due",
    };

    private static string Build(Action<Utf8JsonWriter> write) => Encoding.UTF8.GetString(Bytes(write));

    internal static byte[] Bytes(Action<Utf8JsonWriter> write)
    {
        using var stream = new MemoryStream();

        using (var json = new Utf8JsonWriter(stream)) write(json);

        return stream.ToArray();
    }

    private static void WriteView(Utf8JsonWriter json, PanelView view, PanelJsonParts parts)
    {
        json.WriteStartObject();
        json.WriteNumber("day", view.Day);
        json.WriteString("time", view.Time);
        WriteHer(json, view.Her);
        WriteUpNext(json, view.UpNext);
        WriteWent(json, view.Went);
        WriteNeeds(json, view.Needs);
        parts.Write(json, "storages", view.Storages, WriteStorages);
        parts.Write(json, "bags", view.Bags, WriteBags);
        WriteStrings(json, "settings", view.Settings);
        json.WritePropertyName("last");
        WriteByNumber(json, view.LastDone, (w, text) => w.WriteStringValue(text));
        parts.Write(json, "tabs", view.Jobs, WriteTabs);
        parts.Write(json, "rows", Settings.All, WriteRows);
        parts.Write(json, "items", view.Items, (w, items) => WriteByNumber(w, items, (x, item) => WriteLook(x, item.Name, item.Icon)));
        parts.Write(json, "tags", view.Tags, (w, tags) => WriteByNumber(w, tags, WriteTag));
        parts.Write(json, "models", view.Models, WriteModels);
        parts.Write(json, "cook", view.Cook, WriteCook);
        json.WriteNumber("cookLevel", view.CookLevel);
        json.WriteString("dishesTo", view.DishesTo);
        parts.Write(json, "coverage", view.TagUses, WriteTagUses);
        parts.Write(json, "places", view.Places, (w, places) => WriteByNumber(w, places, WritePlace));
        WriteMeal(json, view.NextMeal);
        parts.Write(json, "fixes", view.Fixes, WriteFixes);
        json.WriteString("saveNote", view.SaveNote);
        json.WriteBoolean("canAskMoveIn", view.CanAskMoveIn);
        WriteNumbers(json, "foodTags", FoodTags);
        json.WritePropertyName("menu");
        WriteMenuRows(json, view.Menu);
        json.WriteEndObject();
    }

    private static void WriteHer(Utf8JsonWriter json, HerView her)
    {
        json.WriteStartObject("her");
        json.WriteString("name", her.Name);
        json.WriteString("model", her.Model);
        json.WriteString("doing", her.Doing);
        json.WriteString("where", her.Where);
        json.WriteNumber("sat", her.Satiety);
        json.WriteNumber("sta", her.Stamina);
        json.WriteNumber("mor", her.Morale);
        json.WriteString("pausedFor", her.PausedFor);
        json.WriteBoolean("isHome", her.IsHome);
        json.WriteEndObject();
    }

    private static void WriteUpNext(Utf8JsonWriter json, IReadOnlyList<UpNextRow> rows)
    {
        json.WriteStartArray("upNext");

        foreach (var row in rows)
        {
            json.WriteStartObject();
            json.WriteString("key", row.Check.Key);
            json.WriteNumber("action", row.Check.ActionId);
            json.WriteString("what", row.Check.What);
            json.WriteString("where", row.Check.Where);
            json.WriteString("why", row.Check.Why);
            json.WriteString("group", GroupWord(row.Group));
            json.WriteBoolean("asked", row.IsAsked);
            json.WriteBoolean("needsYou", row.Check.NeedsYou);
            json.WriteEndObject();
        }

        json.WriteEndArray();
    }

    private static void WriteWent(Utf8JsonWriter json, IReadOnlyList<WentEntry> went)
    {
        json.WriteStartArray("went");

        foreach (var entry in went)
        {
            json.WriteStartObject();
            json.WriteNumber("day", entry.Day);
            json.WriteString("time", entry.Time);
            json.WriteNumber("action", entry.ActionId);
            json.WriteNumber("item", entry.ItemId);
            json.WriteNumber("count", entry.Count);
            json.WriteString("what", entry.What);
            json.WriteString("icon", entry.Icon);
            json.WriteString("storage", entry.Storage);
            json.WriteString("bagWhy", entry.BagWhy);
            json.WriteEndObject();
        }

        json.WriteEndArray();
    }

    private static void WriteNeeds(Utf8JsonWriter json, IReadOnlyList<NeedItem> needs)
    {
        json.WriteStartArray("needs");

        foreach (var need in needs)
        {
            json.WriteStartObject();
            json.WriteString("title", need.Title);
            json.WriteString("text", need.Text);
            json.WriteString("icon", need.Icon);
            json.WriteString("tab", need.Tab);
            json.WriteString("button", need.Button);
            json.WriteEndObject();
        }

        json.WriteEndArray();
    }

    private static void WriteStorages(Utf8JsonWriter json, IReadOnlyList<StorageView> storages)
    {
        json.WriteStartArray();

        foreach (var storage in storages)
        {
            json.WriteStartObject();
            json.WriteNumber("id", storage.Id);
            json.WriteString("name", storage.Name);
            json.WriteString("icon", storage.Icon);
            WriteNumbers(json, "tags", storage.Tags);
            json.WriteNumber("used", storage.Used);
            json.WriteNumber("cap", storage.Cap);
            json.WriteEndObject();
        }

        json.WriteEndArray();
    }

    private static void WriteBags(Utf8JsonWriter json, IReadOnlyList<BagItem> bags)
    {
        json.WriteStartArray();

        foreach (var bag in bags)
        {
            json.WriteStartObject();
            json.WriteNumber("box", bag.Box);
            json.WriteNumber("item", bag.ItemId);
            json.WriteNumber("count", bag.Count);
            json.WriteString("why", bag.Why);
            json.WriteEndObject();
        }

        json.WriteEndArray();
    }

    private static void WriteTabs(Utf8JsonWriter json, IReadOnlyDictionary<int, JobLook> looks)
    {
        json.WriteStartArray();

        foreach (var tab in Chores.Tabs)
        {
            json.WriteStartObject();
            json.WriteString("id", tab.Id);
            json.WriteString("enabled", Settings.EnabledOf(tab).Name);
            json.WriteString("priority", Settings.PriorityOf(tab).Name);
            json.WriteStartArray("jobs");

            foreach (var job in tab.Jobs) WriteJob(json, looks, tab, job);

            json.WriteEndArray();
            json.WriteEndObject();
        }

        json.WriteEndArray();
    }

    private static void WriteJob(Utf8JsonWriter json, IReadOnlyDictionary<int, JobLook> looks, ChoreTab tab, Job job)
    {
        var look = looks.TryGetValue(job.ActionId, out var found) ? found : new JobLook(job.Name, "", "");

        json.WriteStartObject();
        json.WriteNumber("id", job.ActionId);
        json.WriteString("name", look.Name);
        json.WriteString("icon", look.Icon);
        json.WriteString("tip", look.Tip);
        json.WriteString("enabled", Settings.EnabledOf(job).Name);
        json.WriteStartArray("rows");

        foreach (var row in RowsOf(tab, job)) json.WriteStringValue(row.Name);

        json.WriteEndArray();
        WriteNumbers(json, "to", ResultTags.TryGetValue(job.ActionId, out var tags) ? tags : Array.Empty<int>());
        json.WriteEndObject();
    }

    private static void WriteRows(Utf8JsonWriter json, IReadOnlyList<Setting> settings)
    {
        json.WriteStartObject();

        foreach (var setting in settings)
        {
            json.WriteStartObject(setting.Name);
            json.WriteString("kind", setting.Kind.ToString());

            if (setting.Kind == SettingKind.Number)
            {
                json.WriteNumber("min", setting.Min);
                json.WriteNumber("max", setting.Max);
                json.WriteNumber("step", setting.Step);
            }

            if (setting.Kind == SettingKind.Choice)
            {
                json.WriteStartArray("choices");

                foreach (var choice in setting.Choices) json.WriteStringValue(choice);

                json.WriteEndArray();
            }

            if (Pickers.TryGetValue(setting.Name, out var picker)) json.WriteString("picker", PageCommand.WordOf(picker));

            if (ShowIf.TryGetValue(setting.Name, out var showIf))
            {
                json.WriteStartObject("showIf");
                json.WriteString(showIf.Setting, showIf.Value);
                json.WriteEndObject();
            }

            json.WriteEndObject();
        }

        json.WriteEndObject();
    }

    private static void WriteModels(Utf8JsonWriter json, IReadOnlyList<ModelCard> models)
    {
        json.WriteStartArray();

        foreach (var model in models)
        {
            json.WriteStartObject();
            json.WriteString("choice", model.Choice);
            json.WriteString("name", model.Name);
            json.WriteString("note", model.Note);
            json.WriteString("pic", model.Pic);
            json.WriteBoolean("tried", model.IsTried);
            json.WriteEndObject();
        }

        json.WriteEndArray();
    }

    private static void WriteCook(Utf8JsonWriter json, IReadOnlyList<CookOption> options)
    {
        json.WriteStartArray();

        foreach (var option in options)
        {
            json.WriteStartObject();
            json.WriteString("stat", option.Stat);
            json.WriteString("dish", option.Dish);
            json.WriteString("icon", option.Icon);
            json.WriteNumber("minutes", option.Minutes);
            json.WriteString("station", option.Station);
            json.WriteNumber("gain", option.Gain);
            json.WriteStartObject("others");

            foreach (var other in option.Others) json.WriteNumber(other.Key, other.Value);

            json.WriteEndObject();
            json.WriteStartArray("parts");

            foreach (var part in option.Parts)
            {
                json.WriteStartObject();
                json.WriteString("name", part.Name);
                json.WriteString("icon", part.Icon);
                json.WriteNumber("count", part.Count);
                json.WriteString("from", part.From);
                json.WriteEndObject();
            }

            json.WriteEndArray();
            json.WriteString("nearDish", option.NearDish);
            json.WriteNumber("nearGain", option.NearGain);
            json.WriteString("nearNeeds", option.NearNeeds);
            json.WriteNumber("nearCount", option.NearCount);
            json.WriteEndObject();
        }

        json.WriteEndArray();
    }

    private static void WriteTagUses(Utf8JsonWriter json, IReadOnlyList<TagUse> uses)
    {
        json.WriteStartArray();

        foreach (var use in uses)
        {
            json.WriteStartObject();
            json.WriteNumber("tag", use.Tag);
            json.WriteStartArray("who");

            foreach (var who in use.Who) json.WriteStringValue(who);

            json.WriteEndArray();
            json.WriteEndObject();
        }

        json.WriteEndArray();
    }

    private static void WriteMeal(Utf8JsonWriter json, MealView? meal)
    {
        if (meal == null)
        {
            json.WriteNull("meal");

            return;
        }

        json.WriteStartObject("meal");
        json.WriteString("name", meal.Name);
        json.WriteString("icon", meal.Icon);
        json.WriteString("from", meal.From);
        json.WriteNumber("sat", meal.Satiety);
        json.WriteNumber("worth", meal.Worth);
        json.WriteEndObject();
    }

    private static void WriteFixes(Utf8JsonWriter json, IReadOnlyList<FixView> fixes)
    {
        json.WriteStartArray();

        foreach (var fix in fixes)
        {
            json.WriteStartObject();
            json.WriteString("name", fix.Name);
            json.WriteString("state", fix.State);
            json.WriteBoolean("done", fix.IsDone);
            json.WriteEndObject();
        }

        json.WriteEndArray();
    }

    private static void WriteMenuRows(Utf8JsonWriter json, ClickMenuView menu)
    {
        json.WriteStartObject();
        json.WriteString("repair", menu.RepairNow);
        json.WriteString("harvest", menu.HarvestNow);
        json.WriteStartArray("low");

        foreach (var low in menu.Low)
        {
            json.WriteStartObject();
            json.WriteNumber("id", low.Id);
            json.WriteNumber("count", low.Count);
            json.WriteEndObject();
        }

        json.WriteEndArray();
        json.WriteNumber("bags", menu.BagCount);
        json.WriteEndObject();
    }

    private static void WriteLook(Utf8JsonWriter json, string name, string icon)
    {
        json.WriteStartObject();
        json.WriteString("name", name);
        json.WriteString("icon", icon);
        json.WriteEndObject();
    }

    private static void WriteTag(Utf8JsonWriter json, TagLook tag)
    {
        json.WriteStartObject();
        json.WriteString("name", tag.Name);
        json.WriteString("color", tag.Color);
        json.WriteEndObject();
    }

    private static void WritePlace(Utf8JsonWriter json, ItemPlace place)
    {
        json.WriteStartObject();
        json.WriteNumber("have", place.Have);
        json.WriteString("storage", place.Storage);
        json.WriteNumber("missingTag", place.MissingTag);
        json.WriteEndObject();
    }

    private static void WriteStrings(Utf8JsonWriter json, string name, IReadOnlyDictionary<string, string> values)
    {
        json.WriteStartObject(name);

        foreach (var pair in values) json.WriteString(pair.Key, pair.Value);

        json.WriteEndObject();
    }

    private static void WriteNumbers(Utf8JsonWriter json, string name, IEnumerable<int> values)
    {
        json.WriteStartArray(name);

        foreach (var value in values) json.WriteNumberValue(value);

        json.WriteEndArray();
    }

    // JSON keys are strings, so an id map is an object keyed by the id's digits.
    private static void WriteByNumber<T>(Utf8JsonWriter json, IReadOnlyDictionary<int, T> values, Action<Utf8JsonWriter, T> write)
    {
        json.WriteStartObject();

        foreach (var pair in values.OrderBy(pair => pair.Key))
        {
            json.WritePropertyName(pair.Key.ToString(System.Globalization.CultureInfo.InvariantCulture));
            write(json, pair.Value);
        }

        json.WriteEndObject();
    }
}
