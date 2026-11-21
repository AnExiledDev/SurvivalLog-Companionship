using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>
/// The Last line says how many planters she did today. If the count never starts over, a new morning says
/// "40 planters" for the 8 she watered.
/// </summary>
public class FarmTallyTests
{
    [Fact]
    public void EachRunAddsOne()
    {
        var tally = new FarmTally();

        tally.Add(3);
        tally.Add(3);

        Assert.Equal(3, tally.Add(3));
    }

    [Fact]
    public void ANewDayStartsAgain()
    {
        var tally = new FarmTally();

        tally.Add(3);
        tally.Add(3);

        Assert.Equal(1, tally.Add(4));
    }
}
