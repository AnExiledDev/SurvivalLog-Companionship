using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>
/// The game tells your open workbench screen about every craft that starts, on any bench. If her bench isn't hers yet
/// when it starts, your screen reads as crafting and the game ignores your recipe clicks.
/// </summary>
public sealed class HerBenchesTests
{
    [Fact]
    public void HerBenchIsHersWhileTheGameStartsIt()
    {
        var benches = new HerBenches();
        var hersDuringStart = false;

        benches.Start(54, () =>
        {
            hersDuringStart = benches.IsHers(54);

            return true;
        });

        Assert.True(hersDuringStart);
        Assert.True(benches.IsHers(54));
    }

    [Fact]
    public void ABenchThatDidNotStartIsNotHers()
    {
        var benches = new HerBenches();

        Assert.False(benches.Start(54, () => false));
        Assert.False(benches.IsHers(54));
    }

    [Fact]
    public void AFailedStartKeepsABenchSheAlreadyHad()
    {
        var benches = new HerBenches();

        benches.Start(54, () => true);
        benches.Start(54, () => false);

        Assert.True(benches.IsHers(54));
    }

    [Fact]
    public void YourBenchIsNeverHers()
    {
        var benches = new HerBenches();

        benches.Start(54, () => true);

        Assert.False(benches.IsHers(12));
    }

    [Fact]
    public void ABenchSheEmptiedIsNotHers()
    {
        var benches = new HerBenches();

        benches.Start(54, () => true);
        benches.Forget(54);

        Assert.False(benches.IsHers(54));
    }

    [Fact]
    public void HerStartIsHiddenFromYou()
    {
        var benches = new HerBenches();
        var isHidden = false;

        benches.Start(54, () => isHidden = benches.Hides(54, isHerStart: true));

        Assert.True(isHidden);
    }

    /// <summary>Her craft was done and you used the bench before she came back for it. You must see your own craft.</summary>
    [Fact]
    public void YourStartOnHerBenchMakesItYours()
    {
        var benches = new HerBenches();

        benches.Start(54, () => true);

        Assert.False(benches.Hides(54, isHerStart: false));
        Assert.False(benches.IsHers(54));
    }
}
