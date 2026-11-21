using System;
using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>The "Last:" line on each job, and that it comes back the same after a save and load.</summary>
public sealed class LastDoneTests
{
    [Fact]
    public void ALaterDoneReplacesTheEarlierOne()
    {
        var last = new LastDone();

        last.Add(new DoneAt(1617, 4, "17:15", "Corn x3"));
        last.Add(new DoneAt(1617, 5, "14:12", "Tomato x4"));

        Assert.Equal("Today 14:12, Tomato x4", last.Lines(5, false)[1617]);
        Assert.Single(last.All);
    }

    [Fact]
    public void AJobNeverDoneHasNoLine()
    {
        var last = new LastDone();

        last.Add(new DoneAt(217, 5, "11:30", ""));

        Assert.False(last.Lines(5, false).ContainsKey(1618));
        Assert.Equal("Yesterday 11:30", last.Lines(6, false)[217]);
    }

    [Fact]
    public void TheJobsOwnDetailWinsOverWhatWentWhere()
    {
        var went = new[] { new WentEntry(5, "14:12", 1617, 15030, 4, "Tomato", "", "Produce", "") };

        Assert.Equal("8 planters", LastDone.DetailOf("8 planters", went, false));
        Assert.Equal("Tomato x4", LastDone.DetailOf("", went, false));
        Assert.Equal("", LastDone.DetailOf("", Array.Empty<WentEntry>(), false));
    }

    [Fact]
    public void ALineReadsBackAsTheSameJob()
    {
        var done = new DoneAt(30, 12, "09:30", "Front Door\t54% to 100%");

        Assert.Equal(done, LastDone.Parse(LastDone.ToLine(done)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("30\t12\t09:30")]
    [InlineData("door\t12\t09:30\t")]
    [InlineData("30\t12\t09:30\tbad\\x")]
    public void ALineItDidNotWriteIsRefused(string line)
    {
        Assert.Null(LastDone.Parse(line));
    }
}
