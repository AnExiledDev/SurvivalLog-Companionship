using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Companionship.Core;
using ExiledToolkit.Kit;
using ExiledToolkit.Game;
using GameCore.HotUpdate.Battle.Logic;
using GameCore.HotUpdate.ReduxUI;

namespace Companionship.Adapters.Jobs;

/// <summary>
/// Feed the Rat Cages (button 1790 on a rat cage, action 1990, which only opens the cage's panel). A cage with live
/// rats whose food lasts fewer days than picked gets food from storage tagged for food, the way the panel's Add all
/// picks it: anything with food value that isn't a rat. Dishes are left alone. With Add rats on, she first fills an
/// empty slot with an intact live rat from home storage (Furniture.OnRatCageMouseAdd). Days are counted with the
/// rate a rat eats now (RatCageComponent.GetEffectiveFoodRate), which the Large Feed Trough and Careful Feeding
/// upgrades lower. The cage's panel counts days with the same rate.
/// </summary>
internal sealed class FeedRatCages : IChoreJob
{
    private const int Job = 1790;
    private const string Kind = "cage";

    /// <summary>The Dishes storage tag. Cooked food stays for people.</summary>
    private const int DishesTag = 1002;

    private const int MaxRatAdds = 20;

    private readonly TaggedStorage _storage;
    private readonly List<WentEntry> _went = new();
    private string _cageName = "";
    private float _daysBefore;
    private float _daysAfter;

    public FeedRatCages(TaggedStorage storage) => _storage = storage;

    public int ActionId => Job;

    public IReadOnlyList<JobCheck> Check(ISettings settings)
    {
        if (GameHouse.Scene() is not { } scene) return Array.Empty<JobCheck>();

        var rows = new List<JobCheck>();
        var isAddingRats = settings.IsOn(Settings.RatCagesAddRats);
        var hasRats = isAddingRats && LiveRats(scene).Count > 0;

        foreach (var cage in GameHouse.WithButton(scene, Job))
        {
            if (Row(scene, cage, settings, hasRats) is { } row) rows.Add(row);
        }

        return rows;
    }

    public JobPlan? Plan(JobCheck check, ISettings settings)
    {
        if (GameHouse.Scene() is not { } scene || !GameHouse.TryId(check.Key, Job, Kind, out var id)) return null;

        if (GameHouse.Find(scene, id, Job) is not { } cage || CageOf(cage) is not { } rats || GameHouse.Button(scene, cage, Job) is not { IsLocked: false }) return null;

        _went.Clear();
        _cageName = GameHouse.Name(scene, cage);
        _daysBefore = HouseDue.CageDays(cage.GetRatCageFoodPool(), rats.AliveMouseCount(), rats.GetEffectiveFoodRate());
        _daysAfter = _daysBefore;

        return new JobPlan(cage.InstanceId, Job) { OnArrive = () => Feed(id, settings) };
    }

    public JobOutcome Finish(JobCheck check, bool ranToEnd, ISettings settings)
    {
        var isChinese = GameLanguage.IsChinese();
        var went = _went.ToList();

        _went.Clear();

        if (went.Count == 0) return new JobOutcome(false, went, HouseTexts.TookNothing.Pick(isChinese));

        return new JobOutcome(true, went, "") { Detail = HouseTexts.Fed.Say(isChinese, _cageName, Days(_daysBefore), Days(_daysAfter)) };
    }

    private JobCheck? Row(HomeScene scene, Furniture cage, ISettings settings, bool hasRats)
    {
        if (GameHouse.Button(scene, cage, Job) is not { } button || CageOf(cage) is not { } rats) return null;

        var key = GameHouse.Key(Job, Kind, cage.InstanceId);
        var what = GameHouse.ButtonName(scene, Job);
        var where = GameHouse.Name(scene, cage);
        var isChinese = scene.IsChinese;
        var live = rats.AliveMouseCount();
        var food = cage.GetRatCageFoodPool();
        var days = settings.Number(Settings.RatCagesDays);
        var canAddRats = hasRats && !rats.IsFull();
        var isHungry = HouseDue.IsCageDue(food, live, rats.GetEffectiveFoodRate(), days);
        var daysLeft = HouseDue.CageDays(food, live, rats.GetEffectiveFoodRate());

        if (!isHungry && !canAddRats)
        {
            var why = live == 0 ? HouseTexts.CageEmpty.Pick(isChinese) : FoodLasts(HouseTexts.CageFine, daysLeft, isChinese);

            return new JobCheck(Job, key, JobState.NotDue, what, where, why);
        }

        if (isHungry && !canAddRats && FoodFor(scene, cage).Count == 0)
        {
            return new JobCheck(Job, key, JobState.Waiting, what, where, HouseTexts.NoRatFood.Pick(isChinese)) { NeedsYou = true };
        }

        if (button.IsLocked) return new JobCheck(Job, key, JobState.Waiting, what, where, button.LockText.Length > 0 ? button.LockText : RepairTexts.NotNow.Pick(isChinese));

        var dueWhy = isHungry ? FoodLasts(HouseTexts.CageLow, daysLeft, isChinese) : HouseTexts.CageHasRoom.Say(isChinese, rats.MaxMouseSlots, live);

        return new JobCheck(Job, key, JobState.Due, what, where, dueWhy);
    }

    /// <summary>Adds rats if set, then food until it lasts the days picked. Returns false so the panel action never runs.</summary>
    private bool Feed(long cageId, ISettings settings)
    {
        if (GameHouse.Scene() is not { } scene || GameHouse.Find(scene, cageId, Job) is not { } cage || CageOf(cage) is not { } rats) return false;

        if (settings.IsOn(Settings.RatCagesAddRats)) AddRats(scene, cage, rats);

        var live = rats.AliveMouseCount();
        var short_ = HouseDue.FoodShort(cage.GetRatCageFoodPool(), live, rats.GetEffectiveFoodRate(), settings.Number(Settings.RatCagesDays));

        if (live > 0 && short_ > 0) AddFood(scene, cage, short_, settings.Choice(Settings.RatCagesFood));

        _daysAfter = HouseDue.CageDays(cage.GetRatCageFoodPool(), rats.AliveMouseCount(), rats.GetEffectiveFoodRate());

        return false;
    }

    /// <summary>Moves whole stacks into the cage's food, the way the panel's Add all does (ItemManager.TryQuickMoveItem).</summary>
    private void AddFood(HomeScene scene, Furniture cage, float short_, string order)
    {
        var moved = 0;

        foreach (var stack in HouseDue.PickFood(FoodFor(scene, cage), short_, order))
        {
            var count = MoveIntoCage(scene, stack, cage);

            if (count == 0) continue;

            moved++;
            _went.Add(Went(stack.ItemConfigId, count));
        }

        if (moved > 0) cage.OnRatCageFoodChanged();
    }

    /// <summary>
    /// The quick move tops up stacks first and packs the rest, and keeps what went even when the rest has no room, so
    /// what moved is read from the stack left behind, whatever it returns.
    /// </summary>
    private static int MoveIntoCage(HomeScene scene, RatFood stack, Furniture cage)
    {
        var before = CountLeft(scene, stack.ItemId, stack.OwnerId);

        scene.Items.TryQuickMoveItem(stack.ItemId, stack.OwnerId, cage.InstanceId, true);

        return before - CountLeft(scene, stack.ItemId, stack.OwnerId);
    }

    /// <summary>Fills empty slots with intact live rats, one at a time, until the cage is full or the rats run out.</summary>
    private void AddRats(HomeScene scene, Furniture cage, RatCageComponent rats)
    {
        var added = new Dictionary<int, int>();
        var tries = 0;

        foreach (var rat in LiveRats(scene))
        {
            var ratId = rat.InstanceId;
            var configId = rat.ItemConfigId;
            var ownerId = rat.OwnerId;

            while (!rats.IsFull() && tries < MaxRatAdds && IsStillThere(scene, ratId, ownerId))
            {
                var before = rats.AliveMouseCount();

                cage.OnRatCageMouseAdd(ratId);
                tries++;

                if (rats.AliveMouseCount() <= before) break;

                added[configId] = added.GetValueOrDefault(configId) + 1;
            }
        }

        _went.AddRange(added.Select(entry => Went(entry.Key, entry.Value)));
    }

    /// <summary>
    /// The food a cage takes from storage tagged for food (not dishes): food value above 0 and not a rat, the panel's
    /// rule. DaysLeft is the shelf life the game shows.
    /// </summary>
    private List<RatFood> FoodFor(HomeScene scene, Furniture cage)
    {
        var owners = _storage.Storages().Where(home => home.Tags.Any(tag => tag != DishesTag && PanelJson.FoodTags.Contains(tag))).Select(home => home.OwnerId);
        var nowHours = scene.Now / 3600f;
        var food = new List<RatFood>();

        foreach (var owner in owners)
        {
            foreach (var item in GameHouse.Held(scene.Items, owner))
            {
                var row = scene.Config.Get_Config_Item(item.ItemConfigId);

                if (row == null || Reducer_Web_RatCage.RAT_CONFIG_IDS.Contains(item.ItemConfigId)) continue;

                // A dish can sit in a storage that has another food tag too. Those are for you and her.
                if (scene.World._CodexManager is { } codex && GameKitchen.IsDish(scene.Config, codex, item.ItemConfigId)) continue;

                var each = cage.GetRatCageFoodSatiety(item);

                if (each <= 0) continue;

                food.Add(new RatFood(item.InstanceId, owner, item.ItemConfigId, item.ItemCount, each, ItemManager.GetRemainingShelfDays(row, item, nowHours), row.TradeValue));
            }
        }

        return food;
    }

    /// <summary>Intact live rats in any home storage, the ones a cage takes (Furniture.OnRatCageMouseAdd).</summary>
    private List<ItemData> LiveRats(HomeScene scene)
    {
        var rats = new List<ItemData>();
        var cage = GameHouse.WithButton(scene, Job).FirstOrDefault();

        if (cage == null) return rats;

        foreach (var home in _storage.Storages())
        {
            rats.AddRange(GameHouse.Held(scene.Items, home.OwnerId).Where(item => RatCageComponent.LiveToCorpse.ContainsKey(item.ItemConfigId) && cage.IsIntactLiveMouse(item)));
        }

        return rats;
    }

    /// <summary>Whether the stack is still in its storage. A used up stack can stay in the item pool with its old id.</summary>
    private static bool IsStillThere(HomeScene scene, long itemId, long ownerId) => CountLeft(scene, itemId, ownerId) > 0;

    private static int CountLeft(HomeScene scene, long itemId, long ownerId) =>
        scene.Items.GetItemData(itemId) is { } item && item.OwnerId == ownerId ? item.ItemCount : 0;

    private static RatCageComponent? CageOf(Furniture cage) => AgentTools.GetAgentComponent<RatCageComponent>(cage);

    // A cage whose rats eat nothing never runs out of food, so it shows "-".
    private static string FoodLasts(Counted line, float days, bool isChinese) =>
        days >= float.MaxValue ? line.Many.Say(isChinese, Days(days)) : line.SayAmount(isChinese, Math.Max(0, days), 1);

    private static string Days(float days) => days >= float.MaxValue ? "-" : Math.Max(0, days).ToString("0.#", CultureInfo.InvariantCulture);

    private WentEntry Went(int itemConfigId, int count)
    {
        var look = GameLooks.Item(itemConfigId);

        return new WentEntry(0, "", 0, itemConfigId, count, look?.Name ?? "", look?.Icon ?? "", _cageName, "");
    }
}
