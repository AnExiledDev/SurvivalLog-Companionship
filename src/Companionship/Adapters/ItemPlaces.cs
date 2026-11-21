using System.Collections.Generic;
using System.Linq;
using Companionship.Core;
using ExiledToolkit.Game;

namespace Companionship.Adapters;

/// <summary>
/// For the panel: how many of each item tagged storage holds and where a new one goes, the best tagged storage or
/// the tag nothing has yet.
/// </summary>
internal sealed class ItemPlaces
{
    private readonly TaggedStorage _storage;

    public ItemPlaces(TaggedStorage storage) => _storage = storage;

    public IReadOnlyDictionary<int, ItemPlace> For(IReadOnlyCollection<int> itemIds)
    {
        var places = new Dictionary<int, ItemPlace>();

        if (GameFarm.Scene() is not { } scene) return places;

        foreach (var itemId in itemIds.Where(id => id > 0).Distinct())
        {
            var have = GameFarm.Tagged(_storage, scene.Items, itemId);
            var best = _storage.Rank(itemId).FirstOrDefault()?.Name;

            places[itemId] = StockCheck.Place(have, best, _storage.TagsOf(itemId));
        }

        return places;
    }
}
