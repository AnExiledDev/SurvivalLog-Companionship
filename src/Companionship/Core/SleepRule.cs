using System.Collections.Generic;

namespace Companionship.Core;

public enum SleepKind
{
    None,

    /// <summary>The night's sleep: the bed's Sleep button, six game hours.</summary>
    Sleep,

    /// <summary>The bed's Nap button.</summary>
    Nap,
}

/// <summary>One bed she could use. IsDouble is a double bed. IsFree is false while someone else is in it.</summary>
public sealed record BedSpot(long Id, bool IsDouble, bool IsFree, bool IsOnHerFloor);

/// <summary>
/// When she sleeps and where. She sleeps once a night, from 22:00, and naps when her Stamina drops under NapBelow.
/// With ShareBed on she takes the other side of a double bed, and with no double bed a free bed on her floor. With
/// ShareBed off she leaves the double beds to you. With no bed she sleeps where she stands.
/// </summary>
public static class SleepRule
{
    public const int NightStartsAt = 22;
    public const int NightEndsAt = 6;

    private const long Hour = 3600;

    public static bool IsNight(long now)
    {
        var hour = (now % GameClock.Day + GameClock.Day) % GameClock.Day / Hour;

        return hour >= NightStartsAt || hour < NightEndsAt;
    }

    /// <summary>Which night this is: the night from 22:00 to 06:00 counts as the day it started on.</summary>
    public static long NightOf(long now)
    {
        var sinceMorning = now - NightEndsAt * Hour;

        return sinceMorning >= 0 ? sinceMorning / GameClock.Day : -1;
    }

    /// <summary>
    /// When she last went to bed, once a save has loaded. A save from before that is one where she hasn't been to bed
    /// yet, so it is forgotten and she sleeps that night.
    /// </summary>
    public static long? BedtimeAfterLoad(long? wentToBedAt, long now) => wentToBedAt <= now ? wentToBedAt : null;

    /// <summary>What she should do now. SleptNight is the night she last went to bed for, or null.</summary>
    public static SleepKind Want(long now, int stamina, long? sleptNight, ISettings settings)
    {
        if (IsNight(now) && sleptNight != NightOf(now)) return SleepKind.Sleep;

        return stamina < settings.Number(Settings.SleepNapBelow) ? SleepKind.Nap : SleepKind.None;
    }

    /// <summary>
    /// What a bed button is, from the effect of its first action: every bed has its own Sleep and Nap buttons, all on
    /// a few sleep effects. "Action/Sleep_1Hour" is a nap and any other "Action/Sleep_" a sleep.
    /// </summary>
    public static SleepKind KindOf(string? effectName)
    {
        if (effectName == null || !effectName.StartsWith("Action/Sleep_", System.StringComparison.Ordinal)) return SleepKind.None;

        return effectName.StartsWith("Action/Sleep_1Hour", System.StringComparison.Ordinal) ? SleepKind.Nap : SleepKind.Sleep;
    }

    /// <summary>
    /// The bed she goes to, or null to sleep where she stands. When you share, it is the double bed you are in, or the
    /// first double bed when you aren't in one.
    /// </summary>
    public static BedSpot? Bed(IReadOnlyList<BedSpot> beds, ISettings settings)
    {
        var isSharing = settings.IsOn(Settings.SleepShareBed);
        BedSpot? shared = null;
        BedSpot? free = null;

        foreach (var bed in beds)
        {
            if (isSharing && bed.IsDouble)
            {
                if (!bed.IsFree) return bed;

                shared ??= bed;
            }

            if (free == null && bed.IsFree && bed.IsOnHerFloor && (isSharing || !bed.IsDouble)) free = bed;
        }

        return shared ?? free;
    }
}
