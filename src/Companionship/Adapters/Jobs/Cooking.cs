using System;
using System.Collections.Generic;
using System.Linq;
using Companionship.Core;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;

namespace Companionship.Adapters.Jobs;

/// <summary>
/// Cooking, button 1700 on a stove. She keeps the storage tagged for dishes (1002) at the KeepReady count: she cooks
/// the dish best for the BestFor stat on a ready stove, and when a stove is done she takes the dish to tagged storage.
/// Cook a Meal's asks ("1700:ask:Satiety") cook one dish for that stat. The game's Cook button opens a screen, so the
/// work happens when she gets to the stove: GameKitchen fills the pot and starts it the way Cooking Hub does.
/// </summary>
internal sealed class Cooking : IChoreJob
{
    private const int Button = 1700;
    private const string KeepKey = "1700:keep";
    private const string AskStart = "1700:ask:";
    private const string DishStart = "1700:dish:";

    private readonly GameKitchen _kitchen;
    private readonly Dictionary<string, Result> _results = new();

    public Cooking(GameKitchen kitchen)
    {
        _kitchen = kitchen;
    }

    /// <summary>What happened at the stove: the dish she started, or where the dish she took went, or why neither.</summary>
    private sealed record Result(CookChoice? Cooked, IReadOnlyList<WentEntry> Went, Phrase? Failed);

    public int ActionId => Button;

    public IReadOnlyList<JobCheck> Check(ISettings settings)
    {
        var checks = new List<JobCheck>();
        var isChinese = GameLanguage.IsChinese();

        if (_kitchen.Read(isChinese) is not { } kitchen) return checks;

        var what = GameLooks.JobName(Button);

        checks.Add(KeepCheck(kitchen, what, settings, isChinese));

        foreach (var dish in _kitchen.WaitingDishes().Where(dish => !_kitchen.IsForHer(dish.StoveId)).GroupBy(dish => dish.StoveId).Select(group => group.First()))
        {
            var stove = dish.StoveName;

            checks.Add(new JobCheck(Button, DishStart + dish.StoveId, JobState.Due, what, stove, KitchenTexts.DishReady.Say(isChinese, dish.Name, stove)));
        }

        return checks;
    }

    public JobPlan? Plan(JobCheck check, ISettings settings)
    {
        _results.Remove(check.Key);

        if (TryLong(check.Key, DishStart, out var stoveId)) return PlanPickUp(check.Key, stoveId);

        var stat = check.Key == KeepKey ? BestFor(settings) : TryStat(check.Key);

        if (stat is not { } cookFor || _kitchen.Best(cookFor) is not { } choice) return null;

        return new JobPlan(choice.Stove.Id, Button) { OnArrive = () => Cook(check.Key, cookFor, choice.Stove.Id) };
    }

    public JobOutcome Finish(JobCheck check, bool ranToEnd, ISettings settings)
    {
        var isChinese = GameLanguage.IsChinese();
        var result = _results.TryGetValue(check.Key, out var found) ? found : null;

        _results.Remove(check.Key);

        if (ranToEnd && result?.Cooked is { } cooked)
        {
            return new JobOutcome(true, Array.Empty<WentEntry>(), "") { Detail = KitchenTexts.Cooks.Say(isChinese, cooked.Recipe.Dish.Name, cooked.Stove.Name) };
        }

        if (ranToEnd && result is { Failed: null }) return new JobOutcome(true, result.Went, "");

        var why = result?.Failed ?? HerTexts.Interrupted;

        return new JobOutcome(false, result?.Went ?? Array.Empty<WentEntry>(), why.Pick(isChinese));
    }

    /// <summary>
    /// The keep check: waits for you with no storage tagged for dishes, rests while there are enough, and otherwise
    /// says why she can't cook when there is no dish to make.
    /// </summary>
    private JobCheck KeepCheck(CookKitchen kitchen, string what, ISettings settings, bool isChinese)
    {
        var tag = _kitchen.TagName(GameKitchen.DishesTag);

        if (!_kitchen.HasDishStorage()) return new JobCheck(Button, KeepKey, JobState.Waiting, what, "", KitchenTexts.NoDishStorage.Say(isChinese, tag)) { NeedsYou = true };

        var count = _kitchen.DishCount();
        var keep = settings.Number(Settings.CookingKeepReady);
        var low = KitchenTexts.DishesLow.Say(isChinese, keep, count, tag);

        if (count >= keep) return new JobCheck(Button, KeepKey, JobState.NotDue, what, "", low);

        if (_kitchen.Best(BestFor(settings)) is { } choice) return new JobCheck(Button, KeepKey, JobState.Due, what, choice.Stove.Name, low);

        return new JobCheck(Button, KeepKey, JobState.Waiting, what, "", WhyNot(kitchen).Pick(isChinese));
    }

    private static Phrase WhyNot(CookKitchen kitchen)
    {
        if (kitchen.Stoves.Count == 0) return KitchenTexts.NoStove;

        return kitchen.Stoves.Any(stove => stove.IsReady) ? KitchenTexts.NothingToCook : KitchenTexts.NoHeat;
    }

    /// <summary>Walks to the stove with a dish on it. When she gets there the dish goes to tagged storage.</summary>
    private JobPlan? PlanPickUp(string key, long stoveId)
    {
        if (!_kitchen.WaitingDishes().Any(dish => dish.StoveId == stoveId)) return null;

        return new JobPlan(stoveId, Button) { OnArrive = () => PickUp(key, stoveId) };
    }

    /// <summary>Starts the best dish for the stat on the stove she walked to. The food is read again, since it may have moved.</summary>
    private bool Cook(string key, CookStat stat, long stoveId)
    {
        if (_kitchen.BestOn(stat, stoveId) is not { } choice)
        {
            _results[key] = new Result(null, Array.Empty<WentEntry>(), KitchenTexts.NothingToCook);

            return false;
        }

        if (!_kitchen.Start(choice))
        {
            _results[key] = new Result(null, Array.Empty<WentEntry>(), KitchenTexts.NotCooked);

            return false;
        }

        _results[key] = new Result(choice, Array.Empty<WentEntry>(), null);

        return true;
    }

    /// <summary>Takes every dish off the stove to tagged storage. A dish left there for lack of room stays for next time.</summary>
    private bool PickUp(string key, long stoveId)
    {
        var isChinese = GameLanguage.IsChinese();
        var went = new List<WentEntry>();

        foreach (var dish in _kitchen.WaitingDishes().Where(dish => dish.StoveId == stoveId))
        {
            went.AddRange(CookWent.From(_kitchen.PutAway(dish), dish.ItemId, dish.Name, dish.Icon, isChinese));
        }

        _results[key] = new Result(null, went, null);

        return true;
    }

    private static CookStat BestFor(ISettings settings) => Enum.TryParse<CookStat>(settings.Choice(Settings.CookingBestFor), out var stat) ? stat : CookStat.Satiety;

    private static CookStat? TryStat(string key) =>
        key.StartsWith(AskStart, StringComparison.Ordinal) && Enum.TryParse<CookStat>(key.Substring(AskStart.Length), out var stat) ? stat : null;

    private static bool TryLong(string key, string start, out long id)
    {
        id = 0;

        return key.StartsWith(start, StringComparison.Ordinal) && long.TryParse(key.Substring(start.Length), out id);
    }
}
