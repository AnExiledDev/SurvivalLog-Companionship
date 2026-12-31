using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>She stops putting food in once a stand makes all the bottles it can, so its own limit has to count.</summary>
public class StandBottlesTests
{
    [Theory]
    [InlineData(9, null, 9)]
    [InlineData(9, 4, 4)]
    [InlineData(9, 24, 24)]
    [InlineData(18, 4, 8)]
    [InlineData(1, 1, 1)]
    public void A_stand_has_its_own_limit_and_a_barrel_keeps_its_own(int barrel, int? stand, int most) => Assert.Equal(most, StandBottles.Most(barrel, stand));
}
