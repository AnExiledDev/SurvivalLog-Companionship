using System;
using System.Collections.Generic;
using System.Linq;
using Companionship.Core;
using ExiledToolkit;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using GameCore.HotUpdate.ReduxUI;
using Il2CppInterop.Runtime;

namespace Companionship.Adapters.Jobs;

/// <summary>
/// Brewing, button 1706 on a Brewing Barrel. She fills an empty barrel with food from tagged storage and starts it,
/// and with BottleWhenDone on she bottles a done brew into storage tagged for drinks (1008). The barrel's button opens
/// the brewing screen, so the work happens when she gets there, the way Brewing Hub does it: food goes in by the
/// screen's quick move, Furniture.OnBrewStart starts it, and the bottles are made in tagged storage with the clock
/// Furniture.OnBrewHarvest gives them. Bottles with no room stay in the barrel for next time.
/// </summary>
internal sealed class Brewing : IChoreJob
{
    private const int Button = 1706;
    private const int BottleTag = 1008;
    private const string BarrelStart = "1706:barrel:";

    /// <summary>The Brew_MaxBottle setting's default, what the game uses when the row is missing.</summary>
    private const int ShippedMaxBottles = 9;

    private readonly HomeStock _tagged;
    private readonly GameKitchen _kitchen;
    private readonly Action<string> _log;
    private readonly Dictionary<string, Result> _results = new();
    private readonly HashSet<string> _reported = new();

    private static Il2CppSystem.Type? _brewScreen;

    public Brewing(HomeStock tagged, GameKitchen kitchen, Action<string> log)
    {
        _tagged = tagged;
        _kitchen = kitchen;
        _log = log;
    }

    /// <summary>What happened at the barrel: what she did, where the bottles went, or why nothing happened.</summary>
    private sealed record Result(Phrase? Did, IReadOnlyList<WentEntry> Went, Phrase? Failed);

    private enum BarrelState { Idle, Brewing, Done }

    /// <summary>One barrel at home.</summary>
    private sealed record Barrel(long Id, string Name, BarrelState State, int HoursLeft, bool HoldsFood);

    private static Il2CppSystem.Type BrewScreen => _brewScreen ??= Il2CppType.Of<WebUI_Brew>();

    public int ActionId => Button;

    public IReadOnlyList<JobCheck> Check(ISettings settings)
    {
        var checks = new List<JobCheck>();

        if (!_kitchen.IsAtHome()) return checks;

        var isChinese = GameLanguage.IsChinese();
        var what = GameLooks.JobName(Button);
        var barrels = Safe("barrel read", Barrels, new List<Barrel>());

        if (barrels.Count == 0) return checks;

        var hasFood = Brewable().Count > 0;

        foreach (var barrel in barrels)
        {
            checks.Add(CheckBarrel(barrel, what, hasFood, settings, isChinese));
        }

        return checks;
    }

    public JobPlan? Plan(JobCheck check, ISettings settings)
    {
        _results.Remove(check.Key);

        if (!TryBarrel(check.Key, out var barrelId) || check.State != JobState.Due) return null;

        if (Safe("barrel read", Barrels, new List<Barrel>()).FirstOrDefault(barrel => barrel.Id == barrelId) is not { } found) return null;

        if (found.State == BarrelState.Idle) return new JobPlan(barrelId, Button) { OnArrive = () => Fill(check.Key, barrelId) };

        if (found.State == BarrelState.Done && settings.IsOn(Settings.BrewingBottleWhenDone)) return new JobPlan(barrelId, Button) { OnArrive = () => Bottle(check.Key, barrelId, settings) };

        return null;
    }

    public JobOutcome Finish(JobCheck check, bool ranToEnd, ISettings settings)
    {
        var isChinese = GameLanguage.IsChinese();
        var result = _results.TryGetValue(check.Key, out var found) ? found : null;

        _results.Remove(check.Key);

        if (ranToEnd && result is { Failed: null })
        {
            return new JobOutcome(true, result.Went, "") { Detail = result.Did?.Say(isChinese, check.Where) ?? "" };
        }

        var why = result?.Failed ?? HerTexts.Interrupted;

        return new JobOutcome(false, result?.Went ?? Array.Empty<WentEntry>(), why.Pick(isChinese));
    }

    /// <summary>
    /// A done brew waits for a storage tagged for drinks, or for you with BottleWhenDone off. A brewing barrel rests.
    /// An idle one is filled when there is food for it. One that already has food in it is yours, so she leaves it alone.
    /// </summary>
    private JobCheck CheckBarrel(Barrel barrel, string what, bool hasFood, ISettings settings, bool isChinese)
    {
        var key = BarrelStart + barrel.Id;

        if (barrel.State == BarrelState.Brewing) return new JobCheck(Button, key, JobState.NotDue, what, barrel.Name, KitchenTexts.BarrelBrewing.Say(isChinese, barrel.HoursLeft));

        if (barrel.State == BarrelState.Done)
        {
            if (!settings.IsOn(Settings.BrewingBottleWhenDone)) return new JobCheck(Button, key, JobState.NotDue, what, barrel.Name, KitchenTexts.BarrelDone.Pick(isChinese));

            if (!HasBottleStorage()) return new JobCheck(Button, key, JobState.Waiting, what, barrel.Name, KitchenTexts.NoBottleStorage.Say(isChinese, _kitchen.TagName(BottleTag))) { NeedsYou = true };

            return new JobCheck(Button, key, JobState.Due, what, barrel.Name, KitchenTexts.BarrelDone.Pick(isChinese));
        }

        if (barrel.HoldsFood) return new JobCheck(Button, key, JobState.NotDue, what, barrel.Name, KitchenTexts.BarrelInUse.Pick(isChinese));

        if (!hasFood) return new JobCheck(Button, key, JobState.Waiting, what, barrel.Name, KitchenTexts.BarrelNoFood.Pick(isChinese));

        return new JobCheck(Button, key, JobState.Due, what, barrel.Name, KitchenTexts.BarrelEmpty.Say(isChinese, barrel.Name));
    }

    /// <summary>
    /// Fills the barrel she walked to until the game's preview says it makes the most bottles, then starts it. When the
    /// game won't start it, the food goes back to tagged storage.
    /// </summary>
    private bool Fill(string key, long barrelId) => Safe("start a barrel", () =>
    {
        if (BarrelOf(barrelId) is not { } furniture || AgentTools.GetAgentComponent<BrewComponent>(furniture) is not { } brew || !brew.IsIdle() || furniture.IsBrewLocked())
        {
            _results[key] = new Result(null, Array.Empty<WentEntry>(), KitchenTexts.BarrelNotStarted);

            return false;
        }

        // You may have put food in while she walked there.
        if (GameSingleton.Existing<BattleLogicWorld>()?._ItemManager is { } items && HoldsAnything(items, barrelId))
        {
            _results[key] = new Result(null, Array.Empty<WentEntry>(), KitchenTexts.BarrelInUse);

            return false;
        }

        var maxBottles = StandBottles.Most((int)Furniture.GetBrewSetting("Brew_MaxBottle", ShippedMaxBottles), BrewingStands.BottlesOf(furniture.AgentConfigId));
        var food = Brewable().Where(stack => furniture.CanAcceptBrewItem(stack.ItemId)).OrderBy(stack => stack.DaysLeft).ToList();

        _kitchen.FillBarrel(barrelId, food, () => Bottles(furniture) >= maxBottles);
        Changed(furniture);

        if (Bottles(furniture) <= 0 || !furniture.OnBrewStart())
        {
            _log($"the game did not start barrel {barrelId}");
            _kitchen.Empty(barrelId);
            Changed(furniture);
            _results[key] = new Result(null, Array.Empty<WentEntry>(), KitchenTexts.BarrelNotStarted);

            return false;
        }

        Changed(furniture);
        _results[key] = new Result(KitchenTexts.BarrelStarts, Array.Empty<WentEntry>(), null);

        return true;
    }, false);

    /// <summary>
    /// Bottles a done brew into tagged storage. OnBrewHarvest only fills a bag and drops the rest on the floor, so the
    /// bottles are made the way it makes them, then the barrel is reset the way it ends. Bottles with no room are left
    /// as the barrel's result for next time.
    /// </summary>
    private bool Bottle(string key, long barrelId, ISettings settings) => Safe("bottle a barrel", () =>
    {
        if (BarrelOf(barrelId) is not { } furniture || AgentTools.GetAgentComponent<BrewComponent>(furniture) is not { } brew)
        {
            _results[key] = new Result(null, Array.Empty<WentEntry>(), HerTexts.Interrupted);

            return false;
        }

        furniture.MigrateLegacyBrewBottles();

        if (brew.IsBrewing()) furniture.TryFinishBrew();

        if (!brew.IsDone() || brew.ResultItemId <= 0 || brew.ResultCount <= 0)
        {
            _results[key] = new Result(null, Array.Empty<WentEntry>(), KitchenTexts.BarrelNotDone);

            return false;
        }

        var drinkId = brew.ResultItemId;
        var put = _tagged.Add(drinkId, brew.ResultCount, GameKitchen.NoRoom(settings));
        var left = put.Count(TaggedPut.Where.Waiting);

        if (left > 0) brew.ResultCount = left;
        else brew.ResetToIdle();

        furniture.NotifyBrewUpdated();
        Changed(furniture);

        var look = GameKitchen.Look(drinkId);
        var went = CookWent.From(put, drinkId, look.Name, look.Icon, GameLanguage.IsChinese());

        _results[key] = new Result(KitchenTexts.BarrelBottles, went, null);

        return true;
    }, false);

    /// <summary>The barrels at home: shown brewing furniture on the home map that the game hasn't locked.</summary>
    private static List<Barrel> Barrels()
    {
        var barrels = new List<Barrel>();
        var world = GameSingleton.Existing<BattleLogicWorld>();
        var config = GameSingleton.Existing<ConfigManager>();
        var agents = world?._AgentManager;
        var items = world?._ItemManager;

        if (config == null || agents == null || items == null) return barrels;

        var all = HomePass.Furniture(agents);
        var nowHour = Furniture.GetBrewNowHour();

        for (var i = 0; i < all.Count; i++)
        {
            var furniture = all[i];

            if (!furniture._IsShow_k__BackingField || !agents.IsHomeMap(furniture._MapConfigId_k__BackingField)) continue;

            if (!furniture.IsBrewFurniture() || furniture.IsBrewLocked() || AgentTools.GetAgentComponent<BrewComponent>(furniture) is not { } brew) continue;

            var isDone = brew.IsDone() || (brew.IsBrewing() && brew.IsExpired(nowHour));
            var state = isDone ? BarrelState.Done : brew.IsBrewing() ? BarrelState.Brewing : BarrelState.Idle;
            var hoursLeft = state == BarrelState.Brewing ? brew.GetRemainHours(nowHour) : 0;

            barrels.Add(new Barrel(furniture.InstanceId, GameKitchen.FurnitureName(config, furniture), state, hoursLeft, HoldsAnything(items, furniture.InstanceId)));
        }

        return barrels;
    }

    /// <summary>Food in tagged storage the brewing screen takes.</summary>
    private IReadOnlyList<FoodStack> Brewable() => _kitchen.Food(row => row.CanBrew);

    private bool HasBottleStorage() => Safe("drink storage", () => _tagged.Storages().Any(storage => storage.Tags.Contains(BottleTag)), false);

    /// <summary>How many bottles the barrel makes with what is in it now, from the game's preview.</summary>
    private static int Bottles(Furniture furniture)
    {
        furniture.CalcBrewPreview(out _, out _, out _, out _, out var bottles, out _, out _);

        return bottles;
    }

    /// <summary>What the game runs after a move in or out of a barrel, and the brewing screen's refresh while it is open.</summary>
    private static void Changed(Furniture furniture)
    {
        furniture.OnBrewBagChanged();

        if (GameSingleton.Existing<ReduxUISystem>() is { } ui && ui.IsUIActive(BrewScreen)) Ac_Brew_RefreshBag.SendAction();
    }

    private static Furniture? BarrelOf(long barrelId) =>
        GameSingleton.Existing<BattleLogicWorld>()?._AgentManager?.GetAgent(barrelId)?.TryCast<Furniture>() is { } furniture && furniture.IsBrewFurniture() ? furniture : null;

    private static bool HoldsAnything(ItemManager items, long ownerId)
    {
        var held = items.GetItemDataList(ownerId);

        for (var i = 0; held != null && i < held.Count; i++)
        {
            if (held[i] is { ItemCount: > 0 }) return true;
        }

        return false;
    }

    private static bool TryBarrel(string key, out long barrelId)
    {
        barrelId = 0;

        return key.StartsWith(BarrelStart, StringComparison.Ordinal) && long.TryParse(key.Substring(BarrelStart.Length), out barrelId);
    }

    private T Safe<T>(string doing, Func<T> read, T fallback)
    {
        try
        {
            return read();
        }
        catch (Exception ex)
        {
            if (_reported.Add(doing)) _log($"brewing failed at {doing}: {ex}");

            return fallback;
        }
    }
}
