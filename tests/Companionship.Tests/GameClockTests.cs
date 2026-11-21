using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>The "Last:" line on each job and the times in Where things went.</summary>
public sealed class GameClockTests
{
    [Fact]
    public void TimeIsTheClockOfThatDay()
    {
        Assert.Equal("06:05", GameClock.Time(3 * GameClock.Day + 6 * 3600 + 5 * 60));
        Assert.Equal(3, GameClock.DayOf(3 * GameClock.Day + 6 * 3600));
    }

    [Fact]
    public void LastDoneSaysTodayYesterdayOrTheDay()
    {
        Assert.Equal("Today 14:12, Tomato x4", GameClock.When(5, "14:12", 5, "Tomato x4", false));
        Assert.Equal("Yesterday 17:15", GameClock.When(4, "17:15", 5, "", false));
        Assert.Equal("Day 2 09:30", GameClock.When(2, "09:30", 5, "", false));
        Assert.Equal("今天 14:12，番茄 x4", GameClock.When(5, "14:12", 5, "番茄 x4", true));
    }
}
