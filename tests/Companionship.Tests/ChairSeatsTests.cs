using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>
/// The plain chairs and stools she sits on, and where on them. A wrong model has her sitting on a table or a box. A
/// wrong point leaves her in the air above the seat or inside the backrest.
/// </summary>
public sealed class ChairSeatsTests
{
    [Theory]
    [InlineData("P_Chair_015_S1_M01")] // Chair, furniture 228 and 9152
    [InlineData("P_Chair_008_S1_M02")] // Chair, furniture 90426
    [InlineData("P_Chair_004_S1_M01")] // Chair, furniture 119
    [InlineData("P_Stool_001_S1_M03")] // Stool, furniture 80114 and 90336
    [InlineData("P_Chair_003_S1_M04")] // Round Pouf, furniture 90224
    public void EveryChairInTheGameHasASeat(string model)
    {
        Assert.NotNull(ChairSeats.Find(model));
    }

    [Fact]
    public void AnotherColourOfTheSameChairIsTheSameSeat()
    {
        Assert.Equal(ChairSeats.Find("P_Chair_015_S1_M01"), ChairSeats.Find("P_Chair_015_S2_M03"));
        Assert.Equal(ChairSeats.Find("P_Chair_015"), ChairSeats.Find("P_Chair_015_S1_M01"));
    }

    [Theory]
    [InlineData("P_CampingChair_003_S1_M01")] // a box
    [InlineData("P_BeachChair_005_S1_M01")] // a coffee table
    [InlineData("P_BeachChair_006_S1_M01")] // a lounge chair you lie in
    [InlineData("P_Toilet_001_S1_M01")]
    [InlineData("P_Sofa_001_S1_M01")]
    [InlineData("P_Table_009_S1_M01")]
    [InlineData("P_CozyCabin_RockingChair")]
    [InlineData("P_Chair_0151_S1_M01")] // another model whose name starts the same
    [InlineData("")]
    [InlineData(null)]
    public void NothingElseIsAChair(string? model)
    {
        Assert.Null(ChairSeats.Find(model));
    }

    [Fact]
    public void SheSitsOnTheSeatAndNotTheBackrest()
    {
        // P_Chair_015: the seat top is at 0.60. The backrest is at the back, on the +Z side.
        var seat = ChairSeats.Find("P_Chair_015_S1_M01");

        Assert.NotNull(seat);

        var (x, y, z) = seat.Point;

        Assert.Equal(0f, x);
        Assert.Equal(0.60f, y, 3);
        Assert.True(z < 0f, "the point is in front of the middle, away from the backrest");
    }

    [Fact]
    public void ThePointSitsJustPastTheFrontEdgeLikeTheSofas()
    {
        // P_Sofa_001 has its SitPoint 0.06 in front of the cushion's edge, and the pose moves her 0.3 back from it.
        var seat = new ChairSeats.Seat(0.6f, -0.33f);

        Assert.Equal(-0.39f, seat.Point.Z, 3);
        Assert.Equal(0.6f, seat.Point.Y, 3);
    }

    [Fact]
    public void SheStandsOnTheFloorInFrontOfTheSeat()
    {
        var seat = new ChairSeats.Seat(0.6f, -0.33f);
        var (x, y, z) = seat.Stand;

        Assert.Equal(0f, x);
        Assert.Equal(0f, y);
        Assert.True(z < seat.Point.Z, "she stands further forward than where she sits");
        Assert.Equal(-0.49f, z, 3);
    }
}
