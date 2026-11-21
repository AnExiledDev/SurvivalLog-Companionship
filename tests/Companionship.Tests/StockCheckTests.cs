using Companionship.Core;
using ExiledToolkit;
using Xunit;

namespace Companionship.Tests;

/// <summary>
/// Keep in stock is the only thing that tells her to craft. If an item reads as low when it isn't, she burns your
/// materials; if it reads as fine when it's short, the click menu and Craft both stay quiet.
/// </summary>
public class StockCheckTests
{
    private static readonly Dictionary<int, int> Storage = new() { [20302] = 1, [20330] = 3 };

    private static int Have(int id) => Storage.TryGetValue(id, out var count) ? count : 0;

    [Fact]
    public void LowSaysHowManyAreMissing()
    {
        var low = StockCheck.Low(new[] { new ItemCount(20302, 4) }, Have);

        Assert.Equal(new[] { new ItemCount(20302, 3) }, low);
    }

    [Fact]
    public void EnoughIsNotLow()
    {
        Assert.Empty(StockCheck.Low(new[] { new ItemCount(20330, 3) }, Have));
    }

    [Fact]
    public void NoneInStorageIsTheWholeAmount()
    {
        Assert.Equal(new[] { new ItemCount(2400, 5) }, StockCheck.Low(new[] { new ItemCount(2400, 5) }, Have));
    }

    [Fact]
    public void KeepsTheListOrder()
    {
        var low = StockCheck.Low(new[] { new ItemCount(2400, 1), new ItemCount(20302, 2) }, Have);

        Assert.Equal(new[] { 2400, 20302 }, low.Select(item => item.Id));
    }

    [Fact]
    public void ZeroAndRepeatsAreIgnored()
    {
        var low = StockCheck.Low(new[] { new ItemCount(2400, 0), new ItemCount(20302, 2), new ItemCount(20302, 9) }, Have);

        Assert.Equal(new[] { new ItemCount(20302, 1) }, low);
    }

    [Fact]
    public void PlaceNamesTheBestStorage()
    {
        Assert.Equal(new ItemPlace(2, "Fridge", 0), StockCheck.Place(2, "Fridge", new[] { 1020 }));
    }

    [Fact]
    public void PlaceNamesTheMissingTagWhenNoStorageIsTagged()
    {
        Assert.Equal(new ItemPlace(0, "", 1020), StockCheck.Place(0, "", new[] { 1020, 1027 }));
        Assert.Equal(new ItemPlace(0, "", 0), StockCheck.Place(0, null, Array.Empty<int>()));
    }
}
