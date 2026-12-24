using System;
using System.Collections.Generic;
using System.Linq;

namespace Companionship.Core;

/// <summary>An item in a storage with mold: whether it is moldy itself, and the cells it covers.</summary>
public sealed record MoldItem(long Id, bool IsMoldy, IReadOnlyList<(int X, int Y)> Cells);

/// <summary>
/// What she does in a storage with mold, given how much spray there is. Cleaning a moldy item costs ItemCost charges.
/// Spraying an empty cell costs 1 and also clears the empty cells within Radius steps of it. A cell can only be
/// sprayed when nothing covers it, so she moves food off moldy cells, but only when there is spray left for those
/// cells. Without that check the food would go to the shopping bags and the cells would stay moldy.
/// </summary>
public sealed record SprayPlan(IReadOnlyList<long> Clean, IReadOnlyList<long> Move, bool SpraysCells)
{
    /// <summary>False when there isn't enough spray to do anything here.</summary>
    public bool HasWork => Clean.Count > 0 || SpraysCells;

    public static SprayPlan Make(IReadOnlyCollection<(int X, int Y)> mold, IReadOnlyList<MoldItem> items, int charges, int itemCost, int radius, bool cleansFood)
    {
        var moldy = new HashSet<(int X, int Y)>(mold);
        var free = new HashSet<(int X, int Y)>(moldy.Except(items.SelectMany(item => item.Cells)));
        var clean = new List<long>();
        var move = new List<long>();
        var left = charges;

        bool TryFree(MoldItem item, int cost)
        {
            var under = item.Cells.Where(moldy.Contains).ToList();

            if (under.Count == 0) return false;

            var freed = new HashSet<(int X, int Y)>(free.Concat(under));

            if (Sprays(freed, radius) + cost > left) return false;

            free = freed;
            move.Add(item.Id);

            return true;
        }

        foreach (var item in items.Where(item => !item.IsMoldy)) TryFree(item, 0);

        if (cleansFood)
        {
            foreach (var item in items.Where(item => item.IsMoldy))
            {
                if (!TryFree(item, itemCost) && Sprays(free, radius) + itemCost > left) continue;

                clean.Add(item.Id);
                left -= itemCost;
            }
        }

        return new SprayPlan(clean, move, free.Count > 0 && charges > 0);
    }

    /// <summary>How many sprays the cells take when she sprays the first one left, row by row, until none are left.</summary>
    public static int Sprays(IEnumerable<(int X, int Y)> cells, int radius)
    {
        var left = cells.OrderBy(cell => cell.Y).ThenBy(cell => cell.X).ToList();
        var sprays = 0;

        while (left.Count > 0)
        {
            var (x, y) = left[0];

            left.RemoveAll(cell => Math.Abs(cell.X - x) + Math.Abs(cell.Y - y) <= Math.Max(0, radius));
            sprays++;
        }

        return sprays;
    }
}
