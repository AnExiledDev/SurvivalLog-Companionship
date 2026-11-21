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
/// Hot Pot button), the dish she cooked for herself, then the food FoodPick picks from tagged storage, eaten through
/// the item's own use action. With nothing she may eat and CookForHerself on, she cooks the dish best for Satiety and
/// eats it once it is done. Main thread only. Fails soft: a failure is logged once and she doesn't eat that think.
/// </summary>
internal sealed class Eating
{
    private const int EnjoyHotPotButton = 2124;

    private readonly GameKitchen _kitchen;
    private readonly ISettings _settings;
    private readonly Action<string> _log;
    private readonly HashSet<string> _reported = new();

    /// <summary>The stove cooking her own dish, 0 for none.</summary>
    private long _ownStove;

    private bool _hasSaidNothing;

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

            if (IsOwnDishInPlay(out var own)) return own != null && JobRunner.StartNeed(own);

            if (FoodPick.Pick(_kitchen.EatStock(), _kitchen.DishCount(), _settings) is { } food) return JobRunner.StartNeed(StoragePlan(food));

            return _settings.IsOn(Settings.EatCookForHerself) && CookForHerself();
        }
        catch (Exception ex)
        {
            if (_reported.Add("meal")) _log($"her meal failed: {ex}");

            return false;
        }
    }

    /// <summary>What she eats next from storage, for the panel. Null when there is nothing she may eat.</summary>
    public MealView? NextMeal(bool isChinese) => FoodPick.Pick(_kitchen.EatStock(), _kitchen.DishCount(), _settings) is { } food ? FoodPick.ViewOf(food) : null;

    private bool IsHungry()
    {
        var her = GameCompanion.HerId == 0 ? null : GameSingleton.Existing<BattleLogicWorld>()?._AgentManager?.GetAgent(GameCompanion.HerId);

        if (her == null || HerStats.Read(her) is not { } stats) return false;

        var isHungry = FoodPick.IsHungry(stats.Satiety, _settings);

        if (!isHungry) _hasSaidNothing = false;

        return isHungry;
    }

    /// <summary>A full hot pot, eaten through its Enjoy Hot Pot button the way your click runs it.</summary>
    private NeedPlan? HotPotPlan()
    {
        if (!_settings.IsOn(Settings.EatHotPot)) return null;

        var pot = _kitchen.HotPots().FirstOrDefault(found => found.IsFull);

        return pot == null ? null : new NeedPlan("a meal from hot pot " + pot.Id, pot.Id, EnjoyHotPotButton);
    }

    /// <summary>
    /// The dish she cooked for herself. True while it is still hers to eat: Plan eats it once it is done, and is null
    /// while the stove still cooks, so she waits. False when there is none, or the stove stopped with no dish on it
    /// (put away, eaten by you, or a reloaded save), and she looks for food again.
    /// </summary>
    private bool IsOwnDishInPlay(out NeedPlan? plan)
    {
        plan = null;

        if (_ownStove == 0) return false;

        var stoveId = _ownStove;
        var dish = _kitchen.WaitingDishes().FirstOrDefault(found => found.StoveId == stoveId);
        var useAction = dish == null ? 0 : _kitchen.UseAction(dish.ItemId);

        if (dish != null && useAction > 0)
        {
            plan = new NeedPlan("her own dish on stove " + stoveId, stoveId, 0)
            {
                Work = new[] { (useAction, dish.InstanceId) },
                OnEnd = ranToEnd => { if (ranToEnd) Release(stoveId); },
            };

            return true;
        }

        if (dish == null && _kitchen.IsCooking(stoveId)) return true;

        Release(stoveId);

        return false;
    }

    /// <summary>She walks to the storage and eats the food there through its use action. EatStock lists only food that has one.</summary>
    private NeedPlan StoragePlan(EatFood food) => new("a meal of item " + food.ItemId + " from storage " + food.OwnerId, food.OwnerId, 0)
    {
        Work = new[] { (_kitchen.UseAction(food.ItemId), food.InstanceId) },
    };

    /// <summary>
    /// She cooks the dish best for Satiety on a free stove, the way the Cooking job does, and keeps the stove for
    /// herself so the dish isn't put away. The food is read again when she gets there.
    /// </summary>
    private bool CookForHerself()
    {
        if (_kitchen.Best(CookStat.Satiety) is not { } choice)
        {
            if (!_hasSaidNothing) _log("she is hungry and has nothing she may eat or cook");

            _hasSaidNothing = true;

            return false;
        }

        var stoveId = choice.Stove.Id;
        var plan = new NeedPlan("cooking for herself on stove " + stoveId, stoveId, 1700) { OnArrive = () => CookOn(stoveId) };

        return JobRunner.StartNeed(plan);
    }

    private bool CookOn(long stoveId)
    {
        if (_kitchen.BestOn(CookStat.Satiety, stoveId) is not { } choice || !_kitchen.Start(choice)) return false;

        _ownStove = stoveId;
        _kitchen.KeepForHer(stoveId);

        return true;
    }

    private void Release(long stoveId)
    {
        _kitchen.ReleaseForHer(stoveId);

        if (_ownStove == stoveId) _ownStove = 0;
    }
}
