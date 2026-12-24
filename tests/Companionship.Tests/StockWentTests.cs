using Companionship.Core;
using ExiledToolkit;
using Xunit;

namespace Companionship.Tests;

/// <summary>
/// Where things went is how you find what she put away. A part listed in the wrong place, or a waiting part listed as
/// moved, sends you looking in the wrong storage.
/// </summary>
public class StockWentTests
{
    [Fact]
    public void StoredAndBaggedPartsEachGetARow()
    {
        var result = new TaggedPut.Result(new[]
        {
            new TaggedPut.Part(TaggedPut.Where.Stored, 3, 11, "Fridge"),
            new TaggedPut.Part(TaggedPut.Where.ShoppingBag, 2, 12, "Bag"),
        }, TaggedPut.Reason.TaggedStorageFull);

        var rows = StockWent.From(result, 15026, "Tomato", "tomato.png", "full");

        Assert.Equal(new WentEntry(0, "", 0, 15026, 3, "Tomato", "tomato.png", "Fridge", ""), rows[0]);
        Assert.Equal(new WentEntry(0, "", 0, 15026, 2, "Tomato", "tomato.png", "", "full"), rows[1]);
    }

    [Fact]
    public void WaitForRoomKeepsThingsWhereTheyAre()
    {
        Assert.Equal(TaggedPut.NoRoom.WaitForRoom, StockWent.NoRoom("WaitForRoom"));
        Assert.Equal(TaggedPut.NoRoom.ShoppingBag, StockWent.NoRoom("ShoppingBag"));
        Assert.Equal(TaggedPut.NoRoom.ShoppingBag, StockWent.NoRoom(""));
    }

    [Fact]
    public void AWaitingPartWentNowhere()
    {
        var result = new TaggedPut.Result(new[] { new TaggedPut.Part(TaggedPut.Where.Waiting, 4, 0, "") }, TaggedPut.Reason.NoTaggedStorage);

        Assert.Empty(StockWent.From(result, 15026, "Tomato", "", "why"));
    }

    [Fact]
    public void BagWhyNamesTheTag()
    {
        Assert.Contains("Food", StockWent.BagWhy(TaggedPut.Reason.NoTaggedStorage, "Food", isChinese: false));
        Assert.Contains("full", StockWent.BagWhy(TaggedPut.Reason.TaggedStorageFull, "Food", isChinese: false));
        Assert.Equal("", StockWent.BagWhy(TaggedPut.Reason.None, "Food", isChinese: false));
    }

    /// <summary>With WaitForRoom the finished item would block the bench, and nothing would say why.</summary>
    [Theory]
    [InlineData(true, "WaitForRoom", true)]
    [InlineData(false, "WaitForRoom", false)]
    [InlineData(false, "ShoppingBag", true)]
    public void WhatNoStorageIsTaggedForIsOnlyMadeWhenABagCanTakeIt(bool isStorageTagged, string choice, bool hasPlace) =>
        Assert.Equal(hasPlace, StockWent.HasPlace(isStorageTagged, choice));
}
