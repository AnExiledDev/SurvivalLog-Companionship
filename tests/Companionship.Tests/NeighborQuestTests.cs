using System.Linq;
using Companionship.Core;
using ExiledToolkit.Kit;
using Xunit;

namespace Companionship.Tests;

/// <summary>The move in question: who it's about, what each button means, and that it says what a yes costs.</summary>
public sealed class NeighborQuestTests
{
    [Fact]
    public void TheWageSlaveGetsTheGirlAndTheStudentTheMan()
    {
        Assert.Equal("TAG_NEIGHBOR_RESCUE2_COMPLETE", NeighborQuest.For(1)?.SettledTag);
        Assert.Equal("TAG_COMPANION_RESCUE2_COMPLETE", NeighborQuest.For(2)?.SettledTag);
        Assert.Null(NeighborQuest.For(3));
        Assert.Null(NeighborQuest.For(4));
    }

    [Fact]
    public void EachButtonGivesItsOwnAnswer()
    {
        foreach (var neighbor in NeighborQuest.All)
        {
            Assert.Equal(OfferChoice.MoveIn, NeighborQuest.Answer(neighbor.EventId, NeighborQuest.ChoiceId(neighbor, OfferChoice.MoveIn)));
            Assert.Equal(OfferChoice.Stay, NeighborQuest.Answer(neighbor.EventId, NeighborQuest.ChoiceId(neighbor, OfferChoice.Stay)));
        }
    }

    [Fact]
    public void AButtonWeDontKnowNeverMovesThemIn()
    {
        Assert.Equal(OfferChoice.Stay, NeighborQuest.Answer(NeighborQuest.Girl.EventId, 0));
    }

    [Fact]
    public void TheGamesOwnEventsAreLeftAlone()
    {
        Assert.Null(NeighborQuest.Answer(30096, 77001));
        Assert.Null(NeighborQuest.Answer(77001, 77001));
    }

    [Fact]
    public void NoIdIsUsedTwice()
    {
        var ids = NeighborQuest.All.SelectMany(neighbor => new[] { neighbor.EventId, NeighborQuest.ChoiceId(neighbor, OfferChoice.MoveIn), NeighborQuest.ChoiceId(neighbor, OfferChoice.Stay) }).ToArray();

        Assert.Equal(ids.Length, ids.Distinct().Count());
    }

    [Fact]
    public void TheQuestionAndTheButtonSayTheStorylineEnds()
    {
        foreach (var neighbor in NeighborQuest.All) Assert.Contains("storyline ends here", neighbor.Question.En);

        Assert.Contains("ends the storyline", OfferTexts.MoveIn.En);
    }
}
