using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit;

namespace Companionship.Core;

/// <summary>A storage tag one of her jobs puts things under, and that job's name in the game's language.</summary>
public sealed record TagUser(int TagId, string Who);

/// <summary>
/// The storage cards under Needs you. An item is stuck in a shopping bag when no home storage is tagged for it. A tag
/// counts as full once its storages are 90% used, so you hear about it before she has nowhere to put the next harvest.
/// </summary>
public static class StorageNeeds
{
    // All Food matches every food, so it never names what's missing or where a thing is kept.
    private const int AllFood = 1001;
    private const int Craft = 37;

    /// <summary>
    /// The items in the bags that no storage is tagged for, once per item, in bag order. TagName is the tag to add: the
    /// first of its tags no storage has, else its first tag. item gives the name and icon, null for an unknown item.
    /// </summary>
    public static IReadOnlyList<StuckInBag> Stuck(
        IReadOnlyList<TaggedPut.BagStack> stacks,
        IReadOnlyList<StorageView> storages,
        Func<int, (string Name, string Icon)?> item,
        Func<int, string> tagName)
    {
        var stuck = new List<StuckInBag>();
        var seen = new HashSet<int>();

        foreach (var stack in stacks)
        {
            if (stack.HasStorage || seen.Contains(stack.ItemConfigId)) continue;

            if (MissingTag(stack.Tags, storages) is not { } tag || item(stack.ItemConfigId) is not { } found) continue;

            seen.Add(stack.ItemConfigId);
            stuck.Add(new StuckInBag(stack.ItemConfigId, found.Name, found.Icon, tagName(tag)));
        }

        return stuck;
    }

    /// <summary>The tag an item is kept under: the first of its tags some storage has, else its first tag. Null when it has none.</summary>
    public static int? StoreTag(IReadOnlyList<int> itemTags, IReadOnlyList<StorageView> storages) =>
        FirstWantedOrFirst(Named(itemTags), tag => HasStorage(tag, storages));

    /// <summary>
    /// Which tags her jobs put things under, in tab and job order: each job's result tags, and for Craft the tag each
    /// item it keeps in stock is kept under. Every job counts, on or off, the same as the Settings tab's tag table.
    /// stockTags is each kept item's own tags.
    /// </summary>
    public static IReadOnlyList<TagUser> Users(
        IReadOnlyDictionary<int, IReadOnlyList<int>> resultTags,
        IReadOnlyList<IReadOnlyList<int>> stockTags,
        IReadOnlyList<StorageView> storages,
        Func<int, string> jobName)
    {
        var users = new List<TagUser>();

        foreach (var job in Chores.Tabs.SelectMany(tab => tab.Jobs))
        {
            var who = jobName(job.ActionId);

            if (resultTags.TryGetValue(job.ActionId, out var tags)) users.AddRange(tags.Select(tag => new TagUser(tag, who)));

            if (job.ActionId != Craft) continue;

            foreach (var itemTags in stockTags)
            {
                if (StoreTag(itemTags, storages) is { } tag) users.Add(new TagUser(tag, who));
            }
        }

        return users;
    }

    /// <summary>
    /// The tags her jobs put things under whose storages are at least 90% full, by tag id. A tag no storage has is left
    /// out: the stuck-in-bag card covers that. Who lists each job once, in the order users came in.
    /// </summary>
    public static IReadOnlyList<FullTag> Full(IReadOnlyList<TagUser> users, IReadOnlyList<StorageView> storages, Func<int, string> tagName)
    {
        var full = new List<FullTag>();

        foreach (var tag in users.Select(user => user.TagId).Distinct().OrderBy(tag => tag))
        {
            var tagged = storages.Where(storage => storage.Tags.Contains(tag)).ToList();
            var used = tagged.Sum(storage => storage.Used);
            var cap = tagged.Sum(storage => storage.Cap);

            if (cap <= 0 || used * 10L < cap * 9L) continue;

            var who = users.Where(user => user.TagId == tag).Select(user => user.Who).Distinct().ToList();

            full.Add(new FullTag(tag, tagName(tag), tagged.Select(storage => storage.Name).ToList(), tagged[0].Icon, used, cap, who));
        }

        return full;
    }

    /// <summary>
    /// The Settings tab's tag table: each tag her jobs put things under, by tag id, with each job that does once, in
    /// the order users came in.
    /// </summary>
    public static IReadOnlyList<TagUse> Uses(IReadOnlyList<TagUser> users) =>
        users.GroupBy(user => user.TagId)
            .OrderBy(group => group.Key)
            .Select(group => new TagUse(group.Key, group.Select(user => user.Who).Distinct().ToList()))
            .ToList();

    private static int? MissingTag(IReadOnlyList<int> itemTags, IReadOnlyList<StorageView> storages) =>
        FirstWantedOrFirst(Named(itemTags), tag => !HasStorage(tag, storages));

    private static bool HasStorage(int tag, IReadOnlyList<StorageView> storages) => storages.Any(storage => storage.Tags.Contains(tag));

    // The first tag that is wanted, else the first tag, so a card can still name one. Null when there are none.
    private static int? FirstWantedOrFirst(List<int> tags, Func<int, bool> isWanted)
    {
        foreach (var tag in tags)
        {
            if (isWanted(tag)) return tag;
        }

        return tags.Count > 0 ? tags[0] : null;
    }

    // An item only All Food takes still needs a name for the card, so All Food stays when it is the only tag.
    private static List<int> Named(IReadOnlyList<int> itemTags)
    {
        var named = itemTags.Where(tag => tag != AllFood).ToList();

        return named.Count > 0 ? named : itemTags.ToList();
    }
}
