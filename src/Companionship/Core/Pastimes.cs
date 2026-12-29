using System;
using System.Collections.Generic;
using System.Linq;

namespace Companionship.Core;

/// <summary>What she does for fun when nothing is due.</summary>
public enum PastimeKind
{
    /// <summary>A walk to another spot in the house.</summary>
    Walk,

    /// <summary>A rest on a free sofa or lounge chair, with its Nap button.</summary>
    Rest,

    /// <summary>She goes and stands at a window.</summary>
    Window,

    /// <summary>She reads a book at a bookshelf.</summary>
    Read,

    /// <summary>She sits on a free sofa, armchair, chair or stool on her floor.</summary>
    Sit,
}

/// <summary>A spot on the floor, seen from above, in metres.</summary>
public readonly record struct FloorSpot(float X, float Z)
{
    public float DistanceTo(FloorSpot other)
    {
        var x = X - other.X;
        var z = Z - other.Z;

        return MathF.Sqrt(x * x + z * z);
    }
}

/// <summary>
/// How she picks a pastime and where to go for it. She picks one only when nothing else is due, and not every time:
/// Chance is the percent of her free thinks she gets up for something. She never does the same kind twice in a row,
/// so with only one kind on she stands still for a turn between them (PastimeTurns). Roll(n) gives a whole number from
/// 0 to n - 1; the game uses a random one, tests a fixed one.
/// </summary>
public static class Pastimes
{
    /// <summary>How close to a door, a bed or the stairs she may stop.</summary>
    public const float KeepClear = 1.5f;

    /// <summary>How far from the bed she walks when she gets out of it.</summary>
    public const float StepAwayDistance = 2f;

    /// <summary>How close to you she may stop.</summary>
    public const float GiveYouRoom = 2f;

    /// <summary>How far a walk has to take her to be worth it.</summary>
    public const float WalkAtLeast = 2.5f;

    /// <summary>
    /// How long she stays put after a pastime before she thinks again, in game seconds: 10 to 40 game minutes, a few
    /// seconds to half a minute of real time.
    /// </summary>
    public const int ShortestPause = 600;
    public const int LongestPause = 2400;

    public static readonly IReadOnlyList<PastimeKind> Kinds =
        new[] { PastimeKind.Walk, PastimeKind.Rest, PastimeKind.Window, PastimeKind.Read, PastimeKind.Sit };

    public static Setting SettingOf(PastimeKind kind) => kind switch
    {
        PastimeKind.Walk => Settings.PastimeWalk,
        PastimeKind.Rest => Settings.PastimeRest,
        PastimeKind.Window => Settings.PastimeWindow,
        PastimeKind.Read => Settings.PastimeRead,
        PastimeKind.Sit => Settings.PastimeSit,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    /// <summary>True when the setting is one of the pastime settings.</summary>
    public static bool IsPastimeSetting(Setting setting) => setting.Section == Settings.PastimesOn.Section;

    /// <summary>True when she may still do a pastime of this kind with the settings as they are.</summary>
    public static bool IsAllowed(PastimeKind kind, ISettings settings) => settings.IsOn(Settings.PastimesOn) && settings.IsOn(SettingOf(kind));

    /// <summary>
    /// The kinds of pastime to try now, in a random order, or none to stay where she is this time. Kinds that have
    /// somewhere to do them are in Possible. The one she did last is left out.
    /// </summary>
    public static IReadOnlyList<PastimeKind> Order(ISettings settings, IReadOnlyCollection<PastimeKind> possible, PastimeKind? last, Func<int, int> roll)
    {
        var order = new List<PastimeKind>();

        if (!settings.IsOn(Settings.PastimesOn)) return order;

        var kinds = Kinds.Where(kind => kind != last && possible.Contains(kind) && settings.IsOn(SettingOf(kind))).ToList();

        if (kinds.Count == 0 || roll(100) >= settings.Number(Settings.PastimeChance)) return order;

        while (kinds.Count > 0)
        {
            var next = roll(kinds.Count);

            order.Add(kinds[next]);
            kinds.RemoveAt(next);
        }

        return order;
    }

    /// <summary>
    /// The spots she may walk to, in the order to try them, as indexes into Spots: none near a door, bed or stairs
    /// (Avoid), none next to you, none where she stands or stopped last time. The order is shuffled so she goes
    /// somewhere different each time.
    /// </summary>
    public static IReadOnlyList<int> WalkSpots(IReadOnlyList<FloorSpot> spots, FloorSpot her, FloorSpot? you, FloorSpot? last,
        IReadOnlyList<FloorSpot> avoid, Func<int, int> roll)
    {
        var open = new List<int>();

        for (var i = 0; i < spots.Count; i++)
        {
            var spot = spots[i];

            if (spot.DistanceTo(her) < WalkAtLeast || IsNear(spot, last, 1f) || IsNear(spot, you, GiveYouRoom)) continue;

            if (avoid.Any(place => spot.DistanceTo(place) < KeepClear)) continue;

            open.Add(i);
        }

        return Shuffle(open, roll);
    }

    /// <summary>
    /// Where she goes when she gets out of bed, as indexes into Spots in the order to try them: the nearest spots far
    /// enough from the bed that you can get to it, and not near another bed, a door or the stairs (Avoid).
    /// </summary>
    public static IReadOnlyList<int> StepAwaySpots(IReadOnlyList<FloorSpot> spots, FloorSpot bed, IReadOnlyList<FloorSpot> avoid)
    {
        return Enumerable.Range(0, spots.Count)
            .Where(i => spots[i].DistanceTo(bed) >= StepAwayDistance && !avoid.Any(place => spots[i].DistanceTo(place) < KeepClear))
            .OrderBy(i => spots[i].DistanceTo(bed))
            .ToList();
    }

    /// <summary>
    /// The seat, shelf or window she uses, from the free ones she can reach. Not the one she used last, unless it is the only one.
    /// Null for none.
    /// </summary>
    public static long? PickFurniture(IReadOnlyList<long> free, long lastUsed, Func<int, int> roll)
    {
        var choices = free.Where(id => id != lastUsed).ToList();

        if (choices.Count == 0) choices = free.ToList();

        return choices.Count == 0 ? null : choices[roll(choices.Count)];
    }

    /// <summary>How long she stays put after a pastime, or after a turn standing still, in game seconds, picked fresh each time.</summary>
    public static int PauseAfter(Func<int, int> roll) => ShortestPause + roll(LongestPause - ShortestPause + 1);

    /// <summary>
    /// Where her think timer has to be so she thinks in this many game seconds, unless she was going to sooner. The
    /// timer counts real seconds at normal speed: the game divides its hour between thinks by TimeScale (30 seconds at
    /// 120, 15 at 240), so the wait is divided by it too.
    /// </summary>
    public static float TimerFor(float current, float thinkTime, int gameSeconds, int timeScale) =>
        Math.Max(current, thinkTime - gameSeconds / (float)Math.Max(1, timeScale));

    private static bool IsNear(FloorSpot spot, FloorSpot? other, float distance) => other is { } place && spot.DistanceTo(place) < distance;

    private static List<int> Shuffle(List<int> items, Func<int, int> roll)
    {
        for (var i = items.Count - 1; i > 0; i--)
        {
            var j = roll(i + 1);

            (items[i], items[j]) = (items[j], items[i]);
        }

        return items;
    }
}

/// <summary>
/// Her turns at a pastime, remembering the last one so she doesn't do it twice in a row. A turn where she stands still
/// clears it, so with only one kind on she does it every other turn.
/// </summary>
public sealed class PastimeTurns
{
    public PastimeKind? Last { get; private set; }

    /// <summary>
    /// Starts a pastime for this turn, or gives null when she stands still. Start is asked for one kind after another
    /// until one starts, so a walk with nowhere to go doesn't cost her the turn.
    /// </summary>
    public PastimeKind? Next(ISettings settings, IReadOnlyCollection<PastimeKind> possible, Func<int, int> roll, Func<PastimeKind, bool> start)
    {
        var order = Pastimes.Order(settings, possible, Last, roll);

        Last = null;

        foreach (var kind in order)
        {
            if (!start(kind)) continue;

            Last = kind;

            break;
        }

        return Last;
    }
}
