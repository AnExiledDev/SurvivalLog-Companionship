using System;
using System.Collections.Generic;
using System.Linq;
using Companionship.Core;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using Vector3 = UnityEngine.Vector3;

namespace Companionship.Adapters;

/// <summary>
/// Her sleep, from the [Sleep] settings. HerBrain asks after her meal check. She goes to bed once a night and naps
/// when her Stamina drops under NapBelow (SleepRule). A bed is used through its own Sleep or Nap button, the way a
/// click on it works. On a double bed she lies on one side and SharedBed moves you to the other. With no bed for it
/// she sleeps where she stands, the bed's sleep action queued with no furniture. When she gets up, StepAway walks her
/// clear of the bed so she doesn't stand in your way. Main thread only. Fails soft: a
/// failure is logged once and she doesn't sleep that think.
/// </summary>
internal sealed class Sleep
{
    /// <summary>Action 5 (Sleep, Action/Sleep_6Hour) and action 7 (Nap, Action/Sleep_1Hour), the plain bed's.</summary>
    private const int SleepAction = 5;
    private const int NapAction = 7;

    private readonly ISettings _settings;
    private readonly StepAway _stepAway;
    private readonly Action<string> _log;
    private readonly HashSet<string> _reported = new();

    private long? _wentToBedAt;

    /// <summary>The bed she is in or on her way to, 0 for none, and whether it is for the night.</summary>
    private long _bedId;
    private bool _isForTheNight;

    public Sleep(ISettings settings, StepAway stepAway, Action<string> log)
    {
        _settings = settings;
        _stepAway = stepAway;
        _log = log;
    }

    /// <summary>One bed at home with its Sleep and Nap buttons, 0 when it has none of that kind.</summary>
    private sealed record Bed(BedSpot Spot, int SleepButton, int NapButton)
    {
        public int Button(SleepKind kind) => kind == SleepKind.Nap ? NapButton : SleepButton;
    }

    /// <summary>A home map loaded. It may be a save from before she last went to bed.</summary>
    public void OnHomeLoaded()
    {
        if (GameTime.Read() is { } time) _wentToBedAt = SleepRule.BedtimeAfterLoad(_wentToBedAt, time.Now);
    }

    /// <summary>Puts her to bed or down for a nap when it is time. True when it started.</summary>
    public bool TryStart()
    {
        try
        {
            var world = GameSingleton.Existing<BattleLogicWorld>();
            var config = GameSingleton.Existing<ConfigManager>();
            var agents = world?._AgentManager;
            var her = GameCompanion.HerId == 0 ? null : agents?.GetAgent(GameCompanion.HerId);

            if (world == null || config == null || agents == null || her == null) return false;

            if (HerStats.Read(her) is not { } stats || GameTime.Read() is not { } time) return false;

            var kind = SleepRule.Want(time.Now, stats.Stamina, _wentToBedAt is { } wentAt ? SleepRule.NightOf(wentAt) : null, _settings);

            if (kind == SleepKind.None) return false;

            var beds = Beds(world, config, agents).Where(bed => bed.Button(kind) > 0).ToList();
            var spot = SleepRule.Bed(beds.Select(bed => bed.Spot).ToList(), _settings);
            var plan = spot == null ? WhereSheStands(kind) : InBed(world, config, agents, beds.First(bed => bed.Spot == spot), kind);

            if (!JobRunner.StartNeed(plan with { OnEnd = (_, _) => GotUp(plan.FurnitureId), OnNeverArrived = NeverGotToBed })) return false;

            _bedId = spot?.Id ?? 0;
            _isForTheNight = kind == SleepKind.Sleep;

            if (_isForTheNight) _wentToBedAt = time.Now;

            return true;
        }
        catch (Exception ex)
        {
            if (_reported.Add("sleep")) _log($"her sleep failed: {ex}");

            return false;
        }
    }

    /// <summary>
    /// The free sofas and lounge chairs on her floor, with their Nap button: furniture with a Nap button and no Sleep
    /// button that you aren't on or heading to.
    /// </summary>
    public static IReadOnlyList<(long Id, int NapButton)> FreeSeats()
    {
        var world = GameSingleton.Existing<BattleLogicWorld>();
        var config = GameSingleton.Existing<ConfigManager>();
        var agents = world?._AgentManager;

        if (world == null || config == null || agents == null || GameCompanion.HerId == 0) return Array.Empty<(long, int)>();

        return Beds(world, config, agents)
            .Where(bed => bed.SleepButton == 0 && bed.NapButton > 0 && bed.Spot.IsFree && bed.Spot.IsOnHerFloor)
            .Select(bed => (bed.Spot.Id, bed.NapButton))
            .ToList();
    }

    /// <summary>
    /// You are going to sleep in this bed and she can't share it. If she is in it or on her way to it she gets up,
    /// steps clear of it and finds another bed on her next think. If it was her night's sleep, she still has it to do.
    /// </summary>
    public void LeaveBed(long bedId)
    {
        if (_bedId == 0 || _bedId != bedId) return;

        if (_isForTheNight) _wentToBedAt = null;

        JobRunner.StopNeed();
    }

    /// <summary>Whether an action is lying down to sleep or nap, by its effect.</summary>
    public static bool IsSleepAction(int actionId) =>
        GameSingleton.Existing<ConfigManager>() is { } config && SleepRule.KindOf(ActionEffect(config, actionId)) != SleepKind.None;

    /// <summary>However her sleep ended, she is standing by the bed, so her next think walks her clear of it.</summary>
    private void GotUp(long bedId)
    {
        _bedId = 0;

        if (bedId > 0) _stepAway.From(bedId);
    }

    /// <summary>She never got to the bed, so the night's sleep is still to come: in another bed, or where she stands.</summary>
    private void NeverGotToBed()
    {
        if (_isForTheNight) _wentToBedAt = null;
    }

    private static NeedPlan WhereSheStands(SleepKind kind)
    {
        var action = kind == SleepKind.Nap ? NapAction : SleepAction;

        return new NeedPlan(Label(kind) + " where she stands", 0, 0) { Work = new[] { (action, 0L) } };
    }

    /// <summary>The bed's button. On a double bed she stands to one side of the spot the game gives a sleeper.</summary>
    private static NeedPlan InBed(BattleLogicWorld world, ConfigManager config, AgentManager agents, Bed bed, SleepKind kind)
    {
        var plan = new NeedPlan(Label(kind) + " in bed " + bed.Spot.Id, bed.Spot.Id, bed.Button(kind));

        if (!bed.Spot.IsDouble || agents.GetAgent(bed.Spot.Id) is not { } furniture) return plan;

        if (!config._Config_Furniture_Dict.TryGetValue(furniture.AgentConfigId, out var row) || row == null) return plan;

        SmartRecommendManager.ResolveFurnitureActionPos(world, bed.Spot.Id, row, out _, out var rotation);

        return plan with { Offset = SharedBed.Side(rotation) };
    }

    /// <summary>
    /// The beds at home: shown furniture on the home map with a Sleep or Nap button. A bed isn't free while an
    /// action of yours is on it or waiting for it. The sofas and the recliner use the bed's Nap action (button 314, action 7), so she naps on them
    /// too.
    /// </summary>
    private static List<Bed> Beds(BattleLogicWorld world, ConfigManager config, AgentManager agents)
    {
        var beds = new List<Bed>();
        var all = HomePass.Furniture(agents);
        var herFloor = agents.GetAgentFloor(GameCompanion.HerId);
        var yours = YourTargets(world, agents);

        for (var i = 0; i < all.Count; i++)
        {
            var furniture = all[i];

            if (!furniture._IsShow_k__BackingField || !agents.IsHomeMap(furniture._MapConfigId_k__BackingField)) continue;

            if (!config._Config_Furniture_Dict.TryGetValue(furniture.AgentConfigId, out var row) || row?.FurnitureFunc is not { Count: > 0 } funcs) continue;

            var (sleepButton, napButton) = Buttons(config, funcs);

            if (sleepButton == 0 && napButton == 0) continue;

            var id = furniture.InstanceId;

            if (JobRunner.IsBlocked(id)) continue;

            var spot = new BedSpot(id, SharedBed.IsDouble(furniture.AgentConfigId), !yours.Contains(id), agents.GetAgentFloor(id) == herFloor);

            beds.Add(new Bed(spot, sleepButton, napButton));
        }

        return beds;
    }

    /// <summary>The first Sleep and the first Nap button of a bed, by the effect of each button's first action.</summary>
    private static (int Sleep, int Nap) Buttons(ConfigManager config, Il2CppSystem.Collections.Generic.List<int> funcs)
    {
        var (sleep, nap) = (0, 0);

        for (var i = 0; i < funcs.Count; i++)
        {
            var kind = SleepRule.KindOf(EffectName(config, funcs[i]));

            if (kind == SleepKind.Sleep && sleep == 0) sleep = funcs[i];
            else if (kind == SleepKind.Nap && nap == 0) nap = funcs[i];
        }

        return (sleep, nap);
    }

    private static string? EffectName(ConfigManager config, int funcId)
    {
        if (!config._Config_FurnitureFunc_Dict.TryGetValue(funcId, out var func) || func?.ActionIds is not { Count: > 0 } actionIds) return null;

        return ActionEffect(config, actionIds[0]);
    }

    private static string? ActionEffect(ConfigManager config, int actionId)
    {
        if (!config._Config_Action_Dict.TryGetValue(actionId, out var action) || action == null) return null;

        return config._Config_Effect_Dict.TryGetValue(action.EffectConfigID, out var effect) ? effect?.ConfigName : null;
    }

    /// <summary>What your current action and the ones after it are on.</summary>
    internal static HashSet<long> YourTargets(BattleLogicWorld world, AgentManager agents)
    {
        var targets = new HashSet<long>();
        var you = agents.GetLeadingRole();
        var source = you == null ? null : world._ActionManager?.GetActionSource(you.InstanceId);

        if (source == null) return targets;

        if (source.CurrentAction is { } current) targets.Add(current.TargetId);

        for (var i = 0; source.ActionList != null && i < source.ActionList.Count; i++)
        {
            if (source.ActionList[i] is { } action) targets.Add(action.TargetId);
        }

        return targets;
    }

    private static string Label(SleepKind kind) => kind == SleepKind.Nap ? "a nap" : "her sleep";
}
