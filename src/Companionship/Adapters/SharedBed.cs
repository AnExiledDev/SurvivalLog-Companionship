using System;
using Companionship.Core;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using Quaternion = UnityEngine.Quaternion;
using Vector3 = UnityEngine.Vector3;

namespace Companionship.Adapters;

/// <summary>
/// Two people in a double bed. Every bed has one sleeping spot, so without this you and she would lie in the same
/// place (game/world-and-agents.md). With ShareBed on she lies on one side of it (Sleep) and this moves you to the
/// other: a prefix on ActionCacheComponent.AddAction, where every click of yours queues its actions with the spot
/// to stand on, shifts the spot when the action is on a double bed. AddAction passes the Dobby rule.
/// </summary>
internal static class SharedBed
{
    /// <summary>The double beds, furniture 80072 and 371.</summary>
    private static readonly int[] DoubleBeds = { 80072, 371 };

    /// <summary>How far each sleeper lies from the middle, in metres.</summary>
    private const float HalfWidth = 0.4f;

    private static PatchKit? _hooks;

    public static void Apply(PatchKit hooks, ModLog log)
    {
        _hooks = hooks;

        hooks.Patch(typeof(SharedBed), typeof(ActionCacheComponent), nameof(ActionCacheComponent.AddAction), prefix: nameof(BeforeAddAction),
            consequence: "you and she lie in the same spot of a double bed");
    }

    public static bool IsDouble(int furnitureConfigId) => Array.IndexOf(DoubleBeds, furnitureConfigId) >= 0;

    /// <summary>Her side of a bed whose sleeper faces this way. Yours is the opposite.</summary>
    public static Vector3 Side(Quaternion rotation) => rotation * Vector3.right * HalfWidth;

    private static void BeforeAddAction(ActionCacheComponent __instance, long __1, ref Vector3 __2, Quaternion __3)
    {
        try
        {
            if (GameCompanion.HerId == 0 || GameCompanion.Settings?.IsOn(Settings.SleepShareBed) != true || __1 <= 0) return;

            var agents = GameSingleton.Existing<BattleLogicWorld>()?._AgentManager;
            var you = agents?.GetLeadingRole();

            if (agents == null || you == null || __instance.ownerInstanceId != you.InstanceId) return;

            if (agents.GetAgent(__1) is not { } target || !IsDouble(target.AgentConfigId)) return;

            if (IsHerInAnotherDoubleBed(agents, __1)) return;

            __2 -= Side(__3);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("moving you to your side of the bed", ex);
        }
    }

    /// <summary>She is in the other double bed, so you have this one to yourself and lie in the middle.</summary>
    private static bool IsHerInAnotherDoubleBed(AgentManager agents, long yourBedId)
    {
        var hers = GameSingleton.Existing<BattleLogicWorld>()?._ActionManager?.GetActionSource(GameCompanion.HerId)?.CurrentAction?.TargetId ?? 0;

        return hers > 0 && hers != yourBedId && agents.GetAgent(hers) is { } target && IsDouble(target.AgentConfigId);
    }
}
