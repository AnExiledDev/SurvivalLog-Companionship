using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>Pause chores on Today and Take a break in the click menu: when each one ends and what it says.</summary>
public sealed class PauseTests
{
    private const long Day = 86400;

    /// <summary>Day 4 at 14:20, the time the mockup shows.</summary>
    private static readonly long Afternoon = 4 * Day + 14 * 3600 + 20 * 60;

    [Fact]
    public void TwoHoursEndsTwoHoursLater()
    {
        var pause = new Pause();

        pause.Start(PauseFor.TwoHours, Afternoon);

        Assert.Equal("until 16:20", pause.Text(Afternoon, false));
        Assert.True(pause.IsPausedAt(Afternoon + 2 * 3600 - 1));
        Assert.False(pause.IsPausedAt(Afternoon + 2 * 3600));
    }

    [Fact]
    public void TwoHoursLateAtNightSaysTomorrow()
    {
        var pause = new Pause();
        var lateNight = 4 * Day + 23 * 3600 + 30 * 60;

        pause.Start(PauseFor.TwoHours, lateNight);

        Assert.Equal("until 01:30 tomorrow", pause.Text(lateNight, false));
    }

    [Fact]
    public void UntilTomorrowEndsAtSixNextMorning()
    {
        var pause = new Pause();
        var nextMorning = 5 * Day + 6 * 3600;

        pause.Start(PauseFor.Tomorrow, Afternoon);

        Assert.Equal("until 06:00 tomorrow", pause.Text(Afternoon, false));
        Assert.True(pause.IsPausedAt(nextMorning - 1));
        Assert.False(pause.IsPausedAt(nextMorning));
    }

    [Fact]
    public void UntilTomorrowJustAfterMidnightStillWaitsForTheNextMorning()
    {
        var pause = new Pause();
        var pastMidnight = 5 * Day + 10 * 60;

        pause.Start(PauseFor.Tomorrow, pastMidnight);

        Assert.True(pause.IsPausedAt(5 * Day + 6 * 3600));
        Assert.Equal("until 06:00 tomorrow", pause.Text(pastMidnight, false));
    }

    [Fact]
    public void UntilISayLastsUntilResume()
    {
        var pause = new Pause();

        pause.Start(PauseFor.UntilISay, Afternoon);

        Assert.True(pause.IsPausedAt(Afternoon + 30 * Day));
        Assert.Equal("until you say", pause.Text(Afternoon, false));

        pause.Resume();

        Assert.False(pause.IsPausedAt(Afternoon));
        Assert.Equal("", pause.Text(Afternoon, false));
    }

    [Fact]
    public void AnEndedPauseStaysEndedWhenTheClockGoesBack()
    {
        var pause = new Pause();

        pause.Start(PauseFor.TwoHours, Afternoon);
        pause.IsPausedAt(Afternoon + 3 * 3600);

        // Loading an earlier save puts the clock back; the pause is over and must not come back.
        Assert.False(pause.IsPausedAt(Afternoon));
    }

    [Fact]
    public void ChineseText()
    {
        var pause = new Pause();

        pause.Start(PauseFor.TwoHours, Afternoon);

        Assert.Equal("到 16:20", pause.Text(Afternoon, true));
    }
}
