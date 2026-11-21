using System.Linq;
using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>Which generators get fuel, which one goes first, and which fuel goes in first.</summary>
public sealed class FuelOrderTests
{
    private const int Hour = FuelOrder.SecondsPerHour;

    [Fact]
    public void AGeneratorIsDueWhenItsFuelRunsOutWithinTheHoursPicked()
    {
        Assert.True(FuelOrder.IsDue(new GeneratorFuel(1, 3 * Hour - 1, false), 3));
        Assert.False(FuelOrder.IsDue(new GeneratorFuel(1, 3 * Hour, false), 3));
    }

    [Fact]
    public void AFullTrayIsNeverDue()
    {
        Assert.False(FuelOrder.IsDue(new GeneratorFuel(1, 0, true), 3));
    }

    [Fact]
    public void TheGeneratorThatRunsOutFirstGoesFirst()
    {
        var generators = new[]
        {
            new GeneratorFuel(1, 2 * Hour, false),
            new GeneratorFuel(2, 0, false),
            new GeneratorFuel(3, 10 * Hour, false),
            new GeneratorFuel(4, Hour, false),
        };

        Assert.Equal(new long[] { 2, 4, 1 }, FuelOrder.Due(generators, 3).Select(generator => generator.Id));
    }

    [Fact]
    public void TwoGeneratorsWithTheSameFuelKeepTheirOrder()
    {
        var generators = new[] { new GeneratorFuel(9, Hour, false), new GeneratorFuel(5, Hour, false) };

        Assert.Equal(new long[] { 5, 9 }, FuelOrder.Due(generators, 3).Select(generator => generator.Id));
    }

    [Fact]
    public void CheapestFirstBurnsWhatSellsForLeast()
    {
        var picked = FuelOrder.Pick(new[] { Stack(1, trade: 8, burn: 600), Stack(2, trade: 2, burn: 100), Stack(3, trade: 5, burn: 300) }, "CheapestFirst");

        Assert.Equal(new long[] { 2, 3, 1 }, picked.Select(stack => stack.ItemId));
    }

    [Fact]
    public void CheapestFirstPicksTheLongerBurnAtTheSamePrice()
    {
        var picked = FuelOrder.Pick(new[] { Stack(1, trade: 2, burn: 100), Stack(2, trade: 2, burn: 400) }, "CheapestFirst");

        Assert.Equal(new long[] { 2, 1 }, picked.Select(stack => stack.ItemId));
    }

    [Fact]
    public void MostHeatFirstBurnsWhatLastsLongest()
    {
        var picked = FuelOrder.Pick(new[] { Stack(1, trade: 8, burn: 600), Stack(2, trade: 2, burn: 100), Stack(3, trade: 5, burn: 900) }, "MostHeatFirst");

        Assert.Equal(new long[] { 3, 1, 2 }, picked.Select(stack => stack.ItemId));
    }

    [Fact]
    public void WhatDoesNotBurnOrIsUsedUpIsLeftOut()
    {
        var picked = FuelOrder.Pick(new[] { Stack(1, trade: 1, burn: 0), Stack(2, trade: 1, burn: 100, count: 0), Stack(3, trade: 9, burn: 100) }, "CheapestFirst");

        Assert.Equal(new long[] { 3 }, picked.Select(stack => stack.ItemId));
    }

    private static FuelStack Stack(long id, int trade, int burn, int count = 5) => new(id, 100, 7000 + (int)id, count, trade, burn);
}
