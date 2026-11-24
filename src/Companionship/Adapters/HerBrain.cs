using System;
using Companionship.Core;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.Injection;

namespace Companionship.Adapters;

/// <summary>
/// How she thinks. The game picks an NPC's behavior tree by its Config_Player TargetDecision, from the trees
/// BtThinkingManager.LoadConfigs builds out of its HandMadeConfigRegistry. We add our own tree to that registry
/// before LoadConfigs runs. It holds only the player's toilet branch, so she doesn't wander, mope or eat and sleep
/// the stock neighbor's way. If the tree can't be made, her row keeps the stock neighbor tree.
///
/// Eating, sleep and chores don't come from the tree. After each of her thinks (DecideComponent.TriggerThink, on the
/// game's think timer) she checks, with her queue empty, whether she should eat (Eat), then sleep (Sleep), then
/// takes the next job from NextJob. The JobRunner queues each through her ActionCacheComponent. Taking a break
/// only stops NextJob, so she still eats and sleeps. LoadConfigs and TriggerThink pass the Dobby rule.
/// </summary>
internal static class HerBrain
{
    public const string Key = "Companionship/HerAI";

    private const string IfMissed = "she won't do chores";

    private static readonly ThinkNotes Notes = new();
    private static PatchKit? _hooks;
    private static ModLog? _log;
    private static bool _isInjected;

    /// <summary>The job she does next, or null when nothing is due. Set by whoever sorts Up next.</summary>
    public static Func<(IChoreJob Job, JobCheck Check)?>? NextJob { get; set; }

    /// <summary>Starts a meal when she is hungry. True when it started, so she doesn't also pick a chore.</summary>
    public static Func<bool>? Eat { get; set; }

    /// <summary>Puts her to bed or down for a nap when it is time. True when it started.</summary>
    public static Func<bool>? Sleep { get; set; }

    /// <summary>She thought, outside a siege. Raised before NextJob is asked, busy or not, so Up next can be checked again first.</summary>
    public static event Action? Thought;

    /// <summary>True once our tree was built in this game start.</summary>
    public static bool IsReady { get; private set; }

    /// <summary>The TargetDecision her row gets: our tree when it was built, else null to keep the stock row's.</summary>
    public static string? Decision => IsReady ? Key : null;

    public static void Apply(PatchKit hooks, ModLog log)
    {
        _hooks = hooks;
        _log = log;
        _isInjected = Inject(log);

        hooks.Patch(typeof(HerBrain), typeof(BtThinkingManager), nameof(BtThinkingManager.LoadConfigs), prefix: nameof(AddTree), consequence: "she thinks like the stock neighbor");
        hooks.Patch(typeof(HerBrain), typeof(DecideComponent), nameof(DecideComponent.TriggerThink), postfix: nameof(AfterThink), consequence: IfMissed);
        JobRunner.Apply(hooks, log);
    }

    /// <summary>
    /// Makes her think on the next frame. An NPC thinks once per AIThinkTime (one game hour), so without this she
    /// would stand around for up to an hour after a chore ends or after you ask her for one.
    /// </summary>
    public static void ThinkSoon()
    {
        try
        {
            var her = GameSingleton.Existing<BattleLogicWorld>()?._AgentManager?.GetAgent(GameCompanion.HerId);
            var brain = her == null ? null : AgentTools.GetAgentComponent<DecideComponent>(her);

            if (brain != null) brain.CurTime = brain.ThinkTime;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("asking her to think", ex);
        }
    }

    internal static void Built() => IsReady = true;

    internal static void BuildFailed(Exception ex)
    {
        IsReady = false;
        _hooks?.Fail("building her behavior tree", ex);
    }

    private static bool Inject(ModLog log)
    {
        try
        {
            ClassInjector.RegisterTypeInIl2Cpp<HerBrainConfig>();

            return true;
        }
        catch (Exception ex)
        {
            log.WriteError($"her behavior tree can't be added, so she thinks like the stock neighbor: {ex.Message}");

            return false;
        }
    }

    private static void AddTree()
    {
        try
        {
            if (!_isInjected) return;

            var registry = BtThinkingManager.HandMadeConfigRegistry;

            if (registry == null || registry.ContainsKey(Key)) return;

            registry[Key] = DelegateSupport.ConvertDelegate<Il2CppSystem.Func<BaseBtThinkingHandMadeConfig>>(
                new Func<BaseBtThinkingHandMadeConfig>(() => new HerBrainConfig()));
            _log?.Write("her behavior tree is in the game's list");
        }
        catch (Exception ex)
        {
            _hooks?.Fail("adding her behavior tree", ex);
        }
    }

    private static void AfterThink(DecideComponent __instance)
    {
        try
        {
            var world = GameSingleton.Existing<BattleLogicWorld>();

            if (world == null || !GameCompanion.IsHer(world._AgentManager, __instance.ownerInstanceId)) return;

            if (Notes.Note(Think(world)) is { } note) _log?.Write(note);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("picking her next chore", ex);
        }
    }

    /// <summary>One think: stop for a siege, check Up next, then a meal, sleep or the next chore if she is free.</summary>
    private static ThinkResult Think(BattleLogicWorld world)
    {
        if (world._TowerWaveManager?.IsWaveActive() == true)
        {
            JobRunner.StopForSiege();

            return ThinkResult.Siege;
        }

        JobRunner.CheckStillQueued(world);
        Thought?.Invoke();

        if (JobRunner.Current != null || JobRunner.IsNeedRunning) return ThinkResult.OnOurWork;
        if (!IsFree(world)) return ThinkResult.GameBusy;
        if (Eat?.Invoke() == true || Sleep?.Invoke() == true) return ThinkResult.StartedNeed;
        if (NextJob?.Invoke() is not { } next) return ThinkResult.NothingDue;

        JobRunner.Start(next.Job, next.Check);

        return ThinkResult.StartedJob;
    }

    /// <summary>Nothing running, nothing queued: her needs gave her nothing to do this think.</summary>
    private static bool IsFree(BattleLogicWorld world)
    {
        var source = world._ActionManager?.GetActionSource(GameCompanion.HerId);

        if (source == null || source.CurrentAction != null || source.ParentList is { Count: > 0 }) return false;

        var her = world._AgentManager?.GetAgent(GameCompanion.HerId);
        var cache = her == null ? null : AgentTools.GetAgentComponent<ActionCacheComponent>(her);

        return cache != null && cache.GetCacheCount() == 0;
    }
}

/// <summary>
/// Her behavior tree, a class the game builds like the stock trees (BaseBtHandMadeConfig.GetConfig calls Build). Its
/// one branch is the player's toilet (T_Default_LeadingRoleAI.BuildBranch_Diarrhea). That builder only adds nodes
/// under the parent it gets, so any instance of its class can build it into our tree. Her eating and sleep are ours
/// (Eating, Sleep), so the stock neighbor's hunger and sleep branches are left out.
/// </summary>
public sealed class HerBrainConfig : BaseBtThinkingHandMadeConfig
{
    /// <summary>The game's Calculate_Target event, the one the stock trees answer.</summary>
    private const int CalculateTarget = 999;

    public HerBrainConfig(IntPtr pointer) : base(pointer)
    {
    }

    public HerBrainConfig() : base(ClassInjector.DerivedConstructorPointer<HerBrainConfig>())
    {
        ClassInjector.DerivedConstructorBody(this);
    }

    public override void Build()
    {
        try
        {
            var needs = OnEvent(CalculateTarget, ((BtCalculateTargetEventMsg)CalculateTarget).ToString()).AddSequence();

            new T_Default_LeadingRoleAI().BuildBranch_Diarrhea(needs);
            HerBrain.Built();
        }
        catch (Exception ex)
        {
            HerBrain.BuildFailed(ex);
        }
    }
}
