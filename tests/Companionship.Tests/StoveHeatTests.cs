using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

public class StoveHeatTests
{
    [Theory]
    [InlineData(true, false, true)]
    [InlineData(false, false, false)]
    [InlineData(false, true, true)]
    public void An_electric_stove_needs_power_or_a_backup_that_can_cook(bool hasPower, bool cooksOnBackup, bool isReady)
    {
        Assert.Equal(isReady, StoveHeat.IsReady(StoveHeat.UsesPower, hasPower, hasFuel: false, cooksOnBackup));
    }

    [Fact]
    public void Fuel_in_an_electric_stove_does_nothing_while_its_backup_is_off()
    {
        Assert.False(StoveHeat.IsReady(StoveHeat.UsesPower, hasPower: false, hasFuel: true, cooksOnBackup: false));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_fuel_stove_needs_fuel_with_the_power_on_or_off(bool hasPower)
    {
        Assert.True(StoveHeat.IsReady(StoveHeat.BurnsFuel, hasPower, hasFuel: true, cooksOnBackup: false));
        Assert.False(StoveHeat.IsReady(StoveHeat.BurnsFuel, hasPower, hasFuel: false, cooksOnBackup: false));
    }

    [Fact]
    public void A_stove_that_needs_neither_is_always_ready()
    {
        Assert.True(StoveHeat.IsReady(0, hasPower: false, hasFuel: false, cooksOnBackup: false));
    }
}
