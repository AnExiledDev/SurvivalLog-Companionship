using System;
using System.Collections.Generic;
using System.Linq;
using Companionship.Core;
using ExiledToolkit;
using ExiledToolkit.Game;
using GameCore.HotUpdate.Battle.Logic;

namespace Companionship.Adapters.Jobs;

/// <summary>
/// Organize Plastic Bags (1654): she walks to the shopping bags by the front door and moves everything that has a
/// tagged storage into it. Button 1654 is a menu entry with no action and sits on no furniture, so she uses the bags'
/// Search button (1721 on furniture 1024) to walk there, and the move is done in code when she arrives. The Search
/// action itself never runs: it would open the bag for the player.
/// </summary>
internal sealed class OrganizeBags : IChoreJob
{
    private const int Job = 1654;
    private const int BagFurniture = 1024;
    private const int SearchButton = 1721;
    private const string Key = "1654:bags";

    private readonly TaggedStorage _storage;
    private readonly List<WentEntry> _went = new();
    private TaggedPut.Reason _why = TaggedPut.Reason.None;
    private int _lastDoneDay = -1;

    public OrganizeBags(TaggedStorage storage) => _storage = storage;

    public int ActionId => Job;

    public IReadOnlyList<JobCheck> Check(ISettings settings)
    {
        if (GameHouse.Scene() is not { } scene || Bag(scene) is not { } bag) return Array.Empty<JobCheck>();

        var stacks = _storage.ShoppingBagStacks();

        if (stacks.Count == 0) return Array.Empty<JobCheck>();

        var what = GameHouse.ButtonName(scene, Job);
        var where = GameHouse.Name(scene, bag);
        var isChinese = scene.IsChinese;
        var toPutAway = stacks.Count(stack => stack.HasStorage);

        if (toPutAway == 0) return new[] { new JobCheck(Job, Key, JobState.Waiting, what, where, HouseTexts.BagsNoStorage.Pick(isChinese)) };

        if (settings.Choice(Settings.BagsWhen) == "EveryEvening" && !HouseDue.IsEveningDue(scene.Now, _lastDoneDay))
        {
            return new[] { new JobCheck(Job, Key, JobState.NotDue, what, where, HouseTexts.BagsThisEvening.Pick(isChinese)) };
        }

        return new[] { new JobCheck(Job, Key, JobState.Due, what, where, HouseTexts.BagsToPutAway.Say(isChinese, toPutAway)) };
    }

    public JobPlan? Plan(JobCheck check, ISettings settings)
    {
        if (GameHouse.Scene() is not { } scene || Bag(scene) is not { } bag) return null;

        _went.Clear();
        _why = TaggedPut.Reason.None;

        return new JobPlan(bag.InstanceId, SearchButton) { OnArrive = PutAway };
    }

    public JobOutcome Finish(JobCheck check, bool ranToEnd, ISettings settings)
    {
        var isChinese = GameLanguage.IsChinese();
        var went = _went.ToList();

        _went.Clear();

        if (went.Count == 0) return new JobOutcome(false, went, GameHouse.Why(_why, isChinese));

        _lastDoneDay = GameTime.Read()?.Day ?? _lastDoneDay;

        return new JobOutcome(true, went, "");
    }

    /// <summary>Moves every stack with a storage. Returns false so the bag's Search action never runs.</summary>
    private bool PutAway()
    {
        var isChinese = GameLanguage.IsChinese();

        foreach (var stack in _storage.ShoppingBagStacks().Where(stack => stack.HasStorage))
        {
            var result = _storage.Move(stack.ItemInstanceId, stack.BagOwnerId, TaggedPut.NoRoom.WaitForRoom);

            _went.AddRange(GameHouse.Went(result, stack.ItemConfigId, isChinese));

            if (result.Reason != TaggedPut.Reason.None) _why = result.Reason;
        }

        return false;
    }

    /// <summary>The shopping bag furniture she walks to, while its Search button shows.</summary>
    private static Furniture? Bag(HomeScene scene) =>
        GameHouse.WithButton(scene, SearchButton).FirstOrDefault(furniture => furniture.AgentConfigId == BagFurniture && GameHouse.Button(scene, furniture, SearchButton) != null);
}
