using System;
using System.Collections.Generic;
using System.Linq;

namespace Companionship.Core;

/// <summary>
/// When a farm job is due. Water goes once a day at the hour you picked, so a dry planter waits for that hour. Weeds,
/// pests and harvest go as soon as a planter needs it, or once a day for every planter at once.
/// </summary>
public static class FarmDue
{
    public const string OnceADay = "OnceADay";

    private const int SecondsPerDay = 86400;
    private const int SecondsPerHour = 3600;

    /// <summary>The hour of the day she waters at for the Water When setting.</summary>
    public static int WaterHour(string when) => when switch
    {
        "Noon" => 12,
        "Evening" => 18,
        _ => 6,
    };

    /// <summary>The hour of the day for the game's total seconds.</summary>
    public static int HourOf(long totalSeconds) => (int)(totalSeconds % SecondsPerDay / SecondsPerHour);

    /// <summary>A dry planter is due once the water hour has come today, and waits for it before then.</summary>
    public static bool IsWaterTime(string when, int hour) => hour >= WaterHour(when);
}

/// <summary>
/// Once a day, for every planter at once. The first time on a day that any planter needs the job, the pass takes
/// note of every planter that needs it then. Those planters are due until they're done. A planter that needs it later
/// that day waits for the next day's pass. One pass per job.
/// </summary>
public sealed class DailyPass
{
    private int _day = -1;
    private HashSet<string> _keys = new();

    /// <summary>The planters due now. Day is the game's day number; needNow is every planter that needs the job now.</summary>
    public IReadOnlyList<string> Due(int day, IReadOnlyCollection<string> needNow)
    {
        if (day != _day && needNow.Count > 0)
        {
            _day = day;
            _keys = new HashSet<string>(needNow, StringComparer.Ordinal);
        }

        if (day != _day) return Array.Empty<string>();

        return needNow.Where(_keys.Contains).ToList();
    }
}
