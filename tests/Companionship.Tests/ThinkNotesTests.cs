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
    public void StartingSomethingHasNoNoteOfItsOwn()
    {
        var notes = new ThinkNotes();

        Assert.Null(notes.Note(ThinkResult.StartedJob));
        Assert.Null(notes.Note(ThinkResult.StartedNeed));
        Assert.Null(notes.Note(ThinkResult.OnOurWork));
    }

    [Fact]
    public void ASiegeSaysSo()
    {
        var notes = new ThinkNotes();

        Assert.Equal("she thought: a siege is on, so no chores", notes.Note(ThinkResult.Siege));
    }
}
