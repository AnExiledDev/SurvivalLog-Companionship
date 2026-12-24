using System.Collections.Generic;
using System.Linq;

namespace Companionship.Core;

/// <summary>
/// One storage tagged for an item: its cells, and the stacks of that item it holds. A material rack has rows for cells,
/// one for each item, and takes any amount of an item it has a row for.
/// </summary>
public sealed record StorageSpace(bool IsRack, int UsedCells, int TotalCells, IReadOnlyList<int> Stacks);

/// <summary>
/// Whether tagged storage has room for one more of an item. The game can check that only for an item that exists, so
/// this goes by free cells and by stacks that aren't full. An item that takes several cells may still not fit.
/// </summary>
public static class StorageRoom
{
    public static bool HasRoom(IEnumerable<StorageSpace> tagged, int stackLimit) =>
        tagged.Any(space => space.UsedCells < space.TotalCells || space.Stacks.Any(count => space.IsRack || count < stackLimit));
}
