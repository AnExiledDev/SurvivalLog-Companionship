using System;
using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>A chore you stop must not rest for an hour like one that failed, whatever the job or the language says.</summary>
public sealed class JobOutcomeTests
{
    [Fact]
    public void AStopOnPurposeBeatsTheJobsOwnReason()
    {
        var outcome = Ended("Interrupted.").EndedBecause("\uC911\uC9C0", wasStopped: true);

        Assert.True(outcome.WasStopped);
        Assert.Equal("\uC911\uC9C0", outcome.FailWhy);
    }

    [Fact]
    public void AFailedChoreKeepsTheJobsOwnReason()
    {
        var outcome = Ended("No room.").EndedBecause("Interrupted.", wasStopped: false);

        Assert.False(outcome.WasStopped);
        Assert.Equal("No room.", outcome.FailWhy);
    }

    [Fact]
    public void AFailedChoreWithNoReasonGetsTheRunnersReason()
    {
        var outcome = Ended("").EndedBecause("Interrupted.", wasStopped: false);

        Assert.False(outcome.WasStopped);
        Assert.Equal("Interrupted.", outcome.FailWhy);
    }

    [Fact]
    public void AChoreThatGotDoneBeforeTheStopStaysDone()
    {
        var done = new JobOutcome(true, Array.Empty<WentEntry>(), "");

        Assert.Equal(done, done.EndedBecause("Stopped.", wasStopped: true));
    }

    private static JobOutcome Ended(string why) => new(false, Array.Empty<WentEntry>(), why);
}
