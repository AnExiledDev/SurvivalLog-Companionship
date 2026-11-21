using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>
/// The game charges the player for every farm and craft button, even when she presses it. The mark moves that cost
/// to her while her action runs, and only then: a slip either way drains the player for her work or lets the player
/// work for free.
/// </summary>
public class FarmStaminaMarkTests
{
    private const long Her = 42;
    private const long Player = 7;

    [Fact]
    public void OnlyHerActionsAreHers()
    {
        Assert.True(FarmStaminaMark.IsHers(Her, Her));
        Assert.False(FarmStaminaMark.IsHers(Player, Her));
    }

    [Fact]
    public void NobodyIsHersWhileSheIsNotInTheGame()
    {
        Assert.False(FarmStaminaMark.IsHers(0, 0));
    }

    [Fact]
    public void PlayersStaminaMovesToHerWhileMarked()
    {
        var mark = new FarmStaminaMark();

        mark.Enter();

        Assert.True(mark.ShouldMoveStamina(isStamina: true, Player, Player));
    }

    [Fact]
    public void NothingMovesWhenNotMarked()
    {
        var mark = new FarmStaminaMark();

        Assert.False(mark.ShouldMoveStamina(isStamina: true, Player, Player));
        Assert.False(mark.IsPlayersShare(Player, Player));
    }

    [Fact]
    public void OtherNeedsStayOnThePlayer()
    {
        var mark = new FarmStaminaMark();

        mark.Enter();

        Assert.False(mark.ShouldMoveStamina(isStamina: false, Player, Player));
    }

    [Fact]
    public void SomeoneElsesStaminaIsLeftAlone()
    {
        var mark = new FarmStaminaMark();

        mark.Enter();

        Assert.False(mark.ShouldMoveStamina(isStamina: true, Her, Player));
        Assert.False(mark.IsPlayersShare(Player, 0));
    }

    [Fact]
    public void MarksNestUntilTheOuterOneEnds()
    {
        var mark = new FarmStaminaMark();

        mark.Enter();
        mark.Enter();
        mark.Leave();

        Assert.True(mark.IsMarked);

        mark.Leave();

        Assert.False(mark.IsMarked);
    }

    [Fact]
    public void AnExtraLeaveDoesNotMarkTheNextAction()
    {
        var mark = new FarmStaminaMark();

        mark.Leave();
        mark.Enter();
        mark.Leave();

        Assert.False(mark.IsMarked);
    }
}
