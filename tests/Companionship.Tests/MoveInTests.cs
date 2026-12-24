using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>When she moves in: at home, once per run, and on the runs the MoveIn setting allows.</summary>
public sealed class MoveInTests
{
    private static MoveInState Run(bool atHome = true, bool endless = false, int ending = 0, bool movedIn = false, bool movedOut = false, bool here = false, bool uninstalling = false, bool kitten = false, QuestState? quest = null) =>
        new(atHome, endless, ending, movedIn, movedOut, here, uninstalling, kitten, quest);

    private static QuestState Quest(bool settled = true, bool bridge = false, bool dead = false, bool saidStay = false) => new(settled, bridge, dead, saidStay);

    [Theory]
    [InlineData(6)]
    [InlineData(12)]
    public void AfterEndingMovesHerInAfterAPartnerEnding(int ending)
    {
        Assert.Equal(MoveInAnswer.Now, MoveIn.Decide(MoveIn.AfterEnding, Run(endless: true, ending: ending)));
    }

    [Theory]
    [InlineData(true, 3)]
    [InlineData(false, 6)]
    [InlineData(false, 0)]
    public void AfterEndingSkipsEveryOtherRun(bool endless, int ending)
    {
        Assert.Equal(MoveInAnswer.NotThisRun, MoveIn.Decide(MoveIn.AfterEnding, Run(endless: endless, ending: ending)));
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 3)]
    [InlineData(true, 6)]
    public void FromStartMovesHerInOnAnyRun(bool endless, int ending)
    {
        Assert.Equal(MoveInAnswer.Now, MoveIn.Decide(MoveIn.FromStart, Run(endless: endless, ending: ending)));
    }

    [Fact]
    public void ARunAsTheKittenNeverGetsHer()
    {
        // You play a cat there and the game hides most of the house's buttons. FromStart moves her in on every other run.
        Assert.Equal(MoveInAnswer.NotThisRun, MoveIn.Decide(MoveIn.FromStart, Run(kitten: true)));
        Assert.Equal(MoveInAnswer.NotThisRun, MoveIn.Decide(MoveIn.FromStart, Run(kitten: true, movedIn: true)));
        Assert.Equal(MoveInAnswer.Now, MoveIn.Decide(MoveIn.FromStart, Run()));
    }

    [Fact]
    public void AKittenSaveWithHerInItKeepsHer()
    {
        Assert.Equal(MoveInAnswer.AlreadyHere, MoveIn.Decide(MoveIn.FromStart, Run(kitten: true, movedIn: true, here: true)));
    }

    [Fact]
    public void SheWaitsUntilYoureHome()
    {
        Assert.Equal(MoveInAnswer.AwayFromHome, MoveIn.Decide(MoveIn.FromStart, Run(atHome: false)));
        Assert.Equal(MoveInAnswer.AwayFromHome, MoveIn.Decide(MoveIn.FromStart, Run(atHome: false, movedIn: true)));
    }

    [Fact]
    public void SheNeverMovesInTwice()
    {
        Assert.Equal(MoveInAnswer.MovedOut, MoveIn.Decide(MoveIn.FromStart, Run(movedIn: true, movedOut: true)));
        Assert.Equal(MoveInAnswer.MovedOut, MoveIn.Decide(MoveIn.AfterEnding, Run(endless: true, ending: 6, movedIn: true, movedOut: true)));
    }

    [Fact]
    public void ASaveWithHerInItDoesNotMakeASecondHer()
    {
        Assert.Equal(MoveInAnswer.AlreadyHere, MoveIn.Decide(MoveIn.FromStart, Run(movedIn: true, here: true)));
        Assert.Equal(MoveInAnswer.AlreadyHere, MoveIn.Decide(MoveIn.FromStart, Run(here: true)));
    }

    [Fact]
    public void AHomeThatLoadsWithoutHerBringsHerBack()
    {
        Assert.Equal(MoveInAnswer.Back, MoveIn.Decide(MoveIn.FromStart, Run(movedIn: true)));
    }

    [Fact]
    public void ChangingTheSettingAfterSheMovedInKeepsHer()
    {
        // She moved in from the start; switching to AfterEnding in a run with no ending must not send her away.
        Assert.Equal(MoveInAnswer.Back, MoveIn.Decide(MoveIn.AfterEnding, Run(movedIn: true)));
    }

    [Fact]
    public void AWordTheCfgDoesNotKnowActsLikeAfterEnding()
    {
        Assert.Equal(MoveInAnswer.NotThisRun, MoveIn.Decide("Sometime", Run()));
        Assert.Equal(MoveInAnswer.Now, MoveIn.Decide("Sometime", Run(endless: true, ending: 12)));
    }

    [Fact]
    public void UninstallPrepKeepsHerOutOnEveryRun()
    {
        Assert.Equal(MoveInAnswer.Uninstalling, MoveIn.Decide(MoveIn.FromStart, Run(uninstalling: true)));
        Assert.Equal(MoveInAnswer.Uninstalling, MoveIn.Decide(MoveIn.AfterEnding, Run(endless: true, ending: 6, uninstalling: true)));
        Assert.Equal(MoveInAnswer.Uninstalling, MoveIn.Decide(MoveIn.FromStart, Run(movedIn: true, uninstalling: true)));
    }

    [Fact]
    public void UninstallPrepWinsEvenWhileSheIsStillInTheWorld()
    {
        // A save loads with her in it; the sweep takes her out, and nothing may count her as living here meanwhile.
        Assert.Equal(MoveInAnswer.Uninstalling, MoveIn.Decide(MoveIn.FromStart, Run(movedIn: true, here: true, uninstalling: true)));
    }

    [Fact]
    public void UninstallPrepIsOffByDefault()
    {
        Assert.Equal("false", Settings.UninstallPrep.Default);
    }

    [Fact]
    public void AfterTheSecondPartYoureAsked()
    {
        Assert.Equal(MoveInAnswer.WaitingForQuest, MoveIn.Decide(MoveIn.AfterNeighborQuest, Run(quest: Quest(settled: false))));
        Assert.Equal(MoveInAnswer.Ask, MoveIn.Decide(MoveIn.AfterNeighborQuest, Run(quest: Quest())));
        Assert.Equal(MoveInAnswer.AwayFromHome, MoveIn.Decide(MoveIn.AfterNeighborQuest, Run(atHome: false, quest: Quest())));
    }

    [Fact]
    public void AfterANoOnlyThePanelAsksAgain()
    {
        var run = Run(quest: Quest(saidStay: true));

        Assert.Equal(MoveInAnswer.SaidStay, MoveIn.Decide(MoveIn.AfterNeighborQuest, run));
        Assert.True(MoveIn.CanAsk(MoveIn.AfterNeighborQuest, run));
        Assert.False(MoveIn.CanAsk(MoveIn.AfterEnding, run));
    }

    [Fact]
    public void OnceTheBridgeStartsTheyWaitForTheEnding()
    {
        Assert.Equal(MoveInAnswer.BridgeStarted, MoveIn.Decide(MoveIn.AfterNeighborQuest, Run(quest: Quest(bridge: true))));
        Assert.False(MoveIn.CanAsk(MoveIn.AfterNeighborQuest, Run(quest: Quest(bridge: true, saidStay: true))));

        // After the neighbor's ending they move in without a question.
        Assert.Equal(MoveInAnswer.Now, MoveIn.Decide(MoveIn.AfterNeighborQuest, Run(endless: true, ending: 6, quest: Quest(bridge: true, saidStay: true))));

        // After any other ending the story is over, so a bridge that was started doesn't keep them away.
        Assert.Equal(MoveInAnswer.Ask, MoveIn.Decide(MoveIn.AfterNeighborQuest, Run(endless: true, ending: 3, quest: Quest(bridge: true))));
    }

    [Fact]
    public void ADeadNeighborOrNoneIsNeverAskedAbout()
    {
        Assert.Equal(MoveInAnswer.NotThisRun, MoveIn.Decide(MoveIn.AfterNeighborQuest, Run(quest: Quest(dead: true))));
        Assert.Equal(MoveInAnswer.NotThisRun, MoveIn.Decide(MoveIn.AfterNeighborQuest, Run()));
    }

    [Fact]
    public void TheQuestionOnlyComesUpWithItsOwnChoiceAndBeforeSheMovedIn()
    {
        Assert.Equal(MoveInAnswer.NotThisRun, MoveIn.Decide(MoveIn.AfterEnding, Run(quest: Quest())));
        Assert.Equal(MoveInAnswer.Back, MoveIn.Decide(MoveIn.AfterNeighborQuest, Run(movedIn: true, quest: Quest())));
        Assert.Equal(MoveInAnswer.MovedOut, MoveIn.Decide(MoveIn.AfterNeighborQuest, Run(movedIn: true, movedOut: true, quest: Quest())));
        Assert.Equal(MoveInAnswer.Uninstalling, MoveIn.Decide(MoveIn.AfterNeighborQuest, Run(uninstalling: true, quest: Quest())));
    }

    [Fact]
    public void TheSettingDefaultIsAfterTheNeighborsQuest()
    {
        Assert.Equal(MoveIn.AfterNeighborQuest, Settings.MoveInWhen.Default);
        Assert.Contains(MoveIn.AfterEnding, Settings.MoveInWhen.Choices);
        Assert.Contains(MoveIn.FromStart, Settings.MoveInWhen.Choices);
    }
}
