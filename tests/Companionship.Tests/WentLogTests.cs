using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>Where things went: a week of lines per save, today's shown newest first.</summary>
public sealed class WentLogTests
{
    [Fact]
    public void TodayListsOnlyThatDayNewestFirst()
    {
        var log = new WentLog();

        log.Add(Entry(3, "Corn"));
        log.Add(Entry(4, "Beans"));
        log.Add(Entry(4, "Carrot"));

        Assert.Equal(new[] { "Carrot", "Beans" }, log.Today(4).Select(entry => entry.What));
    }

    [Fact]
    public void OnlyTheLastSevenDaysAreKept()
    {
        var log = new WentLog();

        log.Add(Entry(1, "old"));
        log.Add(Entry(2, "kept"));
        log.Add(Entry(8, "new"));

        Assert.Equal(new[] { "kept", "new" }, log.All.Select(entry => entry.What));
    }

    [Fact]
    public void LoadingKeepsOnlyTheLastSevenDaysToo()
    {
        var log = new WentLog();

        log.Load(new[] { Entry(1, "old"), Entry(10, "new") });

        Assert.Equal(new[] { "new" }, log.All.Select(entry => entry.What));
    }

    [Fact]
    public void EveryChangeMovesTheVersion()
    {
        var log = new WentLog();
        var start = log.Version;

        log.Add(Entry(1, "Corn"));
        var afterAdd = log.Version;
        log.Load(Array.Empty<WentEntry>());

        Assert.NotEqual(start, afterAdd);
        Assert.NotEqual(afterAdd, log.Version);
    }

    [Fact]
    public void ALineRoundTripsEvenWithTabsAndBreaksInIt()
    {
        var entry = new WentEntry(12, "08:30", 1617, 15026, 3, "Corn\twith\\tab", "a.png", "Fridge\nTop", "No room\r");

        Assert.Equal(entry, WentLog.Parse(WentLog.ToLine(entry)));
        Assert.DoesNotContain("\n", WentLog.ToLine(entry));
    }

    [Theory]
    [InlineData("")]
    [InlineData("1\t08:30\t1617\t15026\t3\tCorn\ta.png\tFridge")]
    [InlineData("x\t08:30\t1617\t15026\t3\tCorn\ta.png\tFridge\t")]
    [InlineData("1\t08:30\t1617\t15026\t3\tCorn\\q\ta.png\tFridge\t")]
    [InlineData("1\t08:30\t1617\t15026\t3\tCorn\\\ta.png\tFridge\t")]
    public void ALineToLineDidNotWriteIsRejected(string line) => Assert.Null(WentLog.Parse(line));

    [Fact]
    public void ALineSaysWhereItWent()
    {
        var stored = new WentEntry(1, "08:30", 1617, 15026, 3, "Corn", "", "Fridge", "");

        Assert.Equal("Harvest: Corn x3 to Fridge", WentLog.Line(stored, "Harvest", false));
        Assert.Equal("Harvest：Corn x3 放进了 Fridge", WentLog.Line(stored, "Harvest", true));
    }

    [Fact]
    public void ABagLineSaysWhy()
    {
        var bagged = new WentEntry(1, "08:30", 1617, 15026, 3, "Corn", "", "", "no storage tagged Produce");

        Assert.Equal("Harvest: Corn x3 to a shopping bag (no storage tagged Produce)", WentLog.Line(bagged, "Harvest", false));
    }

    [Fact]
    public void ALineWithNoItemUsesWhatAlone()
    {
        var moved = new WentEntry(1, "08:30", 1654, 0, 0, "4 items", "", "Pantry", "");

        Assert.Equal("Organize Plastic Bags: 4 items to Pantry", WentLog.Line(moved, "Organize Plastic Bags", false));
    }

    [Fact]
    public void ABaggedItemSaysWhyHerLastTripPutItInTheBag()
    {
        var log = new WentLog();

        log.Add(new WentEntry(1, "08:00", 1617, 15026, 3, "Corn", "", "", "no storage tagged Produce"));
        log.Add(new WentEntry(1, "09:00", 1617, 15026, 2, "Corn", "", "", "Pantry is full"));
        log.Add(new WentEntry(1, "10:00", 1617, 15026, 1, "Corn", "", "Pantry", ""));

        Assert.Equal("Pantry is full", log.BagWhy(15026));
        Assert.Equal("", log.BagWhy(2115));
    }

    private static WentEntry Entry(int day, string what) => new(day, "08:00", 1617, 15026, 1, what, "", "Fridge", "");
}
