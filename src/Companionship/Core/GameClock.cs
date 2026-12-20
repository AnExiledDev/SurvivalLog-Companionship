namespace Companionship.Core;

/// <summary>
/// The game clock as GameTimeManager.GetTotalSeconds gives it: the day times 86400 plus the seconds into that day.
/// </summary>
public static class GameClock
{
    public const long Day = 86400;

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
        var when = day == today ? HerTexts.Today.Say(isChinese, time)
            : day == today - 1 ? HerTexts.Yesterday.Say(isChinese, time)
            : HerTexts.OnDay.Say(isChinese, day, time);

        return detail == "" ? when : HerTexts.WithDetail.Say(isChinese, when, detail);
    }
}
