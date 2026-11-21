using System.Collections.Generic;
using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>A job that can't start must not stop her doing the jobs behind it.</summary>
public sealed class FailedJobsTests
{
    private static readonly IReadOnlyList<UpNextRow> Rows = new[]
    {
        Row("entrance", UpNextGroup.Now),
        Row("window", UpNextGroup.Due),
        Row("water", UpNextGroup.Due),
        Row("planks", UpNextGroup.Waiting),
    };

    [Fact]
    public void SheTakesTheFirstDueRow()
    {
        Assert.Equal("window", new FailedJobs().Next(Rows, 1000)?.Key);
    }

    [Fact]
    public void AFailedJobIsPassedOverForAnHour()
    {
        var failed = new FailedJobs();

        failed.Failed("window", 1000);

        Assert.Equal("water", failed.Next(Rows, 1000 + 3599)?.Key);
        Assert.Equal("window", failed.Next(Rows, 1000 + 3600)?.Key);
    }

    [Fact]
    public void WhenEveryDueJobFailedSheDoesNothing()
    {
        var failed = new FailedJobs();

        failed.Failed("window", 1000);
        failed.Failed("water", 1000);

        Assert.Null(failed.Next(Rows, 1500));
    }

    [Fact]
    public void ADoneJobIsNoLongerPassedOver()
    {
        var failed = new FailedJobs();

        failed.Failed("window", 1000);
        failed.Done("window");

        Assert.Equal("window", failed.Next(Rows, 1500)?.Key);
    }

    [Fact]
    public void AClockThatWentBackDoesNotKeepItPassedOver()
    {
        var failed = new FailedJobs();

        failed.Failed("window", 5000);

        Assert.Equal("window", failed.Next(Rows, 1000)?.Key);
    }

    private static UpNextRow Row(string key, UpNextGroup group) =>
        new(new JobCheck(30, key, group == UpNextGroup.Waiting ? JobState.Waiting : JobState.Due, "", "", ""), group, false);
}
