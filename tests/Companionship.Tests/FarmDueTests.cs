using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>
/// When a farm job is due decides whether she walks over at all. Water at the wrong hour or a once a day pass that
/// keeps growing turns her into the busy work the When settings were meant to stop.
/// </summary>
public class FarmDueTests
{
    [Theory]
    [InlineData("Morning", 6)]
    [InlineData("Noon", 12)]
    [InlineData("Evening", 18)]
    public void EachWaterChoiceHasItsHour(string when, int hour)
    {
        Assert.Equal(hour, FarmDue.WaterHour(when));
    }

    [Fact]
    public void WaterWaitsForItsHour()
    {
        Assert.False(FarmDue.IsWaterTime("Noon", 11));
        Assert.True(FarmDue.IsWaterTime("Noon", 12));
        Assert.True(FarmDue.IsWaterTime("Noon", 23));
    }

    [Fact]
    public void HourComesFromTheSecondsIntoTheDay()
    {
        Assert.Equal(13, FarmDue.HourOf(3 * 86400 + 13 * 3600 + 59));
    }

    [Fact]
    public void DailyPassTakesEveryPlanterThatNeedsItAtFirst()
    {
        var pass = new DailyPass();

        Assert.Equal(new[] { "a", "b" }, pass.Due(1, new[] { "a", "b" }));
    }

    [Fact]
    public void APlanterThatNeedsItLaterWaitsForTomorrow()
    {
        var pass = new DailyPass();

        pass.Due(1, new[] { "a" });

        Assert.Equal(new[] { "a" }, pass.Due(1, new[] { "a", "b" }));
        Assert.Equal(new[] { "a", "b" }, pass.Due(2, new[] { "a", "b" }));
    }

    [Fact]
    public void ADonePlanterLeavesThePass()
    {
        var pass = new DailyPass();

        pass.Due(1, new[] { "a", "b" });

        Assert.Equal(new[] { "b" }, pass.Due(1, new[] { "b" }));
    }

    [Fact]
    public void ADayWithNothingToDoStillOpensWhenSomethingShowsUp()
    {
        var pass = new DailyPass();

        Assert.Empty(pass.Due(1, Array.Empty<string>()));
        Assert.Equal(new[] { "c" }, pass.Due(1, new[] { "c" }));
    }
}
