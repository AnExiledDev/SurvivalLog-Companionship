using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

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

/// <summary>A marked bench: what she was making, and how many of each item on it are hers. Hers is null when all of it is.</summary>
public sealed record MarkedBench(int ProductId, IReadOnlyDictionary<int, int>? Hers);

/// <summary>A stack on a bench.</summary>
public readonly record struct BenchStack(long Id, int ItemId, int Count);

/// <summary>
/// Her crafts as marks in the save, one for each bench. A load or a trip stops every craft: the game sets the bench
/// back to idle and leaves what was on it. The marks tell her which benches to clear, or they would stay full and she
/// would never use them again. Each load also gives the benches new ids, so the marks are moved to them.
/// A mark is "bench_product" while she crafts, when everything on the bench is hers. Once the craft was stopped you can
/// put your own things there, so the mark also gets what is hers, as "item x count" pairs: "54_2400_100x3-101x2".
/// </summary>
public static class CraftMarks
{
    public const string Prefix = "Companionship_Making_";

    public static string Of(long benchId, int productId) =>
        string.Create(CultureInfo.InvariantCulture, $"{Prefix}{benchId}_{productId}");

    public static string Of(long benchId, MarkedBench bench) =>
        bench.Hers is { } hers
            ? Of(benchId, bench.ProductId) + "_" + string.Join("-", hers.OrderBy(item => item.Key).Select(item => string.Create(CultureInfo.InvariantCulture, $"{item.Key}x{item.Value}")))
            : Of(benchId, bench.ProductId);

    public static bool IsMark(string tag) => tag.StartsWith(Prefix, StringComparison.Ordinal);

    /// <summary>The marked benches by the ids they have now. A bench that is gone, or a mark that can't be read, is left out.</summary>
    public static IReadOnlyDictionary<long, MarkedBench> Follow(IEnumerable<string> tags, Func<long, long?> newId)
    {
        var benches = new Dictionary<long, MarkedBench>();

        foreach (var tag in tags)
        {
            if (!IsMark(tag)) continue;

            var parts = tag.Substring(Prefix.Length).Split('_');

            if (parts.Length is not (2 or 3) || !TryNumber(parts[0], out var oldId) || !TryInt(parts[1], out var productId)) continue;

            var hers = parts.Length == 3 ? Counts(parts[2]) : null;

            if (parts.Length == 3 && hers == null) continue;

            if (newId(oldId) is { } id) benches[id] = new MarkedBench(productId, hers);
        }

        return benches;
    }

    /// <summary>How many of each item the stacks hold together.</summary>
    public static IReadOnlyDictionary<int, int> CountOf(IEnumerable<BenchStack> stacks) =>
        stacks.Where(stack => stack.Count > 0).GroupBy(stack => stack.ItemId).ToDictionary(group => group.Key, group => group.Sum(stack => stack.Count));

    /// <summary>
    /// What she takes off the bench: her count of each item and no more. Whole stacks come first, and a stack you added
    /// to is split. With hers null, everything is hers.
    /// </summary>
    public static IReadOnlyList<BenchStack> ToTake(IReadOnlyList<BenchStack> stacks, IReadOnlyDictionary<int, int>? hers)
    {
        if (hers == null) return stacks;

        var take = new List<BenchStack>();
        var left = new Dictionary<int, int>(hers);
        var split = new List<BenchStack>();

        foreach (var stack in stacks.OrderByDescending(stack => stack.Count))
        {
            var want = left.TryGetValue(stack.ItemId, out var count) ? count : 0;

            if (stack.Count > want)
            {
                split.Add(stack);
                continue;
            }

            take.Add(stack);
            left[stack.ItemId] = want - stack.Count;
        }

        foreach (var stack in split)
        {
            var want = left.TryGetValue(stack.ItemId, out var count) ? Math.Min(count, stack.Count) : 0;

            if (want <= 0) continue;

            take.Add(stack with { Count = want });
            left[stack.ItemId] -= want;
        }

        return take;
    }

    /// <summary>What is still hers on the bench after some of it was taken off.</summary>
    public static IReadOnlyDictionary<int, int> After(IReadOnlyDictionary<int, int> hers, IReadOnlyDictionary<int, int> taken) =>
        hers.Select(item => (item.Key, Left: item.Value - (taken.TryGetValue(item.Key, out var count) ? count : 0)))
            .Where(item => item.Left > 0)
            .ToDictionary(item => item.Key, item => item.Left);

    /// <summary>
    /// A craft she started since the load is ready when the bench waits for someone to take it, and the bench stops
    /// being hers when it is idle again. A bench from before the load is idle with her things on it. When they are
    /// gone or it is making something, you have used it since. IsMarked turns false when you start a craft on her bench.
    /// </summary>
    public static HerBenchNow Now(bool isFromBeforeLoad, bool isMarked, bool isIdle, bool isMaking, bool holdsHers)
    {
        if (isFromBeforeLoad) return isIdle && holdsHers ? HerBenchNow.ToClear : HerBenchNow.NotHers;

        if (isIdle || !isMarked) return HerBenchNow.NotHers;

        return isMaking ? HerBenchNow.Busy : HerBenchNow.ToClear;
    }

    /// <summary>"100x3-101x2" as counts by item, or null when it can't be read.</summary>
    private static IReadOnlyDictionary<int, int>? Counts(string text)
    {
        var counts = new Dictionary<int, int>();

        foreach (var pair in text.Split('-'))
        {
            var parts = pair.Split('x');

            if (parts.Length != 2 || !TryInt(parts[0], out var itemId) || !TryInt(parts[1], out var count) || count == 0) return null;

            counts[itemId] = count;
        }

        return counts;
    }

    private static bool TryInt(string text, out int number) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number);

    private static bool TryNumber(string text, out long number) =>
        long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number);
}
