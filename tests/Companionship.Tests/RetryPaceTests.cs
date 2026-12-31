using System.Linq;
using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

public class RetryPaceTests
{
    [Fact]
    public void Failures_in_a_row_wait_longer_each_time_up_to_the_longest()
    {
        var pace = new RetryPace();

        Assert.Equal(new[] { 0, 60, 120, 240, 480, 960, 1800, 1800 }, Enumerable.Range(0, 8).Select(_ => pace.Failed()));
    }

    [Fact]
    public void Chores_never_wait_long()
    {
        var pace = new RetryPace();

        Assert.Equal(new[] { 0, 60, 120, 120 }, Enumerable.Range(0, 4).Select(_ => pace.Failed(RetryPace.LongestChoreWait)));
    }

    [Fact]
    public void Something_stopped_on_purpose_is_not_a_failure()
    {
        var pace = new RetryPace();

        for (var i = 0; i < 5; i++) Assert.Equal(0, pace.Ended(ranToEnd: false, hasFailed: false));

        Assert.Equal(0, pace.Ended(ranToEnd: false, hasFailed: true));
        Assert.Equal(60, pace.Ended(ranToEnd: false, hasFailed: true));

        pace.Ended(ranToEnd: true, hasFailed: false);

        Assert.Equal(0, pace.Ended(ranToEnd: false, hasFailed: true));
    }

    [Fact]
    public void Something_that_works_starts_the_count_over()
    {
        var pace = new RetryPace();

        pace.Failed();
        pace.Failed();
        pace.Worked();

        Assert.Equal(0, pace.Failed());
    }

    [Fact]
    public void A_very_long_run_of_failures_still_waits_the_longest()
    {
        var pace = new RetryPace();

        Assert.Equal(RetryPace.LongestWait, Enumerable.Range(0, 200).Select(_ => pace.Failed()).ToList().Last());
    }
}
