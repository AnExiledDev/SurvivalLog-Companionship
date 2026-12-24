using System;
using System.Reflection;
using Companionship.Core;
using ExiledToolkit;
using GameCore.HotUpdate;
using Il2CppInts = Il2CppSystem.Collections.Generic.List<int>;

namespace Companionship.Adapters;

/// <summary>
/// Her Config_Player row, 7700. It is a copy of row 2 (the Girl Next Door's neighbor NPC, which the game makes with
/// AgentManager.CreateDynamicNpc), with no chapter or player link so the game never treats her as a story NPC or as
/// a character you can pick. TargetDecision names the brain she thinks with, and SpineName and Name come from her model.
/// </summary>
internal static class HerRow
{
    public const int Id = 7700;

    /// <summary>The stock neighbor row she copies.</summary>
    public const int CopyFrom = 2;

    /// <summary>The plugin's guid, for the Toolkit's list of rows each mod added.</summary>
    private const string ModGuid = "com.dev.survivallog.companionship";

    private const string Suffix = "_k__BackingField";
    private const BindingFlags Instance = BindingFlags.Public | BindingFlags.Instance;

    private static IntPtr _ours;

    /// <summary>Writes her row for this model and brain, over our own row when it is there. Returns why not, or null.</summary>
    public static string? Write(ConfigManager config, HerModel model, string? decision)
    {
        var table = config._Config_Player_Dict;

        if (table == null || !table.ContainsKey(CopyFrom) || table[CopyFrom] is not { } stock) return $"Config_Player has no row {CopyFrom} to copy";

        Config_Player row;

        if (table.ContainsKey(Id) && table[Id] is { } existing)
        {
            if (existing.Pointer != _ours) return $"Config_Player row {Id} is already taken by something else";

            row = existing;
        }
        else
        {
            row = new Config_Player();
        }

        CopyAll(stock, row);
        row._ID_k__BackingField = Id;
        row._ChapterID_k__BackingField = new Il2CppInts();
        row._LeadingRoleID_k__BackingField = new Il2CppInts();
        row._SpineName_k__BackingField = model.Spine;

        if (table.ContainsKey(model.NameRow) && table[model.NameRow] is { } named) row._Name_k__BackingField = named._Name_k__BackingField;

        if (decision != null) row._TargetDecision_k__BackingField = decision;

        table[Id] = row;
        _ours = row.Pointer;
        Claims.AddedRows(ModGuid, nameof(Config_Player), new[] { Id });

        return null;
    }

    /// <summary>Her name as the row says it, a text key for GameNames.Translate.</summary>
    public static string? NameKey(ConfigManager config) =>
        config._Config_Player_Dict is { } table && table.ContainsKey(Id) ? table[Id]?._Name_k__BackingField : null;

    /// <summary>
    /// Copies every field of a row onto another of the same table (Wind Power's RowFields). Lists are shared with the
    /// stock row, so the lists we change are replaced above, never edited in place.
    /// </summary>
    internal static void CopyAll(object from, object to)
    {
        foreach (var property in to.GetType().GetProperties(Instance))
        {
            if (!property.Name.StartsWith("_", StringComparison.Ordinal) || !property.Name.EndsWith(Suffix, StringComparison.Ordinal)) continue;

            if (!property.CanRead || !property.CanWrite) continue;

            property.SetValue(to, property.GetValue(from));
        }
    }
}
