using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>
/// The This save line on the Her tab. It must agree with the move-in check, or the panel promises her on a run where
/// she never comes.
/// </summary>
public sealed class SaveNoteTests
{
    private static MoveInState Run(bool endless = false, int ending = 0, bool movedIn = false, bool movedOut = false, bool here = false, bool uninstalling = false) =>
        new(true, endless, ending, movedIn, movedOut, here, uninstalling);

    [Fact]
    public void WithUninstallPrepOnTheLineSaysSheHasLeft()
    {
        Assert.Equal("a normal run. She has left the house.", SaveNote.For(MoveIn.FromStart, Run(movedIn: true, here: true, uninstalling: true), false));
        Assert.Equal("普通的一局。她已经离开家了。", SaveNote.For(MoveIn.FromStart, Run(uninstalling: true), true));
    }

    [Fact]
    public void AfterTheGirlEndingWithHerHomeSheLivesHere()
    {
        Assert.Equal("casual play after the Girl Next Door ending. She lives here.", SaveNote.For(MoveIn.AfterEnding, Run(endless: true, ending: 6, movedIn: true, here: true), false));
    }

    [Fact]
    public void AfterTheGuyEndingBeforeSheCameSheMovesInNextTime()
    {
        Assert.Equal("casual play after the Companionship ending. She moves in next time you come home or load the save.", SaveNote.For(MoveIn.AfterEnding, Run(endless: true, ending: 12), false));
    }

    [Fact]
    public void ANormalRunUnderAfterEndingGetsNoMoveIn()
    {
        Assert.Equal("a normal run. She won't move in on this run.", SaveNote.For(MoveIn.AfterEnding, Run(), false));
    }

    [Fact]
    public void FromStartPromisesHerOnAnyRun()
    {
        Assert.Equal("casual play after another ending. She moves in next time you come home or load the save.", SaveNote.For(MoveIn.FromStart, Run(endless: true, ending: 3), false));
    }

    [Fact]
    public void OnceSheMovedOutTheLineSaysSo()
    {
        Assert.Equal("a normal run. She moved out.", SaveNote.For(MoveIn.FromStart, Run(movedIn: true, movedOut: true), false));
    }

    [Fact]
    public void AMapThatLoadedWithoutHerStillSaysSheLivesHere()
    {
        // She comes back on the next home load, so the line doesn't say she's gone.
        Assert.EndsWith("She lives here.", SaveNote.For(MoveIn.AfterEnding, Run(movedIn: true), false));
    }

    [Theory]
    [InlineData(false, false, false, "a normal run. Your neighbor can move in once you've helped them get back on their feet.")]
    [InlineData(true, false, false, "a normal run. Your neighbor can move in now.")]
    [InlineData(true, false, true, "a normal run. Your neighbor is staying next door for now.")]
    [InlineData(true, true, false, "a normal run. You've started the bridge, so your neighbor moves in after that ending.")]
    public void TheLineSaysWhereTheNeighborsStoryIs(bool settled, bool bridge, bool saidStay, string line)
    {
        Assert.Equal(line, SaveNote.For(MoveIn.AfterNeighborQuest, Run() with { Quest = new QuestState(settled, bridge, false, saidStay) }, false));
    }

    [Fact]
    public void TheLineIsInChineseWhenTheGameIs()
    {
        Assert.Equal("「女孩」结局后的休闲模式。她住在这里。", SaveNote.For(MoveIn.AfterEnding, Run(endless: true, ending: 6, here: true), true));
    }
}
