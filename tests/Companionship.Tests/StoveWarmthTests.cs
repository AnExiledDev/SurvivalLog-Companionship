using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>Which word the game shows for a room, and which words make her light the stove.</summary>
public sealed class StoveWarmthTests
{
    private const int Mild = 0;
    private const int WarmLine = 1;
    private const int Comfort = 3;

    [Fact]
    public void BelowTheMildLineTheRoomIsCold()
    {
        Assert.Equal(StoveWarmth.Cold, Normal(-1));
    }

    [Fact]
    public void BetweenTheMildAndWarmLinesItIsASlightChill()
    {
        Assert.Equal(StoveWarmth.SlightChill, Normal(0));
    }

    [Fact]
    public void AtTheWarmLineWithoutPoweredAcItReadsRoomTemperature()
    {
        Assert.Equal(StoveWarmth.Neutral, Normal(1));
        Assert.Equal(StoveWarmth.Neutral, Normal(10));
    }

    [Fact]
    public void AtTheWarmLineWithPoweredAcItIsComfortable()
    {
        Assert.Equal(StoveWarmth.Comfortable, StoveWarmth.Tier(1, Mild, WarmLine, Comfort, false, true, 0));
    }

    [Fact]
    public void ColdResistanceLiftsTheWordOneStepEach()
    {
        Assert.Equal(StoveWarmth.SlightChill, StoveWarmth.Tier(-1, Mild, WarmLine, Comfort, false, false, 1));
        Assert.Equal(StoveWarmth.Neutral, StoveWarmth.Tier(-1, Mild, WarmLine, Comfort, false, false, 2));
        Assert.Equal(StoveWarmth.Neutral, StoveWarmth.Tier(0, Mild, WarmLine, Comfort, false, false, 1));
    }

    [Fact]
    public void InAColdWaveEveryLineCounts()
    {
        Assert.Equal(StoveWarmth.Cold, ColdWave(-1));
        Assert.Equal(StoveWarmth.SlightChill, ColdWave(0));
        Assert.Equal(StoveWarmth.Warm, ColdWave(1));
        Assert.Equal(StoveWarmth.Warm, ColdWave(2));
        Assert.Equal(StoveWarmth.Comfortable, ColdWave(3));
    }

    [Fact]
    public void InAColdWaveResistanceStopsAtComfortable()
    {
        Assert.Equal(StoveWarmth.Warm, StoveWarmth.Tier(-1, Mild, WarmLine, Comfort, true, false, 2));
        Assert.Equal(StoveWarmth.Comfortable, StoveWarmth.Tier(-1, Mild, WarmLine, Comfort, true, false, 5));
    }

    [Fact]
    public void KeepAtWarmLightsItForColdAndSlightChill()
    {
        Assert.True(StoveWarmth.NeedsFire(StoveWarmth.Cold, "Warm"));
        Assert.True(StoveWarmth.NeedsFire(StoveWarmth.SlightChill, "Warm"));
        Assert.False(StoveWarmth.NeedsFire(StoveWarmth.Warm, "Warm"));
        Assert.False(StoveWarmth.NeedsFire(StoveWarmth.Comfortable, "Warm"));
    }

    [Fact]
    public void KeepAtSlightChillLightsItOnlyForCold()
    {
        Assert.True(StoveWarmth.NeedsFire(StoveWarmth.Cold, "SlightChill"));
        Assert.False(StoveWarmth.NeedsFire(StoveWarmth.SlightChill, "SlightChill"));
    }

    [Fact]
    public void KeepAtComfortableLightsItForWarmToo()
    {
        Assert.True(StoveWarmth.NeedsFire(StoveWarmth.Warm, "Comfortable"));
        Assert.False(StoveWarmth.NeedsFire(StoveWarmth.Comfortable, "Comfortable"));
    }

    [Fact]
    public void ARoomAtRoomTemperatureNeverAsksForAFire()
    {
        Assert.False(StoveWarmth.NeedsFire(StoveWarmth.Neutral, "Comfortable"));
    }

    [Fact]
    public void AnUnknownChoiceReadsAsWarm()
    {
        Assert.Equal(StoveWarmth.Warm, StoveWarmth.Wanted("Hot"));
    }

    private static int Normal(int temperature) => StoveWarmth.Tier(temperature, Mild, WarmLine, Comfort, false, false, 0);

    private static int ColdWave(int temperature) => StoveWarmth.Tier(temperature, Mild, WarmLine, Comfort, true, false, 0);
}
