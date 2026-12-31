using System;
using System.Collections.Generic;
using System.Linq;
using Companionship.Core;
using ExiledToolkit.Game;
using GameCore.HotUpdate.Battle.Logic;

namespace Companionship.Adapters;

/// <summary>
/// Her meals, from the [Eating] settings, in place of the stock neighbor's hunger branch. HerBrain asks first after
/// each think. When her Satiety is under Below she eats, in this order: a full hot pot (HotPot on, through its Enjoy
/// Hot Pot button), the dish she cooked for herself wherever it went at home (OwnDish), then the food FoodPick picks
/// from tagged storage, eaten through the item's own use action. With nothing she may eat and CookForHerself on, she
/// cooks the dish best for Satiety and eats it once it is done. Main thread only. Fails soft: a failure is logged once
/// and she doesn't eat that think.
/// </summary>
internal sealed class Eating
{
    private const int EnjoyHotPotButton = 2124;

    private readonly GameKitchen _kitchen;
    private readonly ISettings _settings;
    private readonly Action<string> _log;
    private readonly HashSet<string> _reported = new();
    private readonly OwnDish _own = new();

    private bool _hasSaidNothing;
    private bool _hasSaidCantEat;
    private bool _hasSaidNoMoreCooking;

    public Eating(GameKitchen kitchen, ISettings settings, Action<string> log)
    {
        _kitchen = kitchen;
        _settings = settings;
        _log = log;
    }

    /// <summary>Starts a meal when she is hungry. True when one started.</summary>
    public bool TryStart()
    {
        try
        {
            if (!IsHungry()) return false;

            if (HotPotPlan() is { } pot) return JobRunner.StartNeed(pot);

            if (OwnDishPlan(out var own)) return own != null && JobRunner.StartNeed(own);

            if (FoodPick.Pick(Stock(), _settings) is { } food) return JobRunner.StartNeed(StoragePlan(food));

            return _settings.IsOn(Settings.EatCookForHerself) && CookForHerself();
        }
        catch (Exception ex)
        {
            if (_reported.Add("meal")) _log($"her meal failed: {ex}");

            return false;
        }
    }

    /// <summary>What she eats next from storage, for the panel. Null when there is nothing she may eat.</summary>
    public MealView? NextMeal(bool isChinese) => FoodPick.Pick(Stock(), _settings) is { } food ? FoodPick.ViewOf(food) : null;

    /// <summary>The food in storage she may take, without the storages she can't get to right now.</summary>
    private List<EatFood> Stock() => _kitchen.EatStock().Where(food => !JobRunner.IsBlocked(food.OwnerId)).ToList();

    private bool IsHungry()
    {
        var her = GameCompanion.HerId == 0 ? null : GameSingleton.Existing<BattleLogicWorld>()?._AgentManager?.GetAgent(GameCompanion.HerId);

        if (her == null || HerStats.Read(her) is not { } stats) return false;

        var isHungry = FoodPick.IsHungry(stats.Satiety, _settings);

        if (!isHungry) Full();

        return isHungry;
    }

    /// <summary>She isn't hungry: what she cooked is a dish like any other now, and she may cook again next time.</summary>
    private void Full()
    {
        Forget();
        _hasSaidNothing = false;
    }

    /// <summary>A full hot pot, eaten through its Enjoy Hot Pot button the way your click runs it.</summary>
    private NeedPlan? HotPotPlan()
    {
        if (!_settings.IsOn(Settings.EatHotPot)) return null;

        var pot = _kitchen.HotPots().FirstOrDefault(found => found.IsFull && !JobRunner.IsBlocked(found.Id));

        return pot == null ? null : new NeedPlan("a meal from hot pot " + pot.Id, pot.Id, EnjoyHotPotButton);
    }

    /// <summary>
    /// The dish she cooked for herself. True while it is still hers to deal with: plan eats it once it is done, and is
    /// null while the stove still cooks, so she waits, or when she may not eat it. False when there is none or it is
    /// gone, and she looks for other food.
    /// </summary>
    private bool OwnDishPlan(out NeedPlan? plan)
    {
        plan = null;

        var stoveId = _own.StoveId;

        if (stoveId == 0) return false;

        var look = _own.Next(_kitchen.IsCooking(stoveId), _kitchen.HomeFood(stoveId), _settings);

        switch (look.Step)
        {
            case OwnDishStep.Wait:
                return true;
            // She can't get to it right now, so she looks for something else. It stays hers for later.
            case OwnDishStep.Eat when look.Food is { } food && JobRunner.IsBlocked(food.OwnerId):
                return false;
            case OwnDishStep.Eat when look.Food is { } food:
                plan = OwnMealPlan(food, stoveId);

                return true;
            case OwnDishStep.CantEat:
                Release();

                if (!_hasSaidCantEat) _log($"she won't eat the dish she cooked for herself ({look.Why}), so she won't cook again until she has eaten or {OwnDish.RetryHours} game hours after cooking it");

                _hasSaidCantEat = true;

                // She may still eat something else from storage.
                return false;
            case OwnDishStep.Gone:
                _kitchen.ReleaseForHer(stoveId);
                _log($"the dish she cooked for herself on stove {stoveId} is gone");

                return false;
            default:
                return false;
        }
    }

    /// <summary>
    /// She walks to where her dish is and eats it. The log line names the place and whether it is tagged for her
    /// meals, so a dish put away somewhere she wouldn't take food from shows up in the log.
    /// </summary>
    private NeedPlan OwnMealPlan(EatFood food, long stoveId)
    {
        var where = food.OwnerId == stoveId ? "on stove " + stoveId : $"in {food.Storage}{(IsTaggedForMeals(food) ? "" : ", which isn't tagged for her meals")}";

        return new NeedPlan($"her own {food.Name} {where}", food.OwnerId, 0)
        {
            Work = new[] { (_kitchen.UseAction(food.ItemId), food.InstanceId) },
            OnEnd = (ranToEnd, _) => { if (ranToEnd) Forget(); },
        };
    }

    private bool IsTaggedForMeals(EatFood food)
    {
        var tags = _settings.Ids(Settings.EatTags);

        return food.Tags.Any(tags.Contains);
    }

    /// <summary>She walks to the storage and eats the food there through its use action. EatStock lists only food that has one.</summary>
    private NeedPlan StoragePlan(EatFood food) => new("a meal of item " + food.ItemId + " from storage " + food.OwnerId, food.OwnerId, 0)
    {
        Work = new[] { (_kitchen.UseAction(food.ItemId), food.InstanceId) },
        OnEnd = (ranToEnd, _) => { if (ranToEnd) Forget(); },
    };

    /// <summary>She ate, or waited long enough: if she is still hungry, she may cook for herself again.</summary>
    private void Forget()
    {
        Release();
        _own.Reset();
        _hasSaidCantEat = false;
        _hasSaidNoMoreCooking = false;
    }

    /// <summary>
    /// She cooks the dish best for Satiety on a free stove, the way the Cooking job does, and keeps the stove for
    /// herself so the dish isn't put away. She skips a dish that could turn out as a food on her Never list. The food
    /// is read again when she gets there.
    /// </summary>
    private bool CookForHerself()
    {
        // Only reached when no dish of hers is cooking or ready to eat, so there is nothing to lose by starting over.
        if (_own.MayStartOver(_kitchen.NowHours())) Forget();

        // A dish she won't eat is still there, and OwnDishPlan already said why.
        if (_own.StoveId != 0) return false;

        if (!_own.MayCook)
        {
            if (!_hasSaidNoMoreCooking) _log($"she is hungry, but she has cooked {_own.Cooks} times for herself without eating, so she won't cook again until she has eaten or {OwnDish.RetryHours} game hours after the last one");

            _hasSaidNoMoreCooking = true;

            return false;
        }

        if (_kitchen.Best(CookStat.Satiety, MayCook, stoveId => !JobRunner.IsBlocked(stoveId)) is not { } choice)
        {
            if (!_hasSaidNothing) _log("she is hungry and has nothing she may eat or cook");

            _hasSaidNothing = true;

            return false;
        }

        var stoveId = choice.Stove.Id;
        var plan = new NeedPlan("cooking for herself on stove " + stoveId, stoveId, 1700) { OnArrive = () => CookOn(stoveId) };

        return JobRunner.StartNeed(plan);
    }

    private bool MayCook(CookRecipe recipe) => OwnDish.MayCookDish(_kitchen.Makes(recipe.Id), _settings);

    private bool CookOn(long stoveId)
    {
        if (!_own.MayCook || _kitchen.BestOn(CookStat.Satiety, stoveId, MayCook) is not { } choice || !_kitchen.Start(choice)) return false;

        _own.Cooked(stoveId, _kitchen.Makes(choice.Recipe.Id), _kitchen.NowHours());
        _kitchen.KeepForHer(stoveId);

        return true;
    }

    /// <summary>Lets the Cooking job put away what is on her stove again.</summary>
    private void Release()
    {
        if (_own.StoveId != 0) _kitchen.ReleaseForHer(_own.StoveId);
    }
}
