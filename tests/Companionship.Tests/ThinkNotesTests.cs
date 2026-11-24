using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>Her think notes say why she stands still, once per change, so the log shows it without filling up.</summary>
public sealed class ThinkNotesTests
{
    [Fact]
    public void SaysWhyTheFirstTime()
    {
        var notes = new ThinkNotes();

        Assert.Equal("she thought: nothing is due right now", notes.Note(ThinkResult.NothingDue));
    }

    [Fact]
    public void StaysQuietWhileNothingChanges()
    {
        var notes = new ThinkNotes();

        notes.Note(ThinkResult.GameBusy);

        Assert.Null(notes.Note(ThinkResult.GameBusy));
    }

    [Fact]
    public void SaysItAgainAfterSomethingElseHappened()
    {
        var notes = new ThinkNotes();

        notes.Note(ThinkResult.NothingDue);
        notes.Note(ThinkResult.StartedJob);

        Assert.Equal("she thought: nothing is due right now", notes.Note(ThinkResult.NothingDue));
    }

    [Fact]
    public void SaysWhatTheGameHasHerOn()
    {
        var notes = new ThinkNotes();

        Assert.Equal("she thought: the game has her on action 1702, so she waits",
            notes.Note(ThinkResult.GameBusy, "the game has her on action 1702"));
    }

    [Fact]
    public void SaysItAgainWhenTheReasonChanges()
    {
        var notes = new ThinkNotes();

        notes.Note(ThinkResult.GameBusy, "the game has her on action 1702");

        Assert.Equal("she thought: the game has action 1610 queued for her, so she waits",
            notes.Note(ThinkResult.GameBusy, "the game has action 1610 queued for her"));
    }

    [Fact]
    public void SaysItAgainAfterANewMap()
    {
        var notes = new ThinkNotes();

        notes.Note(ThinkResult.NothingDue);
        notes.Reset();

        Assert.Equal("she thought: nothing is due right now", notes.Note(ThinkResult.NothingDue));
    }

    [Fact]
    public void StartingSomethingHasNoNoteOfItsOwn()
    {
        var notes = new ThinkNotes();

        Assert.Null(notes.Note(ThinkResult.StartedJob));
        Assert.Null(notes.Note(ThinkResult.StartedNeed));
        Assert.Null(notes.Note(ThinkResult.OnOurWork));
    }
}
