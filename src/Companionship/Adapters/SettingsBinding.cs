using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BepInEx.Configuration;
using Companionship.Core;
using ExiledToolkit;
using ExiledToolkit.Kit;
using UnityEngine;

namespace Companionship.Adapters;

/// <summary>
/// Every setting in Settings.All bound in the cfg, in that order, so Mod Manager lists them the way the panel does.
/// Reads come from a copy refreshed whenever an entry changes, from Mod Manager, the cfg file or the panel.
/// </summary>
public sealed class SettingsBinding : ISettings
{
    private const string ItemListTag = "ModManager.Control=ItemList";
    private const string ItemCountsTag = "ModManager.Control=ItemCounts";
    private const string AdvancedTag = "ModManager.Advanced";

    private readonly Dictionary<string, ConfigEntryBase> _entries = new();
    private readonly Dictionary<string, string> _values = new();
    private readonly Dictionary<string, IReadOnlyList<int>> _ids = new();
    private readonly Dictionary<string, IReadOnlyList<ItemCount>> _counts = new();
    private readonly Action<string> _log;
    private bool _isBound;

    private SettingsBinding(Action<string> log) => _log = log;

    /// <summary>Raised on the main thread after a setting changes. Not raised for the values read at bind time.</summary>
    public event Action<Setting>? Changed;

    /// <summary>[Diagnostics] LogToFile, for the log's file copy.</summary>
    public ConfigEntry<bool> LogToFile { get; private set; } = null!;

    public static SettingsBinding Bind(ConfigFile config, ModLog log)
    {
        var binding = new SettingsBinding(log.Write);

        foreach (var setting in Settings.All) binding.Add(config, setting);

        binding.LogToFile = (ConfigEntry<bool>)binding._entries[Settings.LogToFile.Name];
        binding._isBound = true;

        return binding;
    }

    public bool IsOn(Setting setting) => _values[setting.Name] == "true";

    public int Number(Setting setting) => int.Parse(_values[setting.Name], CultureInfo.InvariantCulture);

    /// <summary>A Choice setting's word, or a Key setting's key name.</summary>
    public string Choice(Setting setting) => _values[setting.Name];

    public IReadOnlyList<int> Ids(Setting setting) => _ids[setting.Name];

    public IReadOnlyList<ItemCount> Counts(Setting setting) => _counts[setting.Name];

    public KeyCode Key(Setting setting) => (KeyCode)_entries[setting.Name].BoxedValue;

    /// <summary>Every setting's value as the cfg writes it, by Setting.Name, for the panel.</summary>
    public IReadOnlyDictionary<string, string> Snapshot() => new Dictionary<string, string>(_values);

    /// <summary>
    /// Sets a value from the panel. It goes through the entry, so the watch fires the way a Mod Manager change does.
    /// False, with a log line, for an unknown setting or a value it can't take.
    /// </summary>
    public bool TrySet(string section, string key, string value)
    {
        var setting = Settings.All.FirstOrDefault(s => s.Section == section && s.Key == key);

        if (setting == null)
        {
            _log($"the panel asked to set [{section}] {key}, which is not a setting");
            return false;
        }

        if (!SettingValue.TryNormalize(setting, value, out var normalized) || Typed(setting, normalized) is not { } typed)
        {
            _log($"the panel asked to set [{section}] {key} to \"{value}\", which it can't take");
            return false;
        }

        _entries[setting.Name].BoxedValue = typed;

        return true;
    }

    private void Add(ConfigFile config, Setting setting)
    {
        var entry = BindEntry(config, setting);

        _entries[setting.Name] = entry;

        LiveSettings.Watch(() =>
        {
            Refresh(setting, entry);

            if (_isBound) Changed?.Invoke(setting);
        }, entry);
    }

    private static ConfigEntryBase BindEntry(ConfigFile config, Setting setting)
    {
        var text = SettingText.Description(setting);
        var tags = Tags(setting);

        return setting.Kind switch
        {
            SettingKind.OnOff => config.Bind(setting.Section, setting.Key, setting.Default == "true", new ConfigDescription(text, null, tags)),
            SettingKind.Number => config.Bind(setting.Section, setting.Key, int.Parse(setting.Default, CultureInfo.InvariantCulture),
                new ConfigDescription(text, new AcceptableValueRange<int>(setting.Min, setting.Max), tags)),
            SettingKind.Choice => config.Bind(setting.Section, setting.Key, setting.Default,
                new ConfigDescription(text, new AcceptableValueList<string>(setting.Choices.ToArray()), tags)),
            SettingKind.Key => config.Bind(setting.Section, setting.Key, Enum.Parse<KeyCode>(setting.Default), new ConfigDescription(text, null, tags)),
            _ => config.Bind(setting.Section, setting.Key, setting.Default, new ConfigDescription(text, null, tags)),
        };
    }

    private static object[] Tags(Setting setting)
    {
        var tags = new List<object>();

        // Eating.Tags holds storage tag ids, not item ids, so the item list control would show the wrong things.
        if (setting.Kind == SettingKind.Ids && setting != Settings.EatTags) tags.Add(ItemListTag);
        if (setting.Kind == SettingKind.Counts) tags.Add(ItemCountsTag);
        if (setting.IsAdvanced) tags.Add(AdvancedTag);

        return tags.ToArray();
    }

    private void Refresh(Setting setting, ConfigEntryBase entry)
    {
        var raw = entry.BoxedValue;

        _values[setting.Name] = raw switch
        {
            bool isOn => isOn ? "true" : "false",
            int number => number.ToString(CultureInfo.InvariantCulture),
            _ => raw?.ToString() ?? "",
        };

        if (setting.Kind == SettingKind.Ids) _ids[setting.Name] = ItemValues.ParseList(_values[setting.Name]);
        if (setting.Kind == SettingKind.Counts) _counts[setting.Name] = ItemValues.ParseCounts(_values[setting.Name]);
    }

    /// <summary>The value in the entry's own type, or null when a key name is not one of Unity's.</summary>
    private static object? Typed(Setting setting, string normalized) => setting.Kind switch
    {
        SettingKind.OnOff => normalized == "true",
        SettingKind.Number => int.Parse(normalized, CultureInfo.InvariantCulture),
        SettingKind.Key => Enum.TryParse<KeyCode>(normalized, true, out var key) && Enum.IsDefined(key) ? key : null,
        _ => normalized,
    };
}
