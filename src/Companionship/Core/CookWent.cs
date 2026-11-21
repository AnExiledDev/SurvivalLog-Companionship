using System.Collections.Generic;
using ExiledToolkit;

namespace Companionship.Core;

/// <summary>Turns a put into tagged storage into the job's Went entries, with why a part went to a shopping bag.</summary>
public static class CookWent
{
    /// <summary>One entry per storage or bag that got some. What stayed where it was (Waiting) is not listed.</summary>
    public static IReadOnlyList<WentEntry> From(TaggedPut.Result result, int itemId, string what, string icon, bool isChinese)
    {
        var went = new List<WentEntry>();

        foreach (var part in result.Parts)
        {
            if (part.Count <= 0 || part.Where == TaggedPut.Where.Waiting) continue;

            var isBag = part.Where == TaggedPut.Where.ShoppingBag;
            var storage = isBag ? "" : part.Name;
            var why = isBag ? BagWhy(result.Reason, isChinese) : "";

            went.Add(new WentEntry(0, "", 0, itemId, part.Count, what, icon, storage, why));
        }

        return went;
    }

    private static string BagWhy(TaggedPut.Reason reason, bool isChinese) =>
        (reason == TaggedPut.Reason.TaggedStorageFull ? KitchenTexts.TaggedStorageFull : KitchenTexts.NoTaggedStorage).Pick(isChinese);
}
