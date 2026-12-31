using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit;
using ExiledToolkit.Game;
using GameCore.HotUpdate.Battle.Logic;

namespace Companionship.Adapters;

/// <summary>
/// The Toolkit's tagged storage. While a HomePass is open each read is done once and kept, because the Toolkit walks
/// everything in the world for every one. Putting something away forgets what was kept.
/// </summary>
internal sealed class HomeStock
{
    private readonly TaggedStorage _storage;
    private readonly Dictionary<int, IReadOnlyList<TaggedPut.Place>> _ranks = new();
    private readonly Dictionary<int, IReadOnlyList<int>> _tags = new();
    private IReadOnlyList<TaggedPut.Storage>? _storages;
    private IReadOnlyList<TaggedPut.BagStack>? _bags;
    private HashSet<int>? _held;

    public HomeStock(Action<string> log)
    {
        _storage = new TaggedStorage(log);
        HomePass.Dropped += Forget;
    }

    public IReadOnlyList<TaggedPut.Place> Rank(int itemConfigId) => Keep(_ranks, itemConfigId, _storage.Rank);

    public IReadOnlyList<int> TagsOf(int itemConfigId) => Keep(_tags, itemConfigId, _storage.TagsOf);

    public IReadOnlyList<TaggedPut.Storage> Storages() => HomePass.IsOpen ? _storages ??= _storage.Storages() : _storage.Storages();

    public IReadOnlyList<TaggedPut.BagStack> ShoppingBagStacks() => HomePass.IsOpen ? _bags ??= _storage.ShoppingBagStacks() : _storage.ShoppingBagStacks();

    public string TagName(int tagId) => _storage.TagName(tagId);

    /// <summary>False when no home storage holds the item, so there is no need to rank them for it. Always true outside a pass.</summary>
    public bool MayHold(ItemManager items, int itemConfigId)
    {
        if (!HomePass.IsOpen) return true;

        _held ??= Storages().SelectMany(storage => GameFarm.AllStacks(items, storage.OwnerId)).Select(stack => stack.ItemConfigId).ToHashSet();

        return _held.Contains(itemConfigId);
    }

    public TaggedPut.Result Move(long itemInstanceId, long fromOwnerId, TaggedPut.NoRoom noRoom)
    {
        try
        {
            return _storage.Move(itemInstanceId, fromOwnerId, noRoom);
        }
        finally
        {
            HomePass.Drop();
        }
    }

    public TaggedPut.Result Add(int itemConfigId, int count, TaggedPut.NoRoom noRoom)
    {
        try
        {
            return _storage.Add(itemConfigId, count, noRoom);
        }
        finally
        {
            HomePass.Drop();
        }
    }

    private static IReadOnlyList<T> Keep<T>(Dictionary<int, IReadOnlyList<T>> kept, int id, Func<int, IReadOnlyList<T>> read)
    {
        if (!HomePass.IsOpen) return read(id);

        if (!kept.TryGetValue(id, out var found)) kept[id] = found = read(id);

        return found;
    }

    private void Forget()
    {
        _ranks.Clear();
        _tags.Clear();
        _storages = null;
        _bags = null;
        _held = null;
    }
}
