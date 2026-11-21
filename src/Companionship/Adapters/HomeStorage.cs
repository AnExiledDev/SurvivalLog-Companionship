using System.Collections.Generic;
using System.Linq;
using Companionship.Core;
using ExiledToolkit;
using ExiledToolkit.Game;

namespace Companionship.Adapters;

/// <summary>
/// The home storages as her panel and Needs you see them: each storage with its tags and how full it is, what sits in
/// the shopping bags and why, and the storage cards. Every read goes to the game when asked, on her think or while the
/// panel is open.
/// </summary>
internal sealed class HomeStorage
{
    private readonly TaggedStorage _storage;
    private readonly SettingsBinding _settings;
    private readonly WentLog _went;

    public HomeStorage(TaggedStorage storage, SettingsBinding settings, WentLog went)
    {
        _storage = storage;
        _settings = settings;
        _went = went;
    }

    public IReadOnlyList<StorageView> Storages() =>
        _storage.Storages().Select(home => new StorageView(home.OwnerId, home.Name, GameLooks.FurnitureIcon(home.FurnitureConfigId), home.Tags, home.UsedCells, home.TotalCells)).ToList();

    /// <summary>What sits in the shopping bags. Why is what Where things went said when she put it there, "" otherwise.</summary>
    public IReadOnlyList<BagItem> Bags() =>
        _storage.ShoppingBagStacks().Select(stack => new BagItem(stack.Bag, stack.ItemConfigId, stack.Count, _went.BagWhy(stack.ItemConfigId))).ToList();

    public int BagCount() => _storage.ShoppingBagStacks().Count;

    public IReadOnlyList<StuckInBag> Stuck() => StorageNeeds.Stuck(_storage.ShoppingBagStacks(), Storages(), GameLooks.Item, _storage.TagName);

    public IReadOnlyList<FullTag> Full()
    {
        var storages = Storages();

        return StorageNeeds.Full(Users(storages), storages, _storage.TagName);
    }

    /// <summary>The Settings tab's tag table: which jobs fill each tag.</summary>
    public IReadOnlyList<TagUse> Uses() => StorageNeeds.Uses(Users(Storages()));

    private IReadOnlyList<TagUser> Users(IReadOnlyList<StorageView> storages)
    {
        var stockTags = _settings.Counts(Settings.CraftKeepInStock).Select(stock => _storage.TagsOf(stock.Id)).ToList();

        return StorageNeeds.Users(PanelJson.ResultTags, stockTags, storages, GameLooks.JobName);
    }

    public string TagName(int tagId) => _storage.TagName(tagId);
}
