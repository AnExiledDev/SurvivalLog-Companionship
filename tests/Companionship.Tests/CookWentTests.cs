using Companionship.Core;
using ExiledToolkit;
using Xunit;

namespace Companionship.Tests;

public class CookWentTests
{
    [Fact]
    public void Each_storage_that_got_some_is_one_entry()
    {
        var result = new TaggedPut.Result(new[]
        {
            new TaggedPut.Part(TaggedPut.Where.Stored, 2, 7, "Fridge"),
            new TaggedPut.Part(TaggedPut.Where.Stored, 1, 8, "Pantry"),
        }, TaggedPut.Reason.None);

        var went = CookWent.From(result, 101, "Corn Soup", "soup.png", false);

        Assert.Equal(new[] { ("Fridge", 2), ("Pantry", 1) }, went.Select(entry => (entry.Storage, entry.Count)));
        Assert.All(went, entry => Assert.Equal(101, entry.ItemId));
    }

    [Fact]
    public void A_part_in_a_shopping_bag_says_why()
    {
        var full = new TaggedPut.Result(new[] { new TaggedPut.Part(TaggedPut.Where.ShoppingBag, 1, 3, "Shopping Bag") }, TaggedPut.Reason.TaggedStorageFull);
        var none = full with { Reason = TaggedPut.Reason.NoTaggedStorage };

        var bag = Assert.Single(CookWent.From(full, 101, "Corn Soup", "soup.png", false));

        Assert.Equal("", bag.Storage);
        Assert.Equal(KitchenTexts.TaggedStorageFull.En, bag.BagWhy);
        Assert.Equal(KitchenTexts.NoTaggedStorage.En, CookWent.From(none, 101, "Corn Soup", "soup.png", false)[0].BagWhy);
    }

    [Fact]
    public void What_stayed_where_it_was_is_not_listed()
    {
        var result = new TaggedPut.Result(new[] { new TaggedPut.Part(TaggedPut.Where.Waiting, 1, 0, "") }, TaggedPut.Reason.NoTaggedStorage);

        Assert.Empty(CookWent.From(result, 101, "Corn Soup", "soup.png", false));
    }
}
