using System;
using System.Collections.Generic;
using Companionship.Core;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using Quaternion = UnityEngine.Quaternion;
using Vector3 = UnityEngine.Vector3;

namespace Companionship.Adapters;

/// <summary>
/// What she does for one of her needs (a meal, sleep). FurnitureId is where she walks first, 0 or less to do it where
/// she stands. Button is the furniture's Config_FurnitureFunc id whose actions she runs; Work replaces them with exact
/// actions and targets (the item she eats). Offset moves the spot she stands on. OnEnd gets whether it ran to the end and whether it failed by itself.
/// </summary>
internal sealed record NeedPlan(string Label, long FurnitureId, int Button)
{
    public IReadOnlyList<(int ActionId, long TargetId)>? Work { get; init; }

    public Vector3 Offset { get; init; }

    /// <summary>
    /// Where she stands for the furniture and the way she faces there, in place of its own spot. For furniture with no
    /// spot of its own, where the game would pick any free side.
    /// </summary>
    public (Vector3 Position, Quaternion Facing)? StandAt { get; init; }

    /// <summary>A spot to walk to, with no furniture and no button. Work runs there when she arrives.</summary>
    public Vector3? WalkTo { get; init; }

    /// <summary>Which way she faces at the end of the walk.</summary>
    public Quaternion Facing { get; init; } = Quaternion.identity;

    /// <summary>
    /// Something she does for fun when nothing is due. A meal, sleep or chore replaces it. It doesn't make her think
    /// again when it ends; its OnEnd says when she does.
    /// </summary>
    public bool IsPastime { get; init; }

    /// <summary>Called when she arrives; false cancels.</summary>
    public Func<bool>? OnArrive { get; init; }

    public Action<bool, bool>? OnEnd { get; init; }

    /// <summary>Called before OnEnd when it ended with her never getting to the furniture.</summary>
    public Action? OnNeverArrived { get; init; }
}

/// <summary>
/// Runs one chore and one need. It queues the walk to the furniture and the button's actions in her queue in one
/// batch, the way a click on a furniture button does (Vital Signs' ActionQueue), and follows them as they end:
/// ActionManager.RemoveAction tells whether an action finished or was broken off (forceBroken), and
/// BtThinkingManager.RemoveParentList, which every way of ending a list goes through, says the list is gone. The game
/// gives the button's reward and counts its daily use itself. Both targets pass the Dobby rule.
///
/// A job that does its work in OnArrive (cooking, brewing, the spray) skips the button's screen actions, since those
/// open a panel for the player and do nothing for her. Then the walk is the whole list. Taking a break (Cancel) stops
/// only the chore, so a meal or sleep keeps going.
/// </summary>
internal static class JobRunner
{
    private const string IfMissed = "her chores may never end";

    /// <summary>Open_CookingPanel, Open_BrewPanel and Default_OpenBag: they only open a screen.</summary>
    private static readonly HashSet<int> ScreenActions = new() { 1702, 9070, 3 };

    private static PatchKit? _hooks;
    private static ModLog? _log;
    private static Running? _chore;
    private static Running? _need;
    private static NeedPlan? _needPlan;

    private static readonly BlockedPlaces Blocked = new();
    private static readonly RetryPace Pace = new();

    /// <summary>Whether a chore or need was being followed when the action now ending began to end.</summary>
    private static bool _wasFollowing;

    /// <summary>The chore she is on, or null.</summary>
    public static (IChoreJob Job, JobCheck Check)? Current { get; private set; }

    /// <summary>True while she eats or sleeps for herself.</summary>
    public static bool IsNeedRunning => _needPlan != null;

    /// <summary>True while she is on a pastime.</summary>
    public static bool IsPastimeRunning => _needPlan?.IsPastime == true;

    /// <summary>The furniture her pastime is at, 0 for none.</summary>
    public static long PastimeFurnitureId => _needPlan is { IsPastime: true } plan ? plan.FurnitureId : 0;

    /// <summary>True while she leaves this furniture alone because she keeps failing to get to it.</summary>
    public static bool IsBlocked(long furnitureId) => GameTime.Read() is { } clock && Blocked.IsBlocked(furnitureId, clock.Now);

    /// <summary>A chore ended, done or not. The outcome's FailWhy says why not.</summary>
    public static event Action<IChoreJob, JobCheck, JobOutcome>? Ended;

    /// <summary>Stops her chore now. Ended is raised with Stopped. A meal or sleep keeps going.</summary>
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
        if (Current != null || (IsNeedRunning && !IsPastimeRunning) || GameCompanion.Settings is not { } settings) return;

        StopPastime();
        Current = (job, check);

        try
        {
            var plan = job.Plan(check, settings);
            var run = plan == null ? null : Queue(plan.FurnitureId, plan.FurnitureActionId, null, default, null, plan.OnArrive != null);

            if (plan == null || run == null)
            {
                End(false, HerTexts.CouldNotStart);

                return;
            }

            _chore = new Running(run, plan.OnArrive);
            _log?.Write($"she started {check.Key}");
        }
        catch (Exception ex)
        {
            _hooks?.Fail($"starting {check.Key}", ex);
            End(false, HerTexts.Error);
        }
    }

    /// <summary>
    /// Queues a meal, sleep or pastime. A meal or sleep takes over from a pastime. False when it couldn't start, so she
    /// can try something else.
    /// </summary>
    internal static bool StartNeed(NeedPlan plan)
    {
        var canReplace = IsPastimeRunning && !plan.IsPastime;

        if (Current != null || (IsNeedRunning && !canReplace)) return false;

        StopPastime();

        try
        {
            var run = plan.WalkTo is { } spot ? QueueWalk(spot, plan.Facing, plan.Work) : Queue(plan.FurnitureId, plan.Button, plan.Work, plan.Offset, plan.StandAt, plan.OnArrive != null);

            if (run == null)
            {
                _log?.Write($"she couldn't start {plan.Label}");

                return false;
            }

            _need = new Running(run, plan.OnArrive);
            _needPlan = plan;
            _log?.Write($"she started {plan.Label}");

            return true;
        }
        catch (Exception ex)
        {
            _hooks?.Fail($"starting {plan.Label}", ex);

            return false;
        }
    }

    /// <summary>Stops her meal or sleep now.</summary>
    internal static void StopNeed()
    {
        if (_need is not { } need) return;

        need.WasStopped = true;
        RemoveList(need, "stopping her meal or sleep");

        // The list hook ends it; this covers a list the game had already dropped.
        EndNeed(false);
    }

    /// <summary>Stops her pastime, if she is on one. A meal, sleep or chore stays.</summary>
    internal static void StopPastime()
    {
        if (IsPastimeRunning) StopNeed();
    }

    /// <summary>
    /// Ends the chore or need if its list left her queue without our hooks seeing it. No action source means nothing
    /// is queued, so a run is ended then too.
    /// </summary>
    internal static void CheckStillQueued(HerQueue queue)
    {
        if (_chore is { } chore && !queue.HasList(chore.Run.ListId)) End(chore.IsDone, HerTexts.Interrupted);

        if (_need is { } need && !queue.HasList(need.Run.ListId)) EndNeed(need.IsDone);
    }

    /// <summary>
    /// A new map loaded, so the old world and every list in it are gone. Ends the chore or need she was on there, or
    /// she would wait on it forever. There is nothing to take out of her queue.
    /// </summary>
    internal static void EndLeftovers()
    {
        if (_need != null) _need.WasStopped = true;

        End(false, HerTexts.Interrupted);
        EndNeed(false);
        Blocked.Clear();
        Pace.Worked();
    }

    /// <summary>Makes her think after a chore: right away, or a little later when one after another fails.</summary>
    internal static void ThinkAfterChore(bool isDone, bool wasStopped)
    {
        if (isDone) Pace.Worked();

        HerBrain.ThinkAfter(isDone || wasStopped ? 0 : Pace.Failed(RetryPace.LongestChoreWait));
    }

    /// <summary>What the game has her on and queued. Empty when the game has made no action source for her yet.</summary>
    internal static HerQueue ReadQueue(BattleLogicWorld world)
    {
        var source = world._ActionManager?.GetActionSource(GameCompanion.HerId);

        if (source == null) return HerQueue.Empty;

        var waiting = new List<int>();
        var lists = new List<long>();
        var actions = source.ActionList;
        var parents = source.ParentList;

        for (var i = 0; actions != null && i < actions.Count; i++)
        {
            if (actions[i] is { } action) waiting.Add(action.ActionId);
        }

        for (var i = 0; parents != null && i < parents.Count; i++)
        {
            if (parents[i] is { } parent) lists.Add(parent.ListId);
        }

        return new HerQueue(source.CurrentAction?.ActionId, waiting, lists, source.CurrentAction?.ParentId ?? 0);
    }

    /// <summary>
    /// Queues the walk to the furniture (or nothing, to stay where she stands) and then the work: the button's
    /// actions on the furniture, or the exact actions given. StandAt, when given, replaces the furniture's own spot.
    /// Null when there is nothing to queue.
    /// </summary>
    private static HerRun? Queue(
        long furnitureId, int button, IReadOnlyList<(int ActionId, long TargetId)>? exact, Vector3 offset,
        (Vector3 Position, Quaternion Facing)? standAt, bool dropScreens)
    {
        var world = GameSingleton.Existing<BattleLogicWorld>();
        var config = GameSingleton.Existing<ConfigManager>();
        var agents = world?._AgentManager;
        var her = agents?.GetAgent(GameCompanion.HerId);
        var cache = her == null ? null : AgentTools.GetAgentComponent<ActionCacheComponent>(her);

        if (world == null || config == null || agents == null || her == null || cache == null) return null;

        if (Spot(world, config, agents, her, furnitureId) is not { } spot) return null;

        var work = exact != null ? new List<(int ActionId, long TargetId)>(exact) : ButtonWork(config, button, furnitureId);

        if (work == null) return null;

        if (dropScreens) work.RemoveAll(step => ScreenActions.Contains(step.ActionId));

        if (work.Count == 0 && spot.Approach <= 0) return null;

        var (position, rotation) = standAt ?? (spot.Position + offset, spot.Rotation);
        var mode = cache.Mode;

        try
        {
            cache.ClearActionCache();
            cache.InitMode(ActionMode.Default);

            if (button > 0) cache.PendingClickedFuncId = button;

            if (spot.Approach > 0) cache.AddAction(spot.Approach, furnitureId, position, rotation);

            foreach (var step in work) cache.AddAction(step.ActionId, step.TargetId, position, rotation);

            var listId = cache.DoActionCache(ActionSourceType.AIDriven);
            var workIds = work.ConvertAll(step => step.ActionId);

            return listId > 0 ? new HerRun(listId, spot.Approach, workIds) : null;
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

    /// <summary>
    /// Queues a plain walk to a spot, the way a click on the ground or the player stepping back from a blast does
    /// (InputPositionComponent.SetInputPosition, Furniture.RetreatLeaderFromBlast): the move action with no target.
    /// The work, when there is any, runs on that spot when she gets there.
    /// </summary>
    private static HerRun? QueueWalk(Vector3 spot, Quaternion facing, IReadOnlyList<(int ActionId, long TargetId)>? work)
    {
        var her = GameSingleton.Existing<BattleLogicWorld>()?._AgentManager?.GetAgent(GameCompanion.HerId);
        var cache = her == null ? null : AgentTools.GetAgentComponent<ActionCacheComponent>(her);

        if (cache == null) return null;

        var mode = cache.Mode;

        try
        {
            cache.ClearActionCache();
            cache.InitMode(ActionMode.Default);
            cache.AddAction(HerQueue.Move, -1, spot, facing);

            var workIds = new List<int>();

            foreach (var step in work ?? Array.Empty<(int ActionId, long TargetId)>())
            {
                cache.AddAction(step.ActionId, step.TargetId, spot, facing);
                workIds.Add(step.ActionId);
            }

            var listId = cache.DoActionCache(ActionSourceType.AIDriven);

            return listId > 0 ? new HerRun(listId, HerQueue.Move, workIds) : null;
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

    /// <summary>Where she stands and the walk that gets her there. No furniture means where she is now, with no walk.</summary>
    private static (Vector3 Position, UnityEngine.Quaternion Rotation, int Approach)? Spot(
        BattleLogicWorld world, ConfigManager config, AgentManager agents, BaseAgent her, long furnitureId)
    {
        if (furnitureId <= 0)
        {
            var place = AgentTools.GetAgentComponent<TransformComponent>(her);

            return place == null ? null : (place.Position, place.Rotation, 0);
        }

        if (agents.GetAgent(furnitureId) is not { } furniture || !config._Config_Furniture_Dict.ContainsKey(furniture.AgentConfigId)) return null;

        var row = config._Config_Furniture_Dict[furniture.AgentConfigId];

        SmartRecommendManager.ResolveFurnitureActionPos(world, furnitureId, row, out var position, out var rotation);

        return (position, rotation, row.ActionId);
    }

    private static List<(int ActionId, long TargetId)>? ButtonWork(ConfigManager config, int button, long furnitureId)
    {
        if (!config._Config_FurnitureFunc_Dict.ContainsKey(button) || config._Config_FurnitureFunc_Dict[button]?.ActionIds is not { } actionIds) return null;

        var work = new List<(int ActionId, long TargetId)>();

        for (var i = 0; i < actionIds.Count; i++) work.Add((actionIds[i], furnitureId));

        return work;
    }

    private static void Stop(Phrase why)
    {
        if (Current == null) return;

        if (_chore is { } chore)
        {
            chore.StopWhy = why;
            RemoveList(chore, "stopping her chore");
        }

        // The list hook ends it; this covers a list the game had already dropped.
        if (Current != null) End(false, why);
    }

    private static void RemoveList(Running running, string doing)
    {
        try
        {
            if (GameSingleton.Existing<BattleLogicWorld>()?._ActionManager is { } actions) actions.RemoveParentList(GameCompanion.HerId, running.Run.ListId, true);
        }
        catch (Exception ex)
        {
            _hooks?.Fail(doing, ex);
        }
    }

    /// <summary>
    /// Works out what the action being removed means before the game removes it, because the game ends the list
    /// inside RemoveAction when that was its last action, and the list hook must see it.
    /// </summary>
    private static void BeforeActionEnds(ActionManager __instance, long __0, long __1, bool __2)
    {
        try
        {
            // Removing one agent's action can remove another's inside it, so a call for anyone else must leave hers alone.
            if (__0 != GameCompanion.HerId) return;

            if (_chore != null) _chore.Step = RunStep.None;

            if (_need != null) _need.Step = RunStep.None;

            _wasFollowing = _chore != null || _need != null;

            if (!_wasFollowing) return;

            var source = __instance.GetActionSource(__0);

            if (source == null || source.CurrentTaskBt != __1 || source.CurrentAction is not { } action) return;

            if (_chore != null) _chore.Step = _chore.Run.OnActionEnded(action.ParentId, action.ActionId, __2);

            if (_need != null) _need.Step = _need.Run.OnActionEnded(action.ParentId, action.ActionId, __2);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("reading her action", ex);
        }
    }

    private static void AfterActionEnds(long __0, bool __2)
    {
        try
        {
            if (__0 != GameCompanion.HerId) return;

            // An action of hers ended that none of our runs follow, like the rest of a list we took out (HerQueue's
            // leftover). Nothing else makes her think when it clears, so she would stand there until her next think.
            // The game can end our list inside RemoveAction, so this asks whether a run was followed when it began.
            // One that was broken off may break again as soon as it is queued, so those get slower and slower.
            if (!_wasFollowing)
            {
                if (!__2) Pace.Worked();

                HerBrain.ThinkAfter(__2 ? Pace.Failed() : 0);

                return;
            }

            if (_chore is { } chore)
            {
                var step = TakeStep(chore);

                if (step == RunStep.Arrived && !Arrive(chore)) Stop(HerTexts.NotNeeded);
                else if (step == RunStep.WorkDone) End(true, HerTexts.Interrupted);
            }

            if (_need is { } need)
            {
                var step = TakeStep(need);

                if (step == RunStep.Arrived && !Arrive(need)) StopNeed();
                else if (step == RunStep.WorkDone) EndNeed(true);
            }
        }
        catch (Exception ex)
        {
            _hooks?.Fail("following her action", ex);
        }
    }

    private static void AfterListEnds(long __0, long __1)
    {
        try
        {
            if (__0 != GameCompanion.HerId) return;

            if (_chore is { } chore && __1 == chore.Run.ListId)
            {
                var hasArrived = TakeStep(chore) != RunStep.Arrived || Arrive(chore);

                End(chore.IsDone, chore.StopWhy ?? (hasArrived ? HerTexts.Interrupted : HerTexts.NotNeeded));
            }

            if (_need is { } need && __1 == need.Run.ListId)
            {
                if (TakeStep(need) == RunStep.Arrived) Arrive(need);

                EndNeed(need.IsDone);
            }
        }
        catch (Exception ex)
        {
            _hooks?.Fail("ending her chore", ex);
        }
    }

    private static RunStep TakeStep(Running running)
    {
        var step = running.Step;

        running.Step = RunStep.None;

        return step;
    }

    /// <summary>Runs the plan's OnArrive. False when it says no or throws, and then the run can't count as done.</summary>
    private static bool Arrive(Running running)
    {
        try
        {
            if (running.OnArrive == null || running.OnArrive()) return true;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("doing her work at the furniture", ex);
        }

        running.ArriveFailed = true;

        return false;
    }

    /// <summary>Lets the job finish up and tells everyone. Why is used when it didn't run to the end and the job gave no reason.</summary>
    private static void End(bool ranToEnd, Phrase why)
    {
        if (Current is not { } current) return;

        Current = null;
        _chore = null;

        var outcome = Finish(current.Job, current.Check, ranToEnd, why);

        _log?.Write(outcome.IsDone ? $"she finished {current.Check.Key}" : $"she didn't finish {current.Check.Key}: {outcome.FailWhy}");
        Ended?.Invoke(current.Job, current.Check, outcome);
    }

    private static void EndNeed(bool ranToEnd)
    {
        if (_needPlan is not { } plan) return;

        var hasFailed = _need is { } need && NoteHowItWent(need, plan, ranToEnd);
        var neverArrived = _need is { Run.HasArrived: false };

        _need = null;
        _needPlan = null;

        try
        {
            if (neverArrived) plan.OnNeverArrived?.Invoke();

            plan.OnEnd?.Invoke(ranToEnd, hasFailed);
        }
        catch (Exception ex)
        {
            _hooks?.Fail($"ending {plan.Label}", ex);
        }

        _log?.Write(ranToEnd ? $"she finished {plan.Label}" : $"she stopped {plan.Label}");

        if (!plan.IsPastime) HerBrain.ThinkAfter(hasFailed ? Pace.Failed() : 0);
    }

    /// <summary>
    /// Remembers whether she could get to the furniture and use it. When she can't, the game drops the walk right
    /// away, so picking the same place again at once would do that on every frame. True when it failed by itself.
    /// </summary>
    private static bool NoteHowItWent(Running need, NeedPlan plan, bool ranToEnd)
    {
        if (ranToEnd)
        {
            Blocked.Reached(plan.FurnitureId);
            Pace.Worked();

            return false;
        }

        if (need.WasStopped && !need.ArriveFailed) return false;

        if ((need.ArriveFailed || !need.Run.HasArrived) && GameTime.Read() is { } clock) Blocked.Missed(plan.FurnitureId, clock.Now);

        return true;
    }

    private static JobOutcome Finish(IChoreJob job, JobCheck check, bool ranToEnd, Phrase why)
    {
        var isChinese = GameLanguage.IsChinese();

        try
        {
            var outcome = GameCompanion.Settings is { } settings
                ? job.Finish(check, ranToEnd, settings)
                : new JobOutcome(false, Array.Empty<WentEntry>(), "");

            return outcome.EndedBecause(why.Pick(isChinese), why == HerTexts.Stopped);
        }
        catch (Exception ex)
        {
            _hooks?.Fail($"finishing {check.Key}", ex);

            return new JobOutcome(false, Array.Empty<WentEntry>(), HerTexts.Error.Pick(isChinese));
        }
    }

    /// <summary>One queued list we follow: its run, the plan's OnArrive and what the last action meant.</summary>
    private sealed class Running
    {
        public Running(HerRun run, Func<bool>? onArrive)
        {
            Run = run;
            OnArrive = onArrive;
        }

        public HerRun Run { get; }

        public Func<bool>? OnArrive { get; }

        public bool ArriveFailed { get; set; }

        /// <summary>We ended it on purpose, so it says nothing about the furniture.</summary>
        public bool WasStopped { get; set; }

        public Phrase? StopWhy { get; set; }

        public RunStep Step { get; set; }

        public bool IsDone => Run.HasArrived && Run.RanToEnd && !ArriveFailed;
    }
}
