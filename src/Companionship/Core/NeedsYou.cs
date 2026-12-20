using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Kit;

namespace Companionship.Core;

/// <summary>
/// An item in a shopping bag that no storage is tagged for. Name and TagName are in the game's language; Icon is the
/// item's picture for the web UI.
/// </summary>
public sealed record StuckInBag(int ItemId, string Name, string Icon, string TagName);

/// <summary>
/// A storage tag whose storages are at least 90% full, counted together. Storages are their names, Who is the jobs
/// that put that tag's items there (in the game's language), and Icon is the first storage's picture.
/// </summary>
public sealed record FullTag(int TagId, string TagName, IReadOnlyList<string> Storages, string Icon, int Used, int Cap, IReadOnlyList<string> Who);

/// <summary>One Needs you card with a key that stays the same while the problem lasts, so its toast shows once.</summary>
public sealed record Need(string Key, NeedItem Item);

/// <summary>
/// The Needs you list: items stuck in a shopping bag, full storage tags, then jobs waiting on something only you can
/// fix. Its count is the badge on the panel button.
/// </summary>
public static class NeedsYou
{
    public static IReadOnlyList<Need> From(
        IReadOnlyList<JobCheck> checks,
        IReadOnlyList<StuckInBag> stuck,
        IReadOnlyList<FullTag> full,
        Func<int, string> jobIcon,
        bool isChinese)
    {
        var needs = new List<Need>();

        needs.AddRange(stuck.Select(item => InBag(item, isChinese)));
        needs.AddRange(full.Select(tag => Full(tag, isChinese)));
        needs.AddRange(checks.Where(check => check.State == JobState.Waiting && check.NeedsYou).Select(check => Waiting(check, jobIcon, isChinese)));

        return needs;
    }

    private static Need InBag(StuckInBag item, bool isChinese) => new("bag:" + item.ItemId, new NeedItem(
        PickerTexts.InBagTitle.Say(isChinese, item.Name),
        PickerTexts.InBagText.Say(isChinese, item.TagName),
        item.Icon,
        "settings",
        PickerTexts.SeeStorageTags.Pick(isChinese)));

    private static Need Full(FullTag tag, bool isChinese) => new("full:" + tag.TagId, new NeedItem(
        PickerTexts.FullTitle.Say(isChinese, JoinTexts.List(isChinese, tag.Storages), tag.Used, tag.Cap),
        PickerTexts.FullText.Say(isChinese, JoinTexts.ListWithAnd(isChinese, tag.Who), tag.TagName),
        tag.Icon,
        "settings",
        PickerTexts.SeeStorageTags.Pick(isChinese)));

    private static Need Waiting(JobCheck check, Func<int, string> jobIcon, bool isChinese)
    {
        var tabId = Chores.TryFind(check.ActionId, out var tab, out _, out _) ? tab.Id : "today";
        var tabName = PickerTexts.TabNames.TryGetValue(tabId, out var name) ? name.Pick(isChinese) : "";

        return new Need("check:" + check.Key, new NeedItem(
            check.What,
            PickerTexts.WhereAndWhy.Say(isChinese, check.Where, check.Why),
            jobIcon(check.ActionId),
            tabId,
            PickerTexts.OpenTab.Say(isChinese, tabName)));
    }
}

/// <summary>
/// Which Needs you cards have been seen, so each one toasts once. A card that goes away and comes back toasts again.
/// </summary>
public sealed class NeedsSeen
{
    private HashSet<string> _seen = new();

    /// <summary>The cards in <paramref name="now"/> that were not there last time. Remembers <paramref name="now"/> for next time.</summary>
    public IReadOnlyList<Need> New(IReadOnlyList<Need> now)
    {
        var fresh = now.Where(need => !_seen.Contains(need.Key)).ToList();

        _seen = new HashSet<string>(now.Select(need => need.Key));

        return fresh;
    }
}
