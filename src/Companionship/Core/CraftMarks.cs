using System;
using System.Collections.Generic;
using System.Globalization;

namespace Companionship.Core;

/// <summary>What she does about a bench she started.</summary>
public enum HerBenchNow
{
    /// <summary>Still making it.</summary>
    Busy,

    /// <summary>There is something on it for her to take off.</summary>
    ToClear,

    /// <summary>It isn't hers any more.</summary>
    NotHers,
}

/// <summary>
/// Her crafts as marks in the save, one for each bench. A load or a trip stops every craft: the game sets the bench
/// back to idle and leaves what was on it. The marks tell her which benches to clear, or they would stay full and she
/// would never use them again. Each load also gives the benches new ids, so the marks are moved to them.
/// </summary>
public static class CraftMarks
{
    public const string Prefix = "Companionship_Making_";

    public static string Of(long benchId, int productId) =>
        string.Create(CultureInfo.InvariantCulture, $"{Prefix}{benchId}_{productId}");

    public static bool IsMark(string tag) => tag.StartsWith(Prefix, StringComparison.Ordinal);

    /// <summary>The marked benches by the ids they have now. A bench that is gone, or a mark that can't be read, is left out.</summary>
    public static IReadOnlyDictionary<long, int> Follow(IEnumerable<string> tags, Func<long, long?> newId)
    {
        var benches = new Dictionary<long, int>();

        foreach (var tag in tags)
        {
            if (!IsMark(tag)) continue;

            var parts = tag.Substring(Prefix.Length).Split('_');

            if (parts.Length != 2 || !TryNumber(parts[0], out var oldId) || !TryNumber(parts[1], out var productId) || productId > int.MaxValue) continue;

            if (newId(oldId) is { } id) benches[id] = (int)productId;
        }

        return benches;
    }

    /// <summary>
    /// A craft she started since the load is ready when the bench waits for someone to take it, and the bench stops
    /// being hers when it is idle again. A bench from before the load is idle with her things on it. When it is empty
    /// or making something, you have used it since. IsMarked turns false when you start a craft on her bench.
    /// </summary>
    public static HerBenchNow Now(bool isFromBeforeLoad, bool isMarked, bool isIdle, bool isMaking, bool holdsAnything)
    {
        if (isFromBeforeLoad) return isIdle && holdsAnything ? HerBenchNow.ToClear : HerBenchNow.NotHers;

        if (isIdle || !isMarked) return HerBenchNow.NotHers;

        return isMaking ? HerBenchNow.Busy : HerBenchNow.ToClear;
    }

    private static bool TryNumber(string text, out long number) =>
        long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number);
}
