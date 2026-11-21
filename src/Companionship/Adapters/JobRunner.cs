using System;
using System.Collections.Generic;
using Companionship.Core;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;

namespace Companionship.Adapters;

/// <summary>
/// Runs one chore. It queues the walk to the furniture and the button's actions in her queue in one batch, the way
/// a click on a furniture button does (Vital Signs' ActionQueue), and follows them as they end:
/// ActionManager.RemoveAction tells whether an action finished or was broken off (forceBroken), and
/// BtThinkingManager.RemoveParentList, which every way of ending a list goes through, says the list is gone. The game
/// gives the button's reward and counts its daily use itself. Both targets pass the Dobby rule.
/// </summary>
internal static class JobRunner
{
    private const string IfMissed = "her chores may never end";

    private static PatchKit? _hooks;
    private static ModLog? _log;
    private static HerRun? _run;
    private static JobPlan? _plan;
    private static Phrase? _stopWhy;

    /// <summary>The chore she is on, or null.</summary>
    public static (IChoreJob Job, JobCheck Check)? Current { get; private set; }

    /// <summary>A chore ended, done or not. The outcome's FailWhy says why not.</summary>
    public static event Action<IChoreJob, JobCheck, JobOutcome>? Ended;

    /// <summary>Stops her chore now. Ended is raised with Stopped.</summary>
    public static void Cancel() => Stop(HerTexts.Stopped);

    internal static void Apply(PatchKit hooks, ModLog log)
    {
        _hooks = hooks;
        _log = log;

        hooks.Patch(typeof(JobRunner), typeof(ActionManager), nameof(ActionManager.RemoveAction),
            prefix: nameof(BeforeActionEnds), postfix: nameof(AfterActionEnds), consequence: IfMissed);
        hooks.Patch(typeof(JobRunner), typeof(BtThinkingManager), nameof(BtThinkingManager.RemoveParentList), postfix: nameof(AfterListEnds), consequence: IfMissed);
    }

    /// <summary>Queues the job, or raises Ended right away with why it couldn't start.</summary>
    internal static void Start(IChoreJob job, JobCheck check)
    {
        if (Current != null || GameCompanion.Settings is not { } settings) return;

        Current = (job, check);

        try
        {
            var plan = job.Plan(check, settings);

            if (plan == null || Queue(plan) is not { } run)
            {
                End(false, HerTexts.CouldNotStart);

                return;
            }

            _plan = plan;
            _run = run;
            _log?.Write($"she started {check.Key}");
        }
        catch (Exception ex)
        {
            _hooks?.Fail($"starting {check.Key}", ex);
            End(false, HerTexts.Error);
        }
    }

    internal static void StopForSiege() => Stop(HerTexts.Siege);

    /// <summary>Ends the chore if its list left her queue without our hooks seeing it.</summary>
    internal static void CheckStillQueued(BattleLogicWorld world)
    {
        if (_run == null) return;

        var lists = world._ActionManager?.GetActionSource(GameCompanion.HerId)?.ParentList;

        if (lists == null) return;

        for (var i = 0; i < lists.Count; i++)
        {
            if (lists[i]?.ListId == _run.ListId) return;
        }

        End(_run.RanToEnd, HerTexts.Interrupted);
    }

    private static HerRun? Queue(JobPlan plan)
    {
        var world = GameSingleton.Existing<BattleLogicWorld>();
        var config = GameSingleton.Existing<ConfigManager>();
        var agents = world?._AgentManager;
        var her = agents?.GetAgent(GameCompanion.HerId);
        var cache = her == null ? null : AgentTools.GetAgentComponent<ActionCacheComponent>(her);

        if (world == null || config == null || agents == null || cache == null) return null;

        if (agents.GetAgent(plan.FurnitureId) is not { } furniture || !config._Config_Furniture_Dict.ContainsKey(furniture.AgentConfigId)) return null;

        if (!config._Config_FurnitureFunc_Dict.ContainsKey(plan.FurnitureActionId) || config._Config_FurnitureFunc_Dict[plan.FurnitureActionId]?.ActionIds is not { } actionIds) return null;

        var row = config._Config_Furniture_Dict[furniture.AgentConfigId];
        var work = new List<int>();

        for (var i = 0; i < actionIds.Count; i++) work.Add(actionIds[i]);

        if (work.Count == 0) return null;

        SmartRecommendManager.ResolveFurnitureActionPos(world, plan.FurnitureId, row, out var position, out var rotation);

        var mode = cache.Mode;

        try
        {
            cache.ClearActionCache();
            cache.InitMode(ActionMode.Default);
            cache.PendingClickedFuncId = plan.FurnitureActionId;

            if (row.ActionId > 0) cache.AddAction(row.ActionId, plan.FurnitureId, position, rotation);

            foreach (var actionId in work) cache.AddAction(actionId, plan.FurnitureId, position, rotation);

            var listId = cache.DoActionCache(ActionSourceType.AIDriven);

            return listId > 0 ? new HerRun(listId, row.ActionId, work) : null;
        }
        catch (Exception)
        {
            cache.ClearActionCache();

            throw;
        }
        finally
        {
            cache.InitMode(mode);
        }
    }

    private static void Stop(Phrase why)
    {
        if (Current == null) return;

        _stopWhy = why;

        try
        {
            if (_run != null && GameSingleton.Existing<BattleLogicWorld>()?._ActionManager is { } actions) actions.RemoveParentList(GameCompanion.HerId, _run.ListId, true);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("stopping her chore", ex);
        }

        // The list hook ends it; this covers a list the game had already dropped.
        if (Current != null) End(false, why);
    }

    /// <summary>
    /// What the action being removed means for her chore. It is counted before the game removes it, because the game
    /// ends the list inside RemoveAction when that was its last action, and the list hook must see it as done.
    /// </summary>
    private static RunStep _step;

    private static void BeforeActionEnds(ActionManager __instance, long __0, long __1, bool __2)
    {
        try
        {
            _step = RunStep.None;

            if (_run == null || __0 != GameCompanion.HerId) return;

            var source = __instance.GetActionSource(__0);

            if (source == null || source.CurrentTaskBt != __1 || source.CurrentAction is not { } action) return;

            _step = _run.OnActionEnded(action.ParentId, action.ActionId, __2);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("reading her chore's action", ex);
        }
    }

    private static void AfterActionEnds(long __0)
    {
        try
        {
            var step = _step;

            _step = RunStep.None;

            if (step == RunStep.None || _plan == null || __0 != GameCompanion.HerId) return;

            if (step == RunStep.Arrived && _plan.OnArrive is { } onArrive && !onArrive())
            {
                Stop(HerTexts.NotNeeded);

                return;
            }

            if (step == RunStep.WorkDone) End(true, HerTexts.Interrupted);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("following her chore", ex);
        }
    }

    private static void AfterListEnds(long __0, long __1)
    {
        try
        {
            if (_run == null || __0 != GameCompanion.HerId || __1 != _run.ListId) return;

            End(_run.RanToEnd, _stopWhy ?? HerTexts.Interrupted);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("ending her chore", ex);
        }
    }

    /// <summary>Lets the job finish up and tells everyone. Why is used when it didn't run to the end and the job gave no reason.</summary>
    private static void End(bool ranToEnd, Phrase why)
    {
        if (Current is not { } current) return;

        Current = null;
        _run = null;
        _plan = null;
        _stopWhy = null;

        var outcome = Finish(current.Job, current.Check, ranToEnd, why);

        _log?.Write(outcome.IsDone ? $"she finished {current.Check.Key}" : $"she didn't finish {current.Check.Key}: {outcome.FailWhy}");
        Ended?.Invoke(current.Job, current.Check, outcome);
    }

    private static JobOutcome Finish(IChoreJob job, JobCheck check, bool ranToEnd, Phrase why)
    {
        var isChinese = GameLanguage.IsChinese();

        try
        {
            var outcome = GameCompanion.Settings is { } settings
                ? job.Finish(check, ranToEnd, settings)
                : new JobOutcome(false, Array.Empty<WentEntry>(), "");

            return outcome.IsDone || outcome.FailWhy != "" ? outcome : outcome with { FailWhy = why.Pick(isChinese) };
        }
        catch (Exception ex)
        {
            _hooks?.Fail($"finishing {check.Key}", ex);

            return new JobOutcome(false, Array.Empty<WentEntry>(), HerTexts.Error.Pick(isChinese));
        }
    }
}
