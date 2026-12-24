using System;
using System.Collections.Generic;
using System.Linq;
using Companionship.Core;
using ExiledToolkit.Game;
using GameCore.HotUpdate.Battle.Logic;

namespace Companionship.Adapters;

/// <summary>One item a fix uses and how many of it.</summary>
internal sealed record CostItem(int ItemConfigId, int Count);

/// <summary>
/// The repair reads the Repairs jobs share: durability, what a button's fix costs, and whether the home has it. The game
/// pays every fix from the home's cost pool (ItemManager.GetSyntheticOwnersInHomeScope), so those reads use the same pool.
/// </summary>
internal static class GameRepairs
{
    public static (int Current, int Max)? Durability(Furniture furniture) =>
        AgentTools.GetAgentComponent<FurnitureDurabilityComponent>(furniture) is { } durability ? (durability.GetCurrentDurability(), durability.GetMaxDurability()) : null;

    public static int Percent(Furniture furniture) => Durability(furniture) is { } durability ? RepairDue.Percent(durability.Current, durability.Max) : 100;

    /// <summary>
    /// What a button's reward set charges. ItemCost lists an item once for each one it takes, the way
    /// RewardSetManager.AggregateItemCost counts it.
    /// </summary>
    public static IReadOnlyList<CostItem> Cost(HomeScene scene, int button)
    {
        var rewardSet = scene.Config.Get_Config_FurnitureFunc(button)?.RewardSetId ?? 0;
        var cost = rewardSet > 0 ? scene.Config.Get_Config_RewardSet(rewardSet)?.ItemCost : null;
        var counts = new Dictionary<int, int>();

        for (var i = 0; cost != null && i < cost.Count; i++) counts[cost[i]] = counts.TryGetValue(cost[i], out var count) ? count + 1 : 1;

        return counts.Select(entry => new CostItem(entry.Key, entry.Value)).ToList();
    }

    /// <summary>
    /// Whether the home can pay for a button's reward set, the check the game runs before the fix
    /// (RewardSetManager.CanAffordItemCost). A button with no reward set costs nothing.
    /// </summary>
    public static bool CanPay(HomeScene scene, int button)
    {
        var rewardSet = scene.Config.Get_Config_FurnitureFunc(button)?.RewardSetId ?? 0;

        if (rewardSet <= 0 || scene.World._RewardSetManager is not { } rewards) return true;

        return rewards.CanAffordItemCost(rewardSet, GameCompanion.HerId, out _);
    }

    /// <summary>
    /// What a Repair (9121) on a defense takes for the durability it is missing (TowerRepairMaterial.BuildCost, the cost
    /// AE_RepairTowerDevice charges). Empty when the defense has no repair cost.
    /// </summary>
    public static IReadOnlyList<CostItem> TowerCost(Furniture furniture)
    {
        var device = AgentTools.GetAgentComponent<TowerDeviceComponent>(furniture);

        if (device == null || Durability(furniture) is not { } durability) return new List<CostItem>();

        var cost = TowerRepairMaterial.BuildCost(furniture.AgentConfigId, device, durability.Max - durability.Current, durability.Max);
        var items = new List<CostItem>();

        if (cost == null) return items;

        foreach (var itemConfigId in cost.Keys) items.Add(new CostItem(itemConfigId, cost[itemConfigId]));

        return items;
    }

    /// <summary>How many of an item the home's cost pool has, the count the game pays from.</summary>
    public static int Have(int itemConfigId) => TowerRepairMaterial.CountAvailable(itemConfigId);

    public static bool CanPay(IReadOnlyList<CostItem> cost) => cost.All(item => RepairDue.HasEnough(Have(item.ItemConfigId), item.Count));

    /// <summary>"Needs Scrap Metal x2" for the first item the home is short of, the generic line when the game counts it as paid anyway.</summary>
    public static string NeedsText(IReadOnlyList<CostItem> cost, bool isChinese)
    {
        var missing = cost.FirstOrDefault(item => !RepairDue.HasEnough(Have(item.ItemConfigId), item.Count));

        return missing == null ? RepairTexts.NeedsMaterials.Pick(isChinese) : RepairTexts.Needs.Say(isChinese, GameHouse.ItemName(missing.ItemConfigId), missing.Count);
    }
}

/// <summary>How a repair button pays: not at all, from its reward set, or by the defense's missing durability.</summary>
internal enum RepairPay
{
    Free,
    RewardSet,
    Tower,
}

/// <summary>
/// One repair job that brings durability back up: Fix Door, Repair Window, Repair and Advanced Repair. Buttons are the
/// game's buttons for it, and the first one the menu shows is used. KeepAtLeast, when set, holds back a fix that would
/// leave fewer of an item than that.
/// </summary>
internal sealed record WornRule(int ActionId, string Kind, IReadOnlyList<int> Buttons, Setting Below, RepairPay Pay, Setting? KeepAtLeast = null);

/// <summary>
/// A job that repairs things below a durability line. Check reads each one's durability and what the fix costs, Plan
/// notes where it started, and Finish reads it again for the "Front Door 54% to 100%" line. The game's action does
/// the repair and charges for it.
/// </summary>
internal class WornRepair : IChoreJob
{
    private readonly WornRule _rule;
    private readonly Dictionary<string, (string Name, int Before)> _started = new();

    protected WornRepair(WornRule rule) => _rule = rule;

    public int ActionId => _rule.ActionId;

    public IReadOnlyList<JobCheck> Check(ISettings settings)
    {
        var checks = new List<JobCheck>();

        if (GameHouse.Scene() is not { } scene) return checks;

        foreach (var furniture in GameHouse.WithButton(scene, _rule.Buttons.ToArray()))
        {
            if (CheckOne(scene, furniture, settings) is { } check) checks.Add(check);
        }

        return checks;
    }

    public JobPlan? Plan(JobCheck check, ISettings settings)
    {
        if (GameHouse.Scene() is not { } scene || Find(scene, check.Key) is not { } furniture) return null;

        if (GameHouse.FirstShown(scene, furniture, _rule.Buttons) is not { } shown || shown.State.IsLocked) return null;

        _started[check.Key] = (GameHouse.Name(scene, furniture), GameRepairs.Percent(furniture));

        return new JobPlan(furniture.InstanceId, shown.Button);
    }

    public JobOutcome Finish(JobCheck check, bool ranToEnd, ISettings settings)
    {
        var isChinese = GameLanguage.IsChinese();
        var hasStart = _started.Remove(check.Key, out var start);

        if (!ranToEnd) return new JobOutcome(false, Array.Empty<WentEntry>(), HerTexts.Interrupted.Pick(isChinese));

        var scene = GameHouse.Scene();
        var after = scene != null && Find(scene, check.Key) is { } furniture ? GameRepairs.Percent(furniture) : 0;

        if (!hasStart || after <= start.Before) return new JobOutcome(false, Array.Empty<WentEntry>(), RepairTexts.DidNotTake.Pick(isChinese));

        return new JobOutcome(true, Array.Empty<WentEntry>(), "") { Detail = RepairTexts.Fixed.Say(isChinese, start.Name, start.Before, after) };
    }

    private Furniture? Find(HomeScene scene, string key)
    {
        if (!GameHouse.TryId(key, _rule.ActionId, _rule.Kind, out var id)) return null;

        return _rule.Buttons.Select(button => GameHouse.Find(scene, id, button)).FirstOrDefault(found => found != null);
    }

    private JobCheck? CheckOne(HomeScene scene, Furniture furniture, ISettings settings)
    {
        if (GameHouse.FirstShown(scene, furniture, _rule.Buttons) is not { } shown) return null;

        var percent = GameRepairs.Percent(furniture);
        var below = settings.Number(_rule.Below);
        var cost = _rule.Pay == RepairPay.Tower ? GameRepairs.TowerCost(furniture) : GameRepairs.Cost(scene, shown.Button);
        var canPay = _rule.Pay switch
        {
            RepairPay.RewardSet => GameRepairs.CanPay(scene, shown.Button),
            RepairPay.Tower => GameRepairs.CanPay(cost),
            _ => true,
        };

        if (RepairDue.State(percent, below, canPay) is not { } state) return null;

        var what = GameHouse.ButtonName(scene, shown.Button);
        var where = GameHouse.Name(scene, furniture);
        var key = GameHouse.Key(_rule.ActionId, _rule.Kind, furniture.InstanceId);
        var isChinese = scene.IsChinese;

        if (state == JobState.NotDue) return new JobCheck(_rule.ActionId, key, state, what, where, RepairTexts.AboveLine.Say(isChinese, percent, below));

        if (state == JobState.Waiting) return new JobCheck(_rule.ActionId, key, state, what, where, GameRepairs.NeedsText(cost, isChinese)) { NeedsYou = true };

        if (KeptBack(cost, settings) is { } kept)
        {
            var keep = _rule.KeepAtLeast == null ? 0 : settings.Number(_rule.KeepAtLeast);

            return new JobCheck(_rule.ActionId, key, JobState.Waiting, what, where, RepairTexts.KeepingSome.Say(isChinese, GameHouse.ItemName(kept.ItemConfigId), keep));
        }

        if (shown.State.IsLocked)
        {
            var why = shown.State.LockText.Length > 0 ? shown.State.LockText : RepairTexts.NotNow.Pick(isChinese);

            return new JobCheck(_rule.ActionId, key, JobState.Waiting, what, where, why);
        }

        return new JobCheck(_rule.ActionId, key, JobState.Due, what, where, RepairTexts.Worn.Say(isChinese, percent));
    }

    /// <summary>The first item the keep line holds back, null when there is no keep line or the fix leaves enough.</summary>
    private CostItem? KeptBack(IReadOnlyList<CostItem> cost, ISettings settings)
    {
        if (_rule.KeepAtLeast is not { } keepSetting) return null;

        var keep = settings.Number(keepSetting);

        return cost.FirstOrDefault(item => !RepairDue.CanSpare(GameRepairs.Have(item.ItemConfigId), item.Count, keep));
    }
}

/// <summary>
/// A reinforce job: Reinforce Door and Reinforce Window. Each press raises the max durability and uses an item. The
/// game locks the button at 100 of them (FurnitureReinforceLimit), and until then it is due whenever the button can be pressed, the home can pay, and the fix leaves at
/// least the number kept. Held back by the keep line it shows no row, since that row would sit there for good.
/// </summary>
internal class Reinforcement : IChoreJob
{
    private readonly int _button;
    private readonly string _kind;
    private readonly Setting _keepAtLeast;
    private readonly Dictionary<string, (string Name, int Before)> _started = new();

    protected Reinforcement(int button, string kind, Setting keepAtLeast)
    {
        _button = button;
        _kind = kind;
        _keepAtLeast = keepAtLeast;
    }

    public int ActionId => _button;

    public IReadOnlyList<JobCheck> Check(ISettings settings)
    {
        var checks = new List<JobCheck>();

        if (GameHouse.Scene() is not { } scene) return checks;

        var keep = settings.Number(_keepAtLeast);
        var canSpare = GameRepairs.Cost(scene, _button).All(item => RepairDue.CanSpare(GameRepairs.Have(item.ItemConfigId), item.Count, keep));

        if (!canSpare || !GameRepairs.CanPay(scene, _button)) return checks;

        var what = GameHouse.ButtonName(scene, _button);
        var why = RepairTexts.CanReinforce.Pick(scene.IsChinese);

        foreach (var furniture in GameHouse.WithButton(scene, _button))
        {
            if (GameHouse.Button(scene, furniture, _button) is not { IsLocked: false }) continue;

            checks.Add(new JobCheck(_button, GameHouse.Key(_button, _kind, furniture.InstanceId), JobState.Due, what, GameHouse.Name(scene, furniture), why));
        }

        return checks;
    }

    public JobPlan? Plan(JobCheck check, ISettings settings)
    {
        if (GameHouse.Scene() is not { } scene || Find(scene, check.Key) is not { } furniture) return null;

        if (GameHouse.Button(scene, furniture, _button) is not { IsLocked: false }) return null;

        _started[check.Key] = (GameHouse.Name(scene, furniture), GameRepairs.Durability(furniture)?.Max ?? 0);

        return new JobPlan(furniture.InstanceId, _button);
    }

    public JobOutcome Finish(JobCheck check, bool ranToEnd, ISettings settings)
    {
        var isChinese = GameLanguage.IsChinese();
        var hasStart = _started.Remove(check.Key, out var start);

        if (!ranToEnd) return new JobOutcome(false, Array.Empty<WentEntry>(), HerTexts.Interrupted.Pick(isChinese));

        var scene = GameHouse.Scene();
        var after = scene != null && Find(scene, check.Key) is { } furniture ? GameRepairs.Durability(furniture)?.Max ?? 0 : 0;

        if (!hasStart || after <= start.Before) return new JobOutcome(false, Array.Empty<WentEntry>(), RepairTexts.DidNotTake.Pick(isChinese));

        return new JobOutcome(true, Array.Empty<WentEntry>(), "") { Detail = RepairTexts.Reinforced.Say(isChinese, start.Name, start.Before, after) };
    }

    private Furniture? Find(HomeScene scene, string key) =>
        GameHouse.TryId(key, _button, _kind, out var id) ? GameHouse.Find(scene, id, _button) : null;
}
