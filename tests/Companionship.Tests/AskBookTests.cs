using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>Do it next, Skip today and Undo, as Up next shows them.</summary>
public sealed class AskBookTests
{
    private static readonly JobCheck Water = new(1615, "water", JobState.Due, "Water", "", "");
    private static readonly JobCheck Door = new(30, "door", JobState.Due, "Fix Door", "", "");
    private static readonly JobCheck Books = new(217, "books", JobState.Due, "Tidy Magazines", "", "");

    [Fact]
    public void TheNewestAskGoesFirst()
    {
        var book = new AskBook();

        book.Ask("books");
        book.Ask("water");

        Assert.Equal(new[] { "water", "books", "door" }, Keys(book, Water, Door, Books));
    }

    [Fact]
    public void AskingAgainMovesItBackToTheFront()
    {
        var book = new AskBook();

        book.Ask("books");
        book.Ask("water");
        book.Ask("books");

        Assert.Equal(new[] { "books", "water", "door" }, Keys(book, Water, Door, Books));
    }

    [Fact]
    public void ASkippedJobGoesLastAndUndoPutsItBack()
    {
        var book = new AskBook();

        book.Skip("door");

        Assert.Equal(new[] { "water", "door" }, Keys(book, Water, Door));

        book.Unskip("door");

        Assert.Equal(new[] { "door", "water" }, Keys(book, Water, Door));
    }

    [Fact]
    public void SkippingKeepsTheAskSoUndoPutsItBackAtTheFront()
    {
        var book = new AskBook();

        book.Ask("books");
        book.Skip("books");
        book.Unskip("books");

        Assert.Equal(new[] { "books", "door" }, Keys(book, Door, Books));
    }

    [Fact]
    public void AskingForASkippedJobTakesItOffTheSkippedList()
    {
        var book = new AskBook();

        book.Skip("door");
        book.Ask("door");

        Assert.DoesNotContain("door", book.SkippedToday);
    }

    [Fact]
    public void AnAskIsUsedUpWhenItsJobEnds()
    {
        var book = new AskBook();

        book.Ask("books");
        book.Ended("books");

        Assert.Equal(new[] { "door", "books" }, Keys(book, Door, Books));
    }

    [Fact]
    public void SkipsLastUntilTheNextDay()
    {
        var book = new AskBook();

        book.NewDay(4);
        book.Skip("door");
        book.NewDay(4);

        Assert.Contains("door", book.SkippedToday);

        book.NewDay(5);

        Assert.Empty(book.SkippedToday);
    }

    [Fact]
    public void TheFirstDayCallKeepsSkipsMadeBeforeIt()
    {
        var book = new AskBook();

        book.Skip("door");
        book.NewDay(4);

        Assert.Contains("door", book.SkippedToday);
    }

    [Fact]
    public void AnAskOnlyCheckIsListedUntilItEnds()
    {
        var book = new AskBook();
        var cook = new JobCheck(1700, "1700:ask:Satiety", JobState.Due, "Cook a Meal", "", "");

        book.AskExtra(cook);

        Assert.Equal(new[] { "1700:ask:Satiety", "water" }, Keys(book, Water));

        book.Ended(cook.Key);

        Assert.Equal(new[] { "water" }, Keys(book, Water));
    }

    [Fact]
    public void AnAskOnlyCheckGivesWayToAJobCheckWithTheSameKey()
    {
        var book = new AskBook();
        var fromJob = new JobCheck(1700, "1700:ask:Satiety", JobState.Waiting, "From the job", "", "");

        book.AskExtra(new JobCheck(1700, "1700:ask:Satiety", JobState.Due, "From the ask", "", ""));

        var checks = book.Checks(new[] { fromJob });

        Assert.Equal(new[] { fromJob }, checks);
    }

    [Fact]
    public void TheInputIsACopySoLaterAsksDontChangeIt()
    {
        var book = new AskBook();

        book.Ask("door");

        var input = book.Input(new[] { Door }, null, new TestSettings());

        book.Ended("door");
        book.Skip("water");

        Assert.True(input.AskedAt.ContainsKey("door"));
        Assert.Empty(input.SkippedToday);
    }

    private static string[] Keys(AskBook book, params JobCheck[] checks) =>
        JobPicker.Order(book.Input(checks, null, new TestSettings())).Select(row => row.Check.Key).ToArray();
}
