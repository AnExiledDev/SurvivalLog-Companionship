using ExiledToolkit.Kit;

namespace Companionship.Core;

/// <summary>
/// The game clock as GameTimeManager.GetTotalSeconds gives it: the day times 86400 plus the seconds into that day.
/// </summary>
public static class GameClock
{
    public const long Day = 86400;

    public static readonly Phrase Today = new("Today {0}", "今天 {0}");
    public static readonly Phrase Yesterday = new("Yesterday {0}", "昨天 {0}");
    public static readonly Phrase OnDay = new("Day {0} {1}", "第 {0} 天 {1}");
    public static readonly Phrase WithDetail = new("{0}, {1}", "{0}，{1}");

    public static int DayOf(long total) => (int)(total / Day);

    /// <summary>The time of day, 24 hours, as the game's clock shows it.</summary>
    public static string Time(long total)
    {
        var seconds = (total % Day + Day) % Day;

        return $"{seconds / 3600:00}:{seconds % 3600 / 60:00}";
    }

    /// <summary>"Today 06:05", "Yesterday 17:15" or "Day 3 09:30", then ", detail" when there is one.</summary>
    public static string When(int day, string time, int today, string detail, bool isChinese)
    {
        var when = day == today ? Today.Say(isChinese, time)
            : day == today - 1 ? Yesterday.Say(isChinese, time)
            : OnDay.Say(isChinese, day, time);

        return detail == "" ? when : WithDetail.Say(isChinese, when, detail);
    }
}
