using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

public class BedSidesTests
{
    private const long You = 11;
    private const long Her = 22;

    /// <summary>How wide one sleeper is, arms included.</summary>
    private const float Body = 0.8f;

    /// <summary>From the middle of the stock double beds to the edge.</summary>
    private const float HalfBed = 1f;

    [Fact]
    public void You_and_she_lie_far_enough_apart_not_to_overlap()
    {
        var gap = BedSides.Across(Her, You, Her, true) - BedSides.Across(You, You, Her, true);

        Assert.True(Math.Abs(gap) >= Body, $"only {gap} m apart");
    }

    [Theory]
    [InlineData(You)]
    [InlineData(Her)]
    public void Neither_of_you_hangs_over_the_edge(long sleeper)
    {
        Assert.True(Math.Abs(BedSides.Across(sleeper, You, Her, true)) + Body / 2 <= HalfBed);
    }

    [Theory]
    [InlineData(You)]
    [InlineData(Her)]
    public void A_bed_you_do_not_share_keeps_its_own_spot(long sleeper)
    {
        Assert.Equal(0f, BedSides.Across(sleeper, You, Her, false));
    }

    [Fact]
    public void Someone_else_in_the_bed_is_not_moved()
    {
        Assert.Equal(0f, BedSides.Across(33, You, Her, true));
    }

    [Fact]
    public void With_no_companion_at_home_you_lie_in_the_middle()
    {
        Assert.Equal(0f, BedSides.Across(You, You, 0, true));
    }
}
