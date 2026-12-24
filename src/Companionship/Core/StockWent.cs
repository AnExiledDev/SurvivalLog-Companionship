using System.Collections.Generic;
using System.Linq;
using ExiledToolkit;

namespace Companionship.Core;

/// <summary>
/// Turns what the Toolkit's tagged storage did with an item into Where things went rows. A part that went into
/// storage names it; a part that went into a shopping bag says why. A part still waiting for room went nowhere, so it
/// gets no row.
/// </summary>
public static class StockWent
{
    public static IReadOnlyList<WentEntry> From(TaggedPut.Result result, int itemId, string what, string icon, string bagWhy) =>
        result.Parts
            .Where(part => part.Count > 0 && part.Where != TaggedPut.Where.Waiting)
            .Select(part => part.Where == TaggedPut.Where.Stored
                ? new WentEntry(0, "", 0, itemId, part.Count, what, icon, part.Name, "")
                : new WentEntry(0, "", 0, itemId, part.Count, what, icon, "", bagWhy))
            .ToList();

    /// <summary>With WaitForRoom, something no storage is tagged for would wait forever, so she doesn't make it. Otherwise it goes in a shopping bag.</summary>
    public static bool HasPlace(bool isStorageTagged, string choice) => isStorageTagged || NoRoom(choice) != TaggedPut.NoRoom.WaitForRoom;

    /// <summary>The Storage When there's no room setting as the Toolkit reads it. Anything but WaitForRoom is a shopping bag.</summary>
    public static TaggedPut.NoRoom NoRoom(string choice) =>
        choice == nameof(TaggedPut.NoRoom.WaitForRoom) ? TaggedPut.NoRoom.WaitForRoom : TaggedPut.NoRoom.ShoppingBag;

    /// <summary>Why it went into a shopping bag, short enough for the end of a Where things went row. Tag is the tag's name.</summary>
    public static string BagWhy(TaggedPut.Reason reason, string tag, bool isChinese) => reason switch
    {
        TaggedPut.Reason.NoTaggedStorage => FarmTexts.NoStorageTagged.Say(isChinese, tag),
        TaggedPut.Reason.TaggedStorageFull => FarmTexts.StorageFull.Say(isChinese, tag),
        _ => "",
    };
}
