using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>Food she moves off mold goes to other storage or a shopping bag. That is only worth it when the mold under it then gets sprayed.</summary>
public sealed class SprayPlanTests
{
    private static readonly (int, int)[] TwoFarCells = { (0, 0), (9, 0) };

    [Fact]
    public void FoodStaysPutWhenThereIsNoSprayLeftForTheCellsUnderIt()
    {
        var plan = Plan(TwoFarCells, new[] { Clean(1, (9, 0)) }, charges: 1);

        Assert.Empty(plan.Move);
        Assert.True(plan.HasWork);
    }

    [Fact]
    public void FoodMovesWhenTheSprayCoversItsCellsToo() =>
        Assert.Equal(new[] { 1L }, Plan(TwoFarCells, new[] { Clean(1, (9, 0)) }, charges: 2).Move);

    [Fact]
    public void SheMovesOnlyAsMuchFoodAsTheSprayIsEnoughFor() =>
        Assert.Equal(new[] { 1L }, Plan(TwoFarCells, new[] { Clean(1, (0, 0)), Clean(2, (9, 0)) }, charges: 1).Move);

    [Fact]
    public void OneSprayClearsTheMoldAroundItToo() =>
        Assert.Equal(new[] { 1L, 2L }, Plan(new[] { (0, 0), (1, 0) }, new[] { Clean(1, (0, 0)), Clean(2, (1, 0)) }, charges: 1).Move);

    [Fact]
    public void FoodThatIsNotOnMoldStays() =>
        Assert.Empty(Plan(new[] { (0, 0) }, new[] { Clean(1, (5, 5)) }, charges: 9).Move);

    [Fact]
    public void MoldyFoodIsCleanedAndMovedWhenThereIsSprayForBoth()
    {
        var plan = Plan(new[] { (0, 0) }, new[] { Moldy(1, (0, 0)) }, charges: 3);

        Assert.Equal(new[] { 1L }, plan.Clean);
        Assert.Equal(new[] { 1L }, plan.Move);
    }

    [Fact]
    public void MoldyFoodIsCleanedWhereItIsWhenTheSprayIsOnlyEnoughForThat()
    {
        var plan = Plan(new[] { (0, 0) }, new[] { Moldy(1, (0, 0)) }, charges: 2);

        Assert.Equal(new[] { 1L }, plan.Clean);
        Assert.Empty(plan.Move);
        Assert.True(plan.HasWork);
    }

    [Fact]
    public void MoldyFoodIsLeftAloneWithCleanFoodOff() =>
        Assert.False(Plan(new[] { (0, 0) }, new[] { Moldy(1, (0, 0)) }, charges: 9, cleansFood: false).HasWork);

    [Fact]
    public void WithNoSprayThereIsNothingSheCanDo() =>
        Assert.False(Plan(new[] { (0, 0) }, new[] { Clean(1, (3, 0)) }, charges: 0).HasWork);

    private static SprayPlan Plan((int, int)[] mold, MoldItem[] items, int charges, bool cleansFood = true) =>
        SprayPlan.Make(mold, items, charges, itemCost: 2, radius: 1, cleansFood);

    private static MoldItem Clean(long id, params (int, int)[] cells) => new(id, false, cells);

    private static MoldItem Moldy(long id, params (int, int)[] cells) => new(id, true, cells);
}
