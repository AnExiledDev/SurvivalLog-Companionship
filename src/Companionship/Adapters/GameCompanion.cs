using System;
using System.Collections.Generic;
using Companionship.Core;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using UnityEngine;
using DynamicNpc = GameCore.HotUpdate.Battle.Logic.DynamicNpc;
using IdMap = Il2CppSystem.Collections.Generic.Dictionary<long, long>;
using Il2CppStrings = Il2CppSystem.Collections.Generic.List<string>;

namespace Companionship.Adapters;

/// <summary>
/// Her in the world. Her row goes into Config_Player before a map's agents load, so a save with her in it makes her
/// again. When a map has loaded, the MoveIn check decides whether to make her: with AgentManager.CreateDynamicNpc,
/// the way Furniture.TrySpawnRobot makes a robot mid-run, at your feet. The run remembers her with two tags in the
/// save. BattleLogicWorld.StartBattle passes the Dobby rule.
/// </summary>
internal static class GameCompanion
{
    public const string MovedInTag = "Companionship_MovedIn";
    public const string MovedOutTag = "Companionship_MovedOut";

    /// <summary>The neighbor moved in from the question, which ends their story in this run.</summary>
    public const string QuestMoveInTag = "Companionship_QuestMoveIn";

    /// <summary>You told the neighbor to stay next door.</summary>
    public const string SaidStayTag = "Companionship_SaidStay";

    private const string IfMissed = "she can't move in";

    private static PatchKit? _hooks;
    private static ModLog? _log;
    private static ISettings? _settings;
    private static RunFacts _run = new(0, false, 0, false);
    private static HerModel? _model;
    private static Dictionary<long, long> _newIds = new();

    /// <summary>A home map finished loading. She is in it by now if she lives here.</summary>
    public static event Action? HomeLoaded;

    /// <summary>Her NPC's instance id, 0 while she isn't in the world. The hooks check this first, so it stays a plain number.</summary>
    public static long HerId { get; private set; }

    /// <summary>True while the mod takes her out itself, so Danger lets her go.</summary>
    public static bool IsLeaving { get; private set; }

    /// <summary>True from a home map's load until the next map starts loading or you leave for the main menu. Her panel works only then.</summary>
    public static bool IsHomeLoaded { get; private set; }

    /// <summary>The run as the move-in check sees it now, null before a map has loaded.</summary>
    public static MoveInState? RunState()
    {
        try
        {
            return GameSingleton.Existing<BattleLogicWorld>() is { } world ? StateOf(world, IsHomeLoaded) : null;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("reading the run", ex);

            return null;
        }
    }

    internal static ISettings? Settings => _settings;

    /// <summary>The neighbor of the character this run is played with, null when they have no story.</summary>
    internal static Neighbor? Neighbor => _run.IsKittenRun ? null : NeighborQuest.For(_run.PlayerSelectId);

    internal static ModLog? Log => _log;

    public static void Apply(PatchKit hooks, ModLog log, ISettings settings)
    {
        _hooks = hooks;
        _log = log;
        _settings = settings;

        hooks.Patch(typeof(GameCompanion), typeof(BattleLogicWorld), nameof(BattleLogicWorld.StartBattle),
            prefix: nameof(AddHerRow), postfix: nameof(AfterMapLoaded), consequence: IfMissed);

        hooks.Patch(typeof(GameCompanion), typeof(GameSaveManager), nameof(GameSaveManager.BattleToMain), null,
            postfix: nameof(AfterLeave), consequence: "her panel opens on the main menu");

        // The game makes every agent again on each load, then hands this call the map from old ids to new ones.
        hooks.Patch(typeof(GameCompanion), typeof(PowerManager), nameof(PowerManager.RemapInstanceIds), new[] { typeof(IdMap) },
            prefix: nameof(BeforeRemap), consequence: "a craft she had going when the game loads stays on the bench");
    }

    /// <summary>Her card, or null when she isn't here.</summary>
    public static HerView? Her
    {
        get
        {
            try
            {
                return ReadHer();
            }
            catch (Exception ex)
            {
                _hooks?.Fail("reading her card", ex);

                return null;
            }
        }
    }

    /// <summary>
    /// Gives her the model the setting picks now. Her row is rewritten either way; when she is here she is taken out
    /// and made again where she stands, with the same hunger, tiredness, mood and health. Her bag is not carried over.
    /// </summary>
    public static void ApplyModel()
    {
        try
        {
            SwapModel();
        }
        catch (Exception ex)
        {
            _hooks?.Fail("changing her model", ex);
        }
    }

    /// <summary>She leaves for good in this run: her chore stops, she is taken out, and she never moves in again.</summary>
    public static void MoveOut()
    {
        try
        {
            var world = GameSingleton.Existing<BattleLogicWorld>();

            if (world?._TagManager == null) return;

            JobRunner.Cancel();
            JobRunner.StopNeed();
            TakeOut(world);
            world._TagManager.AddTags(Tags(MovedOutTag));
            _log?.Write("she moved out");
        }
        catch (Exception ex)
        {
            _hooks?.Fail("moving her out", ex);
        }
    }

    /// <summary>Runs the move-in check now, as a home load would. For uninstall prep turned off while you're home.</summary>
    public static void MoveInNow()
    {
        try
        {
            var world = GameSingleton.Existing<BattleLogicWorld>();
            var agents = world?._AgentManager;

            if (world == null || agents == null || !IsHomeLoaded) return;

            HerId = FindHer(agents)?.InstanceId ?? 0;
            MoveInIfDue(world, agents, true);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("moving her in", ex);
        }
    }

    /// <summary>
    /// True when the agent with this id is her. A match on her row is enough, so she is found even when HerId was
    /// never set or went stale (a map load that ran before her NPC was in the list). A new match updates HerId.
    /// </summary>
    internal static bool IsHer(AgentManager? agents, long id)
    {
        if (id == 0) return false;

        if (id == HerId) return true;

        if (agents?.GetAgent(id) is not DynamicNpc her || her.AgentConfigId != HerRow.Id || her.IsDead) return false;

        _log?.Write($"found her in the world (her id was {HerId}, now {id})");
        HerId = id;

        return true;
    }

    internal static DynamicNpc? FindHer(AgentManager agents)
    {
        var her = agents.GetDynamicNpcByConfigId(HerRow.Id);

        return her == null || her.IsDead ? null : her;
    }

    private static void AddHerRow(GameSaveData __0)
    {
        try
        {
            var config = GameSingleton.Existing<ConfigManager>();

            if (config == null || __0 == null || _settings == null) return;

            HerId = 0;
            IsHomeLoaded = false;
            _newIds = new Dictionary<long, long>();
            _run = new RunFacts(__0.PlayerSelectId, __0.IsCasualEndless, __0.EndlessOriginEnding, GameKey.IsCatEpisodeSave(__0));
            WriteRow(config);
            NeighborOffer.WriteRows(config);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("adding her row", ex);
        }
    }

    private static void AfterLeave() => IsHomeLoaded = false;

    private static void BeforeRemap(IdMap __0)
    {
        try
        {
            if (__0 == null) return;

            var newIds = new Dictionary<long, long>();

            foreach (var pair in __0) newIds[pair.Key] = pair.Value;

            _newIds = newIds;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("following her benches to their new ids", ex);
        }
    }

    private static void AfterMapLoaded()
    {
        try
        {
            var world = GameSingleton.Existing<BattleLogicWorld>();
            var agents = world?._AgentManager;

            if (world == null || agents == null || _settings == null) return;

            var isAtHome = agents.IsHomeMap(ExploreSearchStateManager.GetCurrentMapId());

            HerId = FindHer(agents)?.InstanceId ?? 0;
            IsHomeLoaded = isAtHome;
            JobRunner.EndLeftovers();
            HerBrain.NewMap();
            MoveInIfDue(world, agents, isAtHome);

            if (isAtHome) _log?.Write(HerId != 0 ? $"home loaded, she is here (id {HerId})" : "home loaded, she isn't here");

            if (isAtHome) HomeLoaded?.Invoke();
        }
        catch (Exception ex)
        {
            _hooks?.Fail("moving her in", ex);
        }
    }

    /// <summary>Brings the neighbor in after a yes to the question. False when they couldn't come, and then the save keeps no mark of it.</summary>
    internal static bool MoveInFromQuest()
    {
        var world = GameSingleton.Existing<BattleLogicWorld>();
        var tags = world?._TagManager;

        if (world == null || tags == null || world._AgentManager is not { } agents || !IsHomeLoaded) return false;

        if (!PutAtHome(world, agents)) return false;

        tags.AddTags(Tags(MovedInTag));
        tags.AddTags(Tags(QuestMoveInTag));

        return true;
    }

    private static void MoveInIfDue(BattleLogicWorld world, AgentManager agents, bool isAtHome)
    {
        var tags = world._TagManager;

        if (tags == null || _settings == null || StateOf(world, isAtHome) is not { } state) return;

        var answer = MoveIn.Decide(_settings.Choice(Core.Settings.MoveInWhen), state);

        if (answer != MoveInAnswer.Now && answer != MoveInAnswer.Back) return;

        if (!PutAtHome(world, agents)) return;

        if (answer == MoveInAnswer.Now) tags.AddTags(Tags(MovedInTag));

        _log?.Write(answer == MoveInAnswer.Now ? "she moved in" : "she came back to the home");
    }

    /// <summary>Makes her at your feet.</summary>
    private static bool PutAtHome(BattleLogicWorld world, AgentManager agents)
    {
        var role = agents.GetLeadingRole();
        var at = role == null ? null : AgentTools.GetAgentComponent<TransformComponent>(role);

        if (at != null) return Make(world, agents, at.Position, at.Rotation) != null;

        _log?.WriteError("she should be here, but your character isn't in the world yet, so there is nowhere to put her");

        return false;
    }

    private static MoveInState? StateOf(BattleLogicWorld world, bool isAtHome) =>
        world._TagManager is { } tags
            ? new MoveInState(isAtHome, _run.IsCasualEndless, _run.EndlessOriginEnding, tags.HasTag(MovedInTag), tags.HasTag(MovedOutTag), HerId != 0,
                _settings?.IsOn(Core.Settings.UninstallPrep) == true, _run.IsKittenRun, QuestOf(tags))
            : null;

    private static QuestState? QuestOf(TagManager tags) =>
        Neighbor is { } neighbor
            ? new QuestState(tags.HasTag(neighbor.SettledTag), tags.HasTag(neighbor.BridgeTag), tags.HasTag(neighbor.DeadTag), tags.HasTag(SaidStayTag))
            : null;

    private static DynamicNpc? Make(BattleLogicWorld world, AgentManager agents, Vector3 position, Quaternion rotation)
    {
        var state = world._GameTimeManager?.WorldStateType ?? WorldStateType.PostDisaster;
        var her = agents.CreateDynamicNpc(HerRow.Id, ExploreSearchStateManager.GetCurrentMapId(), position, rotation, state);

        if (her == null)
        {
            _log?.WriteError($"the game made no NPC for row {HerRow.Id} (CreateDynamicNpc returned nothing), so she can't be here");

            return null;
        }

        HerId = her.InstanceId;

        return her;
    }

    private static void SwapModel()
    {
        var config = GameSingleton.Existing<ConfigManager>();
        var world = GameSingleton.Existing<BattleLogicWorld>();

        if (config == null || _settings == null) return;

        WriteRow(config);

        var agents = world?._AgentManager;

        if (world == null || agents == null || FindHer(agents) is not { } her) return;

        var at = AgentTools.GetAgentComponent<TransformComponent>(her);
        var stats = HerStats.Read(her);

        if (at == null) return;

        var position = at.Position;
        var rotation = at.Rotation;

        JobRunner.Cancel();
        JobRunner.StopNeed();
        TakeOut(world);

        if (Make(world, agents, position, rotation) is { } again) stats?.WriteTo(again);

        _log?.Write($"her model is now {_model?.Choice}");
    }

    internal static void TakeOut(BattleLogicWorld world)
    {
        var agents = world._AgentManager;

        if (agents == null || FindHer(agents) is not { } her) return;

        IsLeaving = true;

        try
        {
            world._ActionManager?.ClearAgentAction(her.InstanceId);
            agents.RemoveDynamicNpc(her.InstanceId);
        }
        finally
        {
            IsLeaving = false;
            HerId = 0;
        }
    }

    private static void WriteRow(ConfigManager config)
    {
        if (_settings == null) return;

        _model = ModelPick.Pick(_settings.Choice(Core.Settings.Model), _run.PlayerSelectId, _run.IsCasualEndless, _run.EndlessOriginEnding);

        var refused = HerRow.Write(config, _model, HerBrain.Decision);

        if (refused != null) _log?.WriteError($"her row: {refused}");
    }

    private static HerView? ReadHer()
    {
        var world = GameSingleton.Existing<BattleLogicWorld>();
        var config = GameSingleton.Existing<ConfigManager>();
        var agents = world?._AgentManager;

        if (world == null || config == null || agents == null || FindHer(agents) is not { } her) return null;

        var isChinese = GameLanguage.IsChinese();
        var stats = HerStats.Read(her);
        var job = JobRunner.Current;

        return new HerView(
            GameNames.Translate(config, HerRow.NameKey(config)) ?? "",
            _model?.Choice ?? ModelPick.Auto,
            Doing(world, config, her, isChinese),
            job?.Check.Where ?? "",
            stats?.Satiety ?? 0,
            stats?.Stamina ?? 0,
            stats?.Morale ?? 0) { IsHome = true };
    }

    /// <summary>The game's "doing" name for the action she is on, else her chore, else Free.</summary>
    private static string Doing(BattleLogicWorld world, ConfigManager config, DynamicNpc her, bool isChinese)
    {
        var action = world._ActionManager?.GetActionSource(her.InstanceId)?.CurrentAction;
        var actions = config._Config_Action_Dict;

        if (action != null && actions != null && actions.ContainsKey(action.ActionId) && GameNames.Translate(config, actions[action.ActionId]?.NameDoing) is { } doing) return doing;

        if (JobRunner.Current is { } job) return job.Check.What;

        return action == null ? HerTexts.Idle.Pick(isChinese) : HerTexts.Busy.Pick(isChinese);
    }

    /// <summary>The id an agent in the save has since the last load, null when it isn't on this map.</summary>
    internal static long? NewId(long savedId) => _newIds.TryGetValue(savedId, out var id) ? id : null;

    /// <summary>The marks in the save for benches she started.</summary>
    internal static IReadOnlyList<string> CraftTags()
    {
        var found = new List<string>();
        var tags = GameSingleton.Existing<BattleLogicWorld>()?._TagManager?.GetTagKeys();

        for (var i = 0; tags != null && i < tags.Count; i++)
        {
            if (tags[i] is { } tag && CraftMarks.IsMark(tag)) found.Add(tag);
        }

        return found;
    }

    internal static void AddTag(string tag) => GameSingleton.Existing<BattleLogicWorld>()?._TagManager?.AddTags(Tags(tag));

    internal static void RemoveTags(IEnumerable<string> tags)
    {
        var world = GameSingleton.Existing<BattleLogicWorld>();

        foreach (var tag in tags) world?._TagManager?.RemoveTags(Tags(tag));
    }

    internal static Il2CppStrings Tags(string tag)
    {
        var list = new Il2CppStrings();

        list.Add(tag);

        return list;
    }

    /// <summary>What the run's save says about the run, read when its map loads.</summary>
    private sealed record RunFacts(int PlayerSelectId, bool IsCasualEndless, int EndlessOriginEnding, bool IsKittenRun);
}

/// <summary>Her needs and health as the game holds them (AttributeComponent base values), to read and to put back.</summary>
internal sealed record HerStats(float SatietyValue, float StaminaValue, float MoraleValue, float HealthValue, float VitalityValue)
{
    public int Satiety => (int)Math.Round(SatietyValue);
    public int Stamina => (int)Math.Round(StaminaValue);
    public int Morale => (int)Math.Round(MoraleValue);

    public static HerStats? Read(BaseAgent her)
    {
        var attrs = AgentTools.GetAgentComponent<AttributeComponent>(her);

        if (attrs == null) return null;

        return new HerStats(
            attrs.GetBaseValue_Float(AttrName.Satiety),
            attrs.GetBaseValue_Float(AttrName.Stamina),
            attrs.GetBaseValue_Float(AttrName.Morale),
            attrs.GetBaseValue_Float(AttrName.Health),
            attrs.GetBaseValue_Float(AttrName.Vitality));
    }

    public void WriteTo(BaseAgent her)
    {
        var attrs = AgentTools.GetAgentComponent<AttributeComponent>(her);

        if (attrs == null) return;

        attrs.SetBaseValue_Float(AttrName.Satiety, SatietyValue);
        attrs.SetBaseValue_Float(AttrName.Stamina, StaminaValue);
        attrs.SetBaseValue_Float(AttrName.Morale, MoraleValue);
        attrs.SetBaseValue_Float(AttrName.Health, HealthValue);
        attrs.SetBaseValue_Float(AttrName.Vitality, VitalityValue);
    }
}
