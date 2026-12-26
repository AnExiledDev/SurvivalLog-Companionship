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
/// to stand on, shifts the spot when the action is on a double bed. When you go to sleep in a bed she can't share with
/// you, the same prefix gets her out of it. AddAction passes the Dobby rule.
/// </summary>
internal static class SharedBed
{
    /// <summary>
    /// The double beds: furniture 80072, 371 and 9076, the Wooden Bed 20001, which uses a double bed model, and the
    /// three beds Beds Expanded adds as copies of it (970001 to 970003). An id with no bed in the game does nothing.
    /// </summary>
    private static readonly int[] DoubleBeds = { 80072, 371, 9076, 20001, 970001, 970002, 970003 };

    /// <summary>How far each sleeper lies from the middle, in metres.</summary>
    private const float HalfWidth = 0.4f;

    private static PatchKit? _hooks;

    /// <summary>Gets her out of the bed with this id (Sleep.LeaveBed).</summary>
    public static Action<long>? YouTakeBed { get; set; }

    /// <summary>You queued an action on this furniture, so she gives it up if she is resting on it (HerPastime.YouUse).</summary>
    public static Action<long>? YouUse { get; set; }

    public static void Apply(PatchKit hooks, ModLog log)
    {
        _hooks = hooks;

        hooks.Patch(typeof(SharedBed), typeof(ActionCacheComponent), nameof(ActionCacheComponent.AddAction), prefix: nameof(BeforeAddAction),
            consequence: "you and she lie in the same spot of a double bed");
    }

    public static bool IsDouble(int furnitureConfigId) => Array.IndexOf(DoubleBeds, furnitureConfigId) >= 0;

    /// <summary>Her side of a bed whose sleeper faces this way. Yours is the opposite.</summary>
    public static Vector3 Side(Quaternion rotation) => rotation * Vector3.right * HalfWidth;

    private static void BeforeAddAction(ActionCacheComponent __instance, int __0, long __1, ref Vector3 __2, Quaternion __3)
    {
        try
        {
            if (GameCompanion.HerId == 0 || GameCompanion.Settings is not { } settings || __1 <= 0) return;

            var agents = GameSingleton.Existing<BattleLogicWorld>()?._AgentManager;
            var you = agents?.GetLeadingRole();

            if (agents == null || you == null || __instance.ownerInstanceId != you.InstanceId) return;

            if (agents.GetAgent(__1) is not { } target) return;

            YouUse?.Invoke(__1);

            if (!IsDouble(target.AgentConfigId) || !settings.IsOn(Settings.SleepShareBed))
            {
                if (Sleep.IsSleepAction(__0)) YouTakeBed?.Invoke(__1);

                return;
            }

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
