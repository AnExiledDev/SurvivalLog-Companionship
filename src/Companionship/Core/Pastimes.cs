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

    /// <summary>She goes to a window and looks out.</summary>
    Window,

    /// <summary>She reads a book at a bookshelf.</summary>
    Read,

    /// <summary>She sits on a free sofa, armchair, chair or stool on her floor.</summary>
    Sit,

    /// <summary>She waters or picks at a plant. The plant doesn't change.</summary>
    Plants,

    /// <summary>She looks at a picture or a drawing board.</summary>
    Art,

    /// <summary>She cleans around a cabinet, shelf, sink or bath.</summary>
    Tidy,

    /// <summary>Yoga on a free mat, or a stretch when there is none.</summary>
    Stretch,

    /// <summary>She dances for a bit.</summary>
    Dance,

    /// <summary>She sits down on the floor.</summary>
    SitOnFloor,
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
/// How she picks a pastime and where to go for it. She picks one only when nothing else is due. Chance is the percent
/// of her free thinks she goes somewhere for it. The rest of the time she does one that needs no furniture, right where
/// she is (IsInPlace), so she doesn't just stand there. She does a kind twice in a row only when no other one works.
/// Roll(n) gives a whole number from 0 to n - 1; the game uses a random one, tests a fixed one.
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
    /// How long she waits after a pastime before she thinks again, in game seconds: 1 to 5 game minutes, half a second
    /// to two and a half seconds of real time.
    /// </summary>
    public const int ShortestPause = 60;
    public const int LongestPause = 300;

    /// <summary>
    /// How long she stands still when no pastime started, in game seconds: 10 to 40 game minutes, 5 to 20 seconds of
    /// real time.
    /// </summary>
    public const int ShortestStand = 600;
    public const int LongestStand = 2400;

    /// <summary>
    /// The shortest wait in real seconds. Time runs much faster while you sleep, and a few game minutes would then be
    /// over within a frame.
    /// </summary>
    public const float ShortestRealWait = 0.5f;

    public static readonly IReadOnlyList<PastimeKind> Kinds =
        new[]
        {
            PastimeKind.Walk, PastimeKind.Rest, PastimeKind.Window, PastimeKind.Read, PastimeKind.Sit, PastimeKind.Plants,
            PastimeKind.Art, PastimeKind.Tidy, PastimeKind.Stretch, PastimeKind.Dance, PastimeKind.SitOnFloor,
        };

    /// <summary>The kinds that need no furniture, so she can do them wherever she is.</summary>
    public static bool IsInPlace(PastimeKind kind) => kind is PastimeKind.Stretch or PastimeKind.Dance or PastimeKind.SitOnFloor;

    public static Setting SettingOf(PastimeKind kind) => kind switch
    {
        PastimeKind.Walk => Settings.PastimeWalk,
        PastimeKind.Rest => Settings.PastimeRest,
        PastimeKind.Window => Settings.PastimeWindow,
        PastimeKind.Read => Settings.PastimeRead,
        PastimeKind.Sit => Settings.PastimeSit,
        PastimeKind.Plants => Settings.PastimePlants,
        PastimeKind.Art => Settings.PastimeArt,
        PastimeKind.Tidy => Settings.PastimeTidy,
        PastimeKind.Stretch => Settings.PastimeStretch,
        PastimeKind.Dance => Settings.PastimeDance,
        PastimeKind.SitOnFloor => Settings.PastimeSitOnFloor,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    /// <summary>True when the setting is one of the pastime settings.</summary>
    public static bool IsPastimeSetting(Setting setting) => setting.Section == Settings.PastimesOn.Section;

    /// <summary>True when she may still do a pastime of this kind with the settings as they are.</summary>
    public static bool IsAllowed(PastimeKind kind, ISettings settings) => settings.IsOn(Settings.PastimesOn) && settings.IsOn(SettingOf(kind));

    /// <summary>
    /// What she tries now: the kinds in a random order, and whether she stays where she is for it. The one
    /// she did last comes at the end, for when nothing else works. No kinds means they are all off.
    /// </summary>
    public static PastimeOrder Order(ISettings settings, PastimeKind? last, Func<int, int> roll)
    {
        var kinds = Kinds.Where(kind => IsAllowed(kind, settings)).ToList();

        if (kinds.Count == 0) return new PastimeOrder(kinds, false);

        var staysPut = roll(100) >= settings.Number(Settings.PastimeChance);

        // With nothing on that she can do on the spot, she goes somewhere after all.
        if (staysPut && !kinds.Any(IsInPlace)) staysPut = false;

        if (staysPut) kinds.RemoveAll(kind => !IsInPlace(kind));

        var order = Shuffle(kinds.Where(kind => kind != last).ToList(), roll);

        if (last is { } again && kinds.Contains(again)) order.Add(again);

        return new PastimeOrder(order, staysPut);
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

    /// <summary>How long she waits after a pastime, in game seconds, picked fresh each time.</summary>
    public static int PauseAfter(Func<int, int> roll) => ShortestPause + roll(LongestPause - ShortestPause + 1);

    /// <summary>How long she stands still when no pastime started, in game seconds, picked fresh each time.</summary>
    public static int StandFor(Func<int, int> roll) => ShortestStand + roll(LongestStand - ShortestStand + 1);

    /// <summary>
    /// Where her think timer has to be so she thinks in this many game seconds, unless she was going to sooner. The
    /// timer counts real seconds at normal speed: the game divides its hour between thinks by TimeScale (30 seconds at
    /// 120, 15 at 240), so the wait is divided by it too. Any wait at all is at least ShortestRealWait.
    /// </summary>
    public static float TimerFor(float current, float thinkTime, int gameSeconds, int timeScale) =>
        Math.Max(current, thinkTime - (gameSeconds <= 0 ? 0f : Math.Max(ShortestRealWait, gameSeconds / (float)Math.Max(1, timeScale))));

    private static bool IsNear(FloorSpot spot, FloorSpot? other, float distance) => other is { } place && spot.DistanceTo(place) < distance;

    private static List<T> Shuffle<T>(List<T> items, Func<int, int> roll)
    {
        for (var i = items.Count - 1; i > 0; i--)
        {
            var j = roll(i + 1);

            (items[i], items[j]) = (items[j], items[i]);
        }

        return items;
    }
}

/// <summary>The kinds of pastime to try, first one first, and whether she stays where she is for it.</summary>
public sealed record PastimeOrder(IReadOnlyList<PastimeKind> Kinds, bool StaysPut);

/// <summary>Her turns at a pastime, remembering the last one so she does something else next.</summary>
public sealed class PastimeTurns
{
    public PastimeKind? Last { get; private set; }

    /// <summary>
    /// Starts a pastime for this turn, or gives null when none started. Start is asked for one kind after another
    /// until one starts, so the house is only looked over for kinds she gets to. It also gets whether she stays put.
    /// </summary>
    public PastimeKind? Next(ISettings settings, Func<int, int> roll, Func<PastimeKind, bool, bool> start)
    {
        var order = Pastimes.Order(settings, Last, roll);

        Last = null;

        foreach (var kind in order.Kinds)
        {
            if (!start(kind, order.StaysPut)) continue;

            Last = kind;

            break;
        }

        return Last;
    }
}
