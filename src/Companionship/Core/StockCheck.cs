using System;
using System.Collections.Generic;
using ExiledToolkit;

namespace Companionship.Core;

/// <summary>
/// Craft's Keep in stock list against what tagged storage holds. An item is low when storage has fewer than the
/// list asks for, and Low says how many are missing, in the list's order. The click menu's Craft what's low row and
/// Craft's due checks both read it, so they always agree.
/// </summary>
public static class StockCheck
{
    public static IReadOnlyList<ItemCount> Low(IReadOnlyList<ItemCount> wants, Func<int, int> have)
    {
        var low = new List<ItemCount>();
        var seen = new HashSet<int>();

        foreach (var want in wants)
        {
            if (want.Count <= 0 || !seen.Add(want.Id)) continue;

            var missing = want.Count - Math.Max(0, have(want.Id));

            if (missing > 0) low.Add(new ItemCount(want.Id, missing));
        }

        return low;
    }

    /// <summary>
    /// Where a new one of an item goes, for the panel: the best tagged storage, or "" with the first tag the item has
    /// when no storage is tagged for it (0 when it has no tags at all).
    /// </summary>
    public static ItemPlace Place(int have, string? bestStorage, IReadOnlyList<int> tags) =>
        bestStorage is { Length: > 0 } name ? new ItemPlace(have, name, 0) : new ItemPlace(have, "", tags.Count > 0 ? tags[0] : 0);
}
