using System;
using System.Collections.Generic;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;

namespace Companionship.Adapters;

/// <summary>
/// One look over the house. While a pass is open, what was read from the storages (HomeStock) and the list of furniture
/// is kept and shared, since every job asks for the same things and the game walks everything in the world each time.
/// Open one only around code that reads. Outside a pass everything is read fresh. Main thread only.
/// </summary>
internal static class HomePass
{
    private static int _depth;
    private static List<Furniture>? _furniture;
    private static List<Furniture>? _withBag;
    private static readonly Dictionary<int, HashSet<int>> _buttons = new();

    /// <summary>The last pass is over, or something was moved, so what was kept may be wrong.</summary>
    public static event Action? Dropped;

    public static bool IsOpen => _depth > 0;

    /// <summary>Opens a pass until it is disposed. One inside another belongs to the outer one.</summary>
    public static Pass Open()
    {
        _depth++;

        return new Pass();
    }

    /// <summary>Forgets what this pass has read.</summary>
    public static void Drop()
    {
        _furniture = null;
        _withBag = null;
        _buttons.Clear();
        Dropped?.Invoke();
    }

    /// <summary>Every piece of furniture in the world, as AgentManager.GetAllFurnitures gives it.</summary>
    public static IReadOnlyList<Furniture> Furniture(AgentManager agents)
    {
        if (IsOpen && _furniture != null) return _furniture;

        var found = new List<Furniture>();
        var all = agents.GetAllFurnitures();

        for (var i = 0; all != null && i < all.Count; i++)
        {
            if (all[i] is { } furniture) found.Add(furniture);
        }

        if (IsOpen) _furniture = found;

        return found;
    }

    /// <summary>
    /// The shown furniture at home that holds items, as AgentManager.GetFurnituresWithBag gives it for the home map.
    /// The game walks everything in the world for it, and the kitchen jobs ask for it several times a think.
    /// </summary>
    public static IReadOnlyList<Furniture> WithBag(AgentManager agents)
    {
        if (IsOpen && _withBag != null) return _withBag;

        var found = new List<Furniture>();
        var all = agents.GetFurnituresWithBag(agents.GetHomeMapId(), true, true);

        for (var i = 0; all != null && i < all.Count; i++)
        {
            if (all[i] is { } furniture) found.Add(furniture);
        }

        if (IsOpen) _withBag = found;

        return found;
    }

    /// <summary>Whether furniture of this kind has the button (Config_FurnitureFunc id) in its row.</summary>
    public static bool HasButton(ConfigManager config, int furnitureConfigId, int button)
    {
        if (IsOpen && _buttons.TryGetValue(furnitureConfigId, out var kept)) return kept.Contains(button);

        var buttons = new HashSet<int>();

        if (config._Config_Furniture_Dict.TryGetValue(furnitureConfigId, out var row) && row?.FurnitureFunc is { } funcs)
        {
            for (var i = 0; i < funcs.Count; i++) buttons.Add(funcs[i]);
        }

        if (IsOpen) _buttons[furnitureConfigId] = buttons;

        return buttons.Contains(button);
    }

    internal readonly struct Pass : IDisposable
    {
        public void Dispose()
        {
            if (--_depth == 0) Drop();
        }
    }
}
