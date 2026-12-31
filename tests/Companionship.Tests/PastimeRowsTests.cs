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
        Assert.False(PastimeRows.IsSeat("P_Table_009_S1_M01", new[] { 5 }, Never));
    }

    [Fact]
    public void CozyCabinSeatsPassTheSeatCheck()
    {
        // Both are built on a stock sofa and keep its SitPoint, moved onto their own seat. The Log Sofa passes by its
        // name and the Rocking Chair by its Relax button, which plays the sofa's sitting pose.
        Assert.True(PastimeRows.IsSeat("P_CozyCabin_LogSofa", new[] { 5 }, () => true));
        Assert.True(PastimeRows.IsSeat("P_CozyCabin_RockingChair", new[] { PastimeRows.SittingShow }, () => true));
        Assert.False(PastimeRows.IsChair("P_CozyCabin_RockingChair"));
    }

    [Fact]
    public void PlainChairsAreChairs()
    {
        Assert.True(PastimeRows.IsChair("P_Chair_015_S1_M01"));
        Assert.True(PastimeRows.IsChair("P_Stool_001_S1_M03"));
        Assert.False(PastimeRows.IsChair("P_Sofa_001_S1_M01"));
        Assert.False(PastimeRows.IsChair(null));
    }

    [Fact]
    public void EveryRowHasItsOwnNewId()
    {
        // The game's actions stop at 6979 in this range. A row on a stock id would change what your actions do.
        Assert.Equal(PastimeRows.All.Count, PastimeRows.All.Select(row => row.Id).Distinct().Count());
        Assert.All(PastimeRows.All, row => Assert.InRange(row.Id, 6980, 6999));
        Assert.All(PastimeRows.All, row => Assert.DoesNotContain(row.CopyFrom, PastimeRows.All.Select(other => other.Id)));
        Assert.Equal(8011, PastimeRows.NothingEffect);
    }

    [Fact]
    public void PlantsArePottedPlantsAndPlantersWithSomethingGrowing()
    {
        Assert.True(PastimeRows.IsPlant("P_Plant_004_S1_M01", () => false));
        Assert.True(PastimeRows.IsPlant("P_PlantPot_001", () => true));
        Assert.False(PastimeRows.IsPlant("P_PlantPot_001", () => false));
        Assert.False(PastimeRows.IsPlant(null, () => false));
    }

    [Fact]
    public void PicturesNeedSomewhereToStand()
    {
        Assert.True(PastimeRows.IsArt("P_HangingPictures_001", hasSpot: true, isOnFloor: false));
        Assert.True(PastimeRows.IsArt("P_DrawingBoard_001", hasSpot: false, isOnFloor: true));
        Assert.False(PastimeRows.IsArt("P_WallPictures_001", hasSpot: false, isOnFloor: false));
        Assert.False(PastimeRows.IsArt("P_Table_001", hasSpot: true, isOnFloor: true));
    }

    [Fact]
    public void CleansAroundStoragesAndSinksButNotDoors()
    {
        Assert.True(PastimeRows.IsTidied("P_Cabinet_001", new[] { PastimeRows.OpeningShow }));
        Assert.True(PastimeRows.IsTidied("P_Sink_001", new[] { PastimeRows.CleaningShow }));
        Assert.False(PastimeRows.IsTidied("P_Door_001", new[] { PastimeRows.OpeningShow }));
        Assert.False(PastimeRows.IsTidied("P_Cabinet_001", new[] { 5 }));
        Assert.False(PastimeRows.IsTidied(null, new int[0]));
    }

    [Fact]
    public void YogaMatIsAYogaMat()
    {
        Assert.True(PastimeRows.IsYogaMat("P_YogaMat_001_S1_M03"));
        Assert.False(PastimeRows.IsYogaMat("P_Mat_001"));
    }
}
