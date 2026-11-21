using System.Collections.Generic;
using System.Linq;
using Companionship.Core;
using ExiledToolkit;
using Xunit;

namespace Companionship.Tests;

/// <summary>
/// The storage cards under Needs you. A card that names the wrong tag sends the player to tag the wrong storage, and a
/// full card that comes too late means her harvest already went to a shopping bag.
/// </summary>
public sealed class StorageNeedsTests
{
    private const int AllFood = 1001;
    private const int Dish = 1002;
    private const int Produce = 1004;
    private const int Tool = 1011;
    private const int Material = 1012;
    private const int Misc = 1018;

    private static readonly StorageView Fridge = new(11, "Fridge", "fridge.png", new[] { Dish, Produce }, 3, 10);
    private static readonly StorageView ToolBox = new(12, "Tool Box", "toolbox.png", new[] { Misc }, 0, 20);

    [Fact]
    public void AnItemNoStorageIsTaggedForIsStuckAndNamesTheTagToAdd()
    {
        var stacks = new[] { Stack(20330, new[] { Tool, Misc }, hasStorage: false) };

        var stuck = StorageNeeds.Stuck(stacks, new[] { Fridge, ToolBox }, Item, TagName);

        var card = Assert.Single(stuck);
        Assert.Equal(20330, card.ItemId);
        Assert.Equal("Axe", card.Name);
        Assert.Equal("Tools", card.TagName);
    }

    [Fact]
    public void AnItemSomeStorageTakesIsNotStuck()
    {
        var stacks = new[] { Stack(2115, new[] { Produce }, hasStorage: true) };

        Assert.Empty(StorageNeeds.Stuck(stacks, new[] { Fridge }, Item, TagName));
    }

    [Fact]
    public void TheSameItemInBothBagsIsOneCard()
    {
        var stacks = new[] { Stack(20330, new[] { Tool }, hasStorage: false, bag: 1), Stack(20330, new[] { Tool }, hasStorage: false, bag: 2) };

        Assert.Single(StorageNeeds.Stuck(stacks, new[] { Fridge }, Item, TagName));
    }

    [Fact]
    public void AllFoodIsNeverTheTagACardAsksFor()
    {
        var stacks = new[] { Stack(3001, new[] { AllFood, Produce }, hasStorage: false) };

        var card = Assert.Single(StorageNeeds.Stuck(stacks, new StorageView[0], Item, TagName));

        Assert.Equal("Produce", card.TagName);
    }

    [Fact]
    public void WhenEveryTagHasAStorageTheCardNamesTheFirstTag()
    {
        // The game can still turn an item away from a storage that has its tag; the card has to name something.
        var stacks = new[] { Stack(3001, new[] { Dish, Produce }, hasStorage: false) };

        var card = Assert.Single(StorageNeeds.Stuck(stacks, new[] { Fridge }, Item, TagName));

        Assert.Equal("Dish", card.TagName);
    }

    [Fact]
    public void AnUnknownItemOrOneWithNoTagsGetsNoCard()
    {
        var stacks = new[] { Stack(9999, new[] { Tool }, hasStorage: false), Stack(20330, new int[0], hasStorage: false) };

        Assert.Empty(StorageNeeds.Stuck(stacks, new[] { Fridge }, Item, TagName));
    }

    [Fact]
    public void AnItemIsKeptUnderTheFirstTagSomeStorageHas()
    {
        Assert.Equal(Misc, StorageNeeds.StoreTag(new[] { Tool, Misc }, new[] { Fridge, ToolBox }));
        Assert.Equal(Tool, StorageNeeds.StoreTag(new[] { Tool, Material }, new[] { Fridge }));
        Assert.Null(StorageNeeds.StoreTag(new int[0], new[] { Fridge }));
    }

    [Fact]
    public void ATagIsFullAtNinetyPercentOfItsStorages()
    {
        var users = new[] { new TagUser(Produce, "Harvest") };

        Assert.Empty(StorageNeeds.Full(users, new[] { Fridge with { Used = 8 } }, TagName));

        var card = Assert.Single(StorageNeeds.Full(users, new[] { Fridge with { Used = 9 } }, TagName));
        Assert.Equal(Produce, card.TagId);
        Assert.Equal(9, card.Used);
        Assert.Equal(10, card.Cap);
    }

    [Fact]
    public void FullAddsUpEveryStorageWithTheTag()
    {
        var shelf = new StorageView(13, "Shelf", "shelf.png", new[] { Produce }, 0, 10);
        var users = new[] { new TagUser(Produce, "Harvest") };

        // The fridge alone is full, but the empty shelf takes produce too.
        Assert.Empty(StorageNeeds.Full(users, new[] { Fridge with { Used = 10 }, shelf }, TagName));

        var card = Assert.Single(StorageNeeds.Full(users, new[] { Fridge with { Used = 10 }, shelf with { Used = 8 } }, TagName));
        Assert.Equal(new[] { "Fridge", "Shelf" }, card.Storages);
        Assert.Equal("fridge.png", card.Icon);
        Assert.Equal(18, card.Used);
        Assert.Equal(20, card.Cap);
    }

    [Fact]
    public void FullNamesEachJobOnceAndOnlyForTheTagsItUses()
    {
        var users = new[] { new TagUser(Produce, "Harvest"), new TagUser(Dish, "Cooking"), new TagUser(Produce, "Harvest"), new TagUser(Misc, "Craft") };

        var full = StorageNeeds.Full(users, new[] { Fridge with { Used = 10 }, ToolBox }, TagName);

        Assert.Equal(new[] { Dish, Produce }, full.Select(card => card.TagId));
        Assert.Equal(new[] { "Cooking" }, full[0].Who);
        Assert.Equal(new[] { "Harvest" }, full[1].Who);
    }

    [Fact]
    public void JobsCountUnderTheirResultTagsAndCraftUnderWhereItsStockIsKept()
    {
        var resultTags = new Dictionary<int, IReadOnlyList<int>> { [1700] = new[] { Dish }, [1617] = new[] { Produce } };
        var stockTags = new IReadOnlyList<int>[] { new[] { Tool, Misc }, new int[0] };

        var users = StorageNeeds.Users(resultTags, stockTags, new[] { Fridge, ToolBox }, JobName);

        // Farm comes before Kitchen, and the stock item with no tags adds nothing.
        Assert.Equal(new[] { new TagUser(Produce, "Harvest"), new TagUser(Dish, "Cooking"), new TagUser(Misc, "Craft") }, users);
    }

    [Fact]
    public void TheTagTableListsTagsByIdWithEachJobOnce()
    {
        var users = new[] { new TagUser(Produce, "Harvest"), new TagUser(Dish, "Cooking"), new TagUser(Produce, "Compost"), new TagUser(Produce, "Harvest") };

        var uses = StorageNeeds.Uses(users);

        Assert.Equal(new[] { Dish, Produce }, uses.Select(use => use.Tag));
        Assert.Equal(new[] { "Harvest", "Compost" }, uses[1].Who);
    }

    [Fact]
    public void ATagNoStorageHasIsNeverFull()
    {
        var users = new[] { new TagUser(Tool, "Craft") };

        Assert.Empty(StorageNeeds.Full(users, new[] { Fridge with { Used = 10 } }, TagName));
    }

    private static TaggedPut.BagStack Stack(int itemId, IReadOnlyList<int> tags, bool hasStorage, int bag = 1) =>
        new(bag, bag, itemId * 10 + bag, itemId, 1, tags, hasStorage);

    private static (string Name, string Icon)? Item(int itemId) => itemId switch
    {
        20330 => ("Axe", "axe.png"),
        2115 => ("Corn", "corn.png"),
        3001 => ("Stew", "stew.png"),
        _ => null,
    };

    private static string JobName(int actionId) => actionId switch
    {
        1617 => "Harvest",
        1700 => "Cooking",
        37 => "Craft",
        _ => "Other",
    };

    private static string TagName(int tagId) => tagId switch
    {
        AllFood => "All Food",
        Dish => "Dish",
        Produce => "Produce",
        Tool => "Tools",
        Material => "Materials",
        Misc => "Misc",
        _ => "",
    };
}
