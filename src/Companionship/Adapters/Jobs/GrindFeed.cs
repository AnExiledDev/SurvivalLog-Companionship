using System;
using System.Collections.Generic;
using System.Linq;
using Companionship.Core;
using ExiledToolkit;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;

namespace Companionship.Adapters.Jobs;

/// <summary>
/// Grind Animal Feed (button 80061 on a Feed Grinder, which only opens its panel). She puts finished feed in tagged
/// storage. When storage has less feed than you want, she fills the grinder and starts it the way the
/// panel's Start does (Furniture.OnFeedMillStart), and comes back when it's done.
/// </summary>
internal sealed class GrindFeed : IChoreJob
{
    private const int Job = OwnJobs.GrindFeed;
    private const string Kind = "grinder";

    private readonly TaggedStorage _storage;
    private readonly List<WentEntry> _went = new();
    private string _detail = "";
    private string _why = "";

    public GrindFeed(TaggedStorage storage) => _storage = storage;

    public int ActionId => Job;

    public IReadOnlyList<JobCheck> Check(ISettings settings)
    {
        var rows = new List<JobCheck>();

        if (GameHouse.Scene() is not { } scene) return rows;

        // Two grinders would both see the same shortage, so feed that is grinding counts as ready.
        var grinders = GameHouse.WithButton(scene, Job);
        var making = Making(grinders);
        var wants = Wants(scene, settings);

        foreach (var grinder in grinders)
        {
            if (GameHouse.Button(scene, grinder, Job) is not { } button) continue;

            var (state, why, needsYou, feed) = Look(scene, grinder, wants, making, settings);

            if (state == JobState.Due && button.IsLocked) (state, why) = (JobState.Waiting, button.LockText.Length > 0 ? button.LockText : RepairTexts.NotNow.Pick(scene.IsChinese));

            // One she would start now is on its way too.
            if (state == JobState.Due && feed != 0) making.Add(feed);

            rows.Add(new JobCheck(Job, GameHouse.Key(Job, Kind, grinder.InstanceId), state, GameLooks.JobName(Job), GameHouse.Name(scene, grinder), why) { NeedsYou = needsYou });
        }

        return rows;
    }

    public JobPlan? Plan(JobCheck check, ISettings settings)
    {
        if (GameHouse.Scene() is not { } scene || !GameHouse.TryId(check.Key, Job, Kind, out var id) || GameHouse.Find(scene, id, Job) is not { } grinder) return null;

        if (GameHouse.Button(scene, grinder, Job) is not { IsLocked: false }) return null;

        _went.Clear();
        _detail = "";
        _why = "";

        return new JobPlan(id, Job) { OnArrive = () => Work(id, settings) };
    }

    public JobOutcome Finish(JobCheck check, bool ranToEnd, ISettings settings)
    {
        var went = _went.ToList();

        _went.Clear();

        if (went.Count == 0 && _detail.Length == 0) return new JobOutcome(false, went, _why.Length > 0 ? _why : HerTexts.Error.Pick(GameLanguage.IsChinese()));

        return new JobOutcome(true, went, "") { Detail = _detail };
    }

    /// <summary>Feed is what she would grind, 0 when she would only empty the grinder or do nothing.</summary>
    private (JobState State, string Why, bool NeedsYou, int Feed) Look(HomeScene scene, Furniture grinder, IReadOnlyList<FeedWant> wants, IReadOnlyList<int> making, ISettings settings)
    {
        var isChinese = scene.IsChinese;

        if (grinder._feedMillComp is not { } mill || mill.IsBusy()) return (JobState.NotDue, PenTexts.Grinding.Pick(isChinese), false, 0);

        if (grinder.FindFeedMillProduct() != null) return (JobState.Due, PenTexts.FeedReady.Pick(isChinese), false, 0);

        if (wants.Count == 0) return (JobState.NotDue, PenTexts.NoAnimals.Pick(isChinese), false, 0);

        var keepReady = settings.Number(Settings.GrindKeepReady);
        var next = PenDue.NextFeed(wants.Select(want => want.Feeds).ToList(), Ready, keepReady, feed => Ingredients(scene, grinder, feed, settings) != null);

        if (next == null) return (JobState.NotDue, wants[0].Pen.Length > 0 ? PenTexts.PenFeedFine.Pick(isChinese) : PenTexts.FeedFine.Say(isChinese, GameHouse.ItemName(wants[0].Feeds[0]), Ready(wants[0].Feeds[0])), false, 0);

        var want = wants[next.Want];
        var isPen = want.Pen.Length > 0;
        var name = isPen ? want.Pen : GameHouse.ItemName(want.Feeds[0]);

        if (next.Feed == 0) return (JobState.Waiting, (isPen ? PenTexts.NoPenIngredients : PenTexts.NoIngredients).Say(isChinese, name), true, 0);

        if (scene.World._PowerManager?.IsPowerOff() == true) return (JobState.Waiting, PenTexts.NoPower.Pick(isChinese), false, 0);

        return (JobState.Due, (isPen ? PenTexts.PenFeedLow : PenTexts.FeedLow).Say(isChinese, name, next.Have, keepReady), false, next.Feed);

        int Ready(int feed) => GamePens.FeedCount(scene, _storage, feed) + making.Count(made => made == feed);
    }

    /// <summary>The feed picked, or for each pen with animals the feeds they eat.</summary>
    private static IReadOnlyList<FeedWant> Wants(HomeScene scene, ISettings settings)
    {
        if (PenDue.Feed(settings.Choice(Settings.GrindFeed)) is var picked && picked != 0) return new[] { new FeedWant("", new[] { picked }) };

        var wants = new List<FeedWant>();

        foreach (var pen in GamePens.Pens(scene))
        {
            if (pen.Furniture.HusbandryFoodNeed(pen.Animals) <= 0) continue;

            var feeds = GamePens.FeedsFor(pen);

            // Two pens that eat the same feeds share the same stock.
            if (feeds.Count > 0 && !wants.Any(want => want.Feeds.SequenceEqual(feeds))) wants.Add(new FeedWant(pen.Name, feeds));
        }

        return wants;
    }

    /// <summary>Empties the grinder, then fills and starts it when more feed is wanted. Returns false so its panel never opens.</summary>
    private bool Work(long id, ISettings settings)
    {
        if (GameHouse.Scene() is not { } scene || GameHouse.Find(scene, id, Job) is not { } grinder || grinder._feedMillComp is not { } mill || mill.IsBusy()) return false;

        if (grinder.FindFeedMillProduct() is { } product && !PutAway(scene, grinder, product.InstanceId, settings))
        {
            grinder.OnFeedMillBinChanged();

            return false;
        }

        var next = Look(scene, grinder, Wants(scene, settings), Making(GameHouse.WithButton(scene, Job)), settings);

        if (next.State == JobState.Due && next.Feed != 0) Start(scene, grinder, mill, next.Feed, settings);

        grinder.OnFeedMillBinChanged();

        return false;
    }

    /// <summary>Sets the feed, puts away what it can't use, adds the ingredients and starts it. The game tells the player when a start fails, so all it needs is checked first.</summary>
    private void Start(HomeScene scene, Furniture grinder, FeedMillComponent mill, int feed, ISettings settings)
    {
        var isChinese = scene.IsChinese;

        if (Ingredients(scene, grinder, feed, settings) is not { } picked) return;

        mill.SetRecipe(feed);

        var idle = grinder.EvaluateFeedMill(feed).Idle;

        for (var i = (idle?.Count ?? 0) - 1; i >= 0; i--) PutAway(scene, grinder, idle![i], settings);

        var moved = picked.Sum(stack => GamePens.MoveInto(scene, stack.ItemId, stack.OwnerId, grinder.InstanceId));
        var ready = grinder.EvaluateFeedMill(feed);

        _why = (picked.Count > 0 && moved == 0 ? HouseTexts.TookNothing : PenTexts.NotStarted).Pick(isChinese);

        if (!ready.AllNeedsMet || ready.Participants.Count == 0) return;

        if (grinder.OnFeedMillStart()) _detail = PenTexts.Started.Say(isChinese, GameHouse.ItemName(feed));
    }

    /// <summary>Moves a stack out of the grinder into tagged storage. False when some of it stayed.</summary>
    private bool PutAway(HomeScene scene, Furniture grinder, long itemId, ISettings settings)
    {
        if (scene.Items.GetItemData(itemId) is not { } item) return true;

        var configId = item.ItemConfigId;
        var result = _storage.Move(itemId, grinder.InstanceId, GameHouse.NoRoom(settings));

        _went.AddRange(GameHouse.Went(result, configId, scene.IsChinese));

        if (result.Reason != TaggedPut.Reason.None) _why = GameHouse.Why(result.Reason, scene.IsChinese);

        return result.Count(TaggedPut.Where.Waiting) == 0;
    }

    /// <summary>What she adds from storage tagged for food, null when an ingredient is missing.</summary>
    private IReadOnlyList<GrindStack>? Ingredients(HomeScene scene, Furniture grinder, int feed, ISettings settings)
    {
        var needs = new List<int>();
        var have = new Dictionary<int, int>();
        var recipe = FeedMillConfig.GetRecipeNeeds(feed);
        var inBin = grinder.EvaluateFeedMill(feed).NeedCounts;

        for (var i = 0; recipe != null && i < recipe.Count; i++)
        {
            needs.Add(recipe[i]);
            have[recipe[i]] = inBin != null && inBin.TryGetValue(recipe[i], out var count) ? count : 0;
        }

        if (needs.Count == 0) return null;

        var stacks = new List<GrindStack>();

        foreach (var (owner, isFood) in GamePens.FoodStorages(scene, _storage))
        {
            if (!isFood) continue;

            foreach (var item in GameHouse.Held(scene.Items, owner))
            {
                if (GameFarm.ItemRow(scene.Config, item.ItemConfigId) is not { } row || GamePens.IsFeed(row)) continue;

                if (!FeedMillConfig.IsIngredientAccepted(feed, row.ID) || !GamePens.IsSpare(scene, item, row)) continue;

                stacks.Add(new GrindStack(item.InstanceId, owner, row.ID, row.SubCategory, GamePens.DaysLeft(scene, item, row), row.TradeValue));
            }
        }

        return PenDue.Ingredients(stacks, needs, have, settings.Number(Settings.GrindIngredients));
    }

    /// <summary>The feed each grinder is grinding now, or has ready.</summary>
    private static List<int> Making(IEnumerable<Furniture> grinders)
    {
        var making = new List<int>();

        foreach (var grinder in grinders)
        {
            if (grinder._feedMillComp is not { } mill) continue;

            if (mill.IsBusy()) making.Add(mill.FrozenFeedId);
            else if (grinder.FindFeedMillProduct() is { } product) making.Add(product.ItemConfigId);
        }

        return making;
    }

    /// <summary>Feeds she keeps ready together. Pen is "" for the one feed picked in the settings.</summary>
    private sealed record FeedWant(string Pen, IReadOnlyList<int> Feeds);
}
