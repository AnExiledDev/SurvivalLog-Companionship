using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Companionship.Core;

/// <summary>What Cook a Meal is asked to be best for.</summary>
public enum CookStat
{
    Satiety,
    Stamina,
    Morale,
    Life,
}

/// <summary>The click menu's jobs that run once, now.</summary>
public enum AskKind
{
    Repair,
    Harvest,
    Craft,
    Bags,
}

/// <summary>How long Pause chores lasts.</summary>
public enum PauseFor
{
    TwoHours,
    Tomorrow,
    UntilISay,
}

/// <summary>The item lists the + Add buttons open.</summary>
public enum ItemPicker
{
    /// <summary>Seeds for Plant's list.</summary>
    Seeds,
    /// <summary>Things the workbench makes, for Craft's keep in stock table.</summary>
    Craftable,
    /// <summary>Food, for Never eat.</summary>
    Foods,
}

/// <summary>
/// A message from page.js, parsed. Every message is "slmod|companionship|" then a verb and its parts, split on "|".
/// Anything the plugin can't act on parses to null, so a bad message changes nothing.
/// </summary>
public abstract record PageCommand
{
    public const string Prefix = "slmod|companionship|";

    private PageCommand()
    {
    }

    /// <summary>The tool column button: opens the panel, or closes it when it is open.</summary>
    public sealed record Toggle : PageCommand;

    /// <summary>Open the panel on a tab (Tabs), or switch to it.</summary>
    public sealed record Open(string Tab) : PageCommand;

    public sealed record Close : PageCommand;

    /// <summary>The script started (or started again after the web view reloaded); the plugin sends it everything again.</summary>
    public sealed record Ready : PageCommand;

    /// <summary>The probe found no script, so the plugin installs it again.</summary>
    public sealed record NoScript : PageCommand;

    /// <summary>A line for the log.</summary>
    public sealed record Note(string Text) : PageCommand;

    /// <summary>A text box in the panel took or lost the keyboard; the game's keys wait while it has it.</summary>
    public sealed record Focus(bool IsTyping) : PageCommand;

    /// <summary>Change a setting. Value is already checked against the setting's kind and range.</summary>
    public sealed record Set(Setting Setting, string Value) : PageCommand;

    /// <summary>Do it next on an Up next row.</summary>
    public sealed record DoNow(string Key) : PageCommand;

    /// <summary>Skip today on an Up next row.</summary>
    public sealed record Skip(string Key) : PageCommand;

    /// <summary>Undo on a skipped row.</summary>
    public sealed record Unskip(string Key) : PageCommand;

    /// <summary>One of Cook a Meal's 4 cards.</summary>
    public sealed record Cook(CookStat Stat) : PageCommand;

    /// <summary>Repair now, Harvest now, Craft what's low or Put the shopping bags away.</summary>
    public sealed record Ask(AskKind Kind) : PageCommand;

    public sealed record Pause(PauseFor For) : PageCommand;

    /// <summary>Back to work, or Resume on the Today tab.</summary>
    public sealed record Resume : PageCommand;

    /// <summary>Ask them to move in, on the Her tab.</summary>
    public sealed record AskMoveIn : PageCommand;

    /// <summary>A + Add button wants its item list.</summary>
    public sealed record Items(ItemPicker Picker) : PageCommand;

    /// <summary>The panel's tabs, as open|&lt;tab&gt; names them: Today, the five chore tabs by ChoreTab.Id, Her and Settings.</summary>
    public static readonly IReadOnlyList<string> Tabs = new[] { "today" }.Concat(Chores.Tabs.Select(tab => tab.Id)).Concat(new[] { "her", "settings" }).ToArray();

    private static readonly Dictionary<string, CookStat> CookWords = new(StringComparer.Ordinal)
    {
        ["Satiety"] = CookStat.Satiety, ["Stamina"] = CookStat.Stamina, ["Morale"] = CookStat.Morale, ["Life"] = CookStat.Life,
    };

    private static readonly Dictionary<string, AskKind> AskWords = new(StringComparer.Ordinal)
    {
        ["repair"] = AskKind.Repair, ["harvest"] = AskKind.Harvest, ["craft"] = AskKind.Craft, ["bags"] = AskKind.Bags,
    };

    private static readonly Dictionary<string, PauseFor> PauseWords = new(StringComparer.Ordinal)
    {
        ["TwoHours"] = PauseFor.TwoHours, ["Tomorrow"] = PauseFor.Tomorrow, ["UntilISay"] = PauseFor.UntilISay,
    };

    private static readonly Dictionary<string, ItemPicker> PickerWords = new(StringComparer.Ordinal)
    {
        ["seeds"] = ItemPicker.Seeds, ["craftable"] = ItemPicker.Craftable, ["foods"] = ItemPicker.Foods,
    };

    private static readonly Dictionary<string, Setting> ByName = Settings.All.ToDictionary(setting => setting.Name, StringComparer.Ordinal);

    /// <summary>The word page.js sends for a picker ("seeds").</summary>
    public static string WordOf(ItemPicker picker) => PickerWords.First(pair => pair.Value == picker).Key;

    public static bool IsOurs(string? message) => message != null && message.StartsWith(Prefix, StringComparison.Ordinal);

    public static PageCommand? Parse(string? message)
    {
        if (!IsOurs(message)) return null;

        var body = message!.Substring(Prefix.Length);

        // A note may hold any text, "|" included.
        if (body.StartsWith("diag|", StringComparison.Ordinal)) return new Note(body.Substring(5));

        // A setting's value is the rest of the message, so it is split off last.
        var parts = body.Split('|', 4);

        return (parts[0], parts.Length) switch
        {
            ("toggle", 1) => new Toggle(),
            ("close", 1) => new Close(),
            ("ready", 1) => new Ready(),
            ("noscript", 1) => new NoScript(),
            ("resume", 1) => new Resume(),
            ("movein", 1) => new AskMoveIn(),
            ("open", 2) when Tabs.Contains(parts[1]) => new Open(parts[1]),
            ("focus", 2) when parts[1] is "0" or "1" => new Focus(parts[1] == "1"),
            ("set", 4) => ParseSet(parts[1], parts[2], parts[3]),
            ("donow", 2) when parts[1].Length > 0 => new DoNow(parts[1]),
            ("skip", 2) when parts[1].Length > 0 => new Skip(parts[1]),
            ("unskip", 2) when parts[1].Length > 0 => new Unskip(parts[1]),
            ("cook", 2) when CookWords.TryGetValue(parts[1], out var stat) => new Cook(stat),
            ("ask", 2) when AskWords.TryGetValue(parts[1], out var kind) => new Ask(kind),
            ("pause", 2) when PauseWords.TryGetValue(parts[1], out var pause) => new Pause(pause),
            ("items", 2) when PickerWords.TryGetValue(parts[1], out var picker) => new Items(picker),
            _ => null,
        };
    }

    private static Set? ParseSet(string section, string key, string value) =>
        ByName.TryGetValue(section + "." + key, out var setting) && IsValid(setting, value) ? new Set(setting, value) : null;

    /// <summary>Whether a value is one the setting can hold, in the form the cfg writes it.</summary>
    public static bool IsValid(Setting setting, string value) => setting.Kind switch
    {
        SettingKind.OnOff => value is "true" or "false",
        SettingKind.Number => int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number) && number >= setting.Min && number <= setting.Max,
        SettingKind.Choice => setting.Choices.Contains(value),
        SettingKind.Ids => value.Length == 0 || value.Split(',').All(IsId),
        SettingKind.Counts => value.Length == 0 || value.Split(',').All(IsCount),
        SettingKind.Key => IsKeyName(value),
        _ => false,
    };

    private static bool IsId(string text) => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0;

    private static bool IsCount(string text)
    {
        var pair = text.Split(':');

        return pair.Length == 2 && IsId(pair[0]) && IsId(pair[1]);
    }

    // A Unity KeyCode name: a letter, then letters and digits ("J", "Alpha1", "F5", "None").
    private static bool IsKeyName(string text) =>
        text.Length > 0 && text.Length <= 24 && IsAsciiLetter(text[0]) && text.All(c => IsAsciiLetter(c) || c is >= '0' and <= '9');

    private static bool IsAsciiLetter(char c) => c is >= 'a' and <= 'z' or >= 'A' and <= 'Z';
}
