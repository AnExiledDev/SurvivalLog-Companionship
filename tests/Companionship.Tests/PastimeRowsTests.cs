using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>
/// Which furniture she reads at and sits on, and the rows she runs there. A wrong seat has her sitting in the air or on a
/// toilet. A wrong row gives her buffs or eats your reads for the day.
/// </summary>
public sealed class PastimeRowsTests
{
    private static bool Never() => throw new Xunit.Sdk.XunitException("the model should not be looked at");

    [Fact]
    public void ShelfIsFurnitureWithTheReadingPose()
    {
        Assert.True(PastimeRows.IsShelf(new[] { 5, PastimeRows.ReadingShow }));
        Assert.False(PastimeRows.IsShelf(new[] { PastimeRows.SittingShow }));
        Assert.False(PastimeRows.IsShelf(new int[0]));
    }

    [Fact]
    public void SofaWithASeatPointIsASeat()
    {
        Assert.True(PastimeRows.IsSeat("P_Sofa_001", new int[0], () => true));
        Assert.True(PastimeRows.IsSeat("P_LazySofa_002", new[] { 5 }, () => true));
    }

    [Fact]
    public void SeatWithoutASeatPointIsLeftAlone()
    {
        // The game can't line her up on a model with no SitPoint and skips the pose, so she'd stand in the sofa.
        Assert.False(PastimeRows.IsSeat("P_Sofa_001", new[] { PastimeRows.SittingShow }, () => false));
    }

    [Fact]
    public void ArmchairWithASitButtonIsASeat()
    {
        Assert.True(PastimeRows.IsSeat("P_RockingChair", new[] { PastimeRows.SittingShow }, () => true));
    }

    [Fact]
    public void OtherFurnitureWithASeatPointIsNotASeat()
    {
        // Toilets, computers and the treadmill have a SitPoint but no sofa name and no sit button.
        Assert.False(PastimeRows.IsSeat("P_Toilet_001", new[] { 40 }, () => true));
        Assert.False(PastimeRows.IsSeat(null, new int[0], () => true));
    }

    [Fact]
    public void ModelIsOnlyLookedAtForASofaOrASitButton()
    {
        Assert.False(PastimeRows.IsSeat("P_Chair_015", new[] { 5 }, Never));
    }

    [Fact]
    public void RowsTakeNewIdsAndTheEffectThatDoesNothing()
    {
        Assert.NotEqual(PastimeRows.ReadId, PastimeRows.SitId);
        Assert.NotEqual(PastimeRows.ReadFrom, PastimeRows.ReadId);
        Assert.NotEqual(PastimeRows.SitFrom, PastimeRows.SitId);
        Assert.Equal(8011, PastimeRows.NothingEffect);
    }
}
