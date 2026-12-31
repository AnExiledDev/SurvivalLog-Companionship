using System;
using Companionship.Core;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using GameCore.HotUpdate.Battle.Show;
using GameObject = UnityEngine.GameObject;
using Quaternion = UnityEngine.Quaternion;
using Transform = UnityEngine.Transform;
using Vector3 = UnityEngine.Vector3;

namespace Companionship.Adapters;

/// <summary>
/// Two people in a double bed. Every bed has one sleeping spot, so without this you and she would lie in the same
/// place (game/world-and-agents.md). With ShareBed on, two hooks keep you apart:
/// - AS_StartSleepFix.Run, which runs once as a sleeper's model starts to lie down, gives each of you your own point to
///   lie on beside the bed's SleepPoint. The game lines the model up with that point, wherever the person stood.
/// - ActionCacheComponent.AddAction, where every click of yours queues its actions with the spot to stand on, keeps you
///   from standing in her at the bedside. When you go to sleep in a bed she can't share with you, it gets her out of it.
/// Both pass the Dobby rule.
/// </summary>
internal static class SharedBed
{
    /// <summary>
    /// The double beds: furniture 80072, 371 and 9076, the Wooden Bed 20001, which uses a double bed model, and the
    /// three beds Beds Expanded adds as copies of it (970001 to 970003). An id with no bed in the game does nothing.
    /// </summary>
    private static readonly int[] DoubleBeds = { 80072, 371, 9076, 20001, 970001, 970002, 970003 };

    /// <summary>How far each of you stands from the spot at the bedside, in metres.</summary>
    private const float StandApart = 0.4f;

    /// <summary>The child of a bed's model that the game lines a sleeper up with.</summary>
    private const string SleepPoint = "SleepPoint";

    private const string OurPoint = "Companionship.SleepPoint";

    private static PatchKit? _hooks;

    /// <summary>Gets her out of the bed with this id (Sleep.LeaveBed).</summary>
    public static Action<long>? YouTakeBed { get; set; }

    /// <summary>You queued an action on this furniture, so she gives it up if she is resting on it (HerPastime.YouUse).</summary>
    public static Action<long>? YouUse { get; set; }

    public static void Apply(PatchKit hooks, ModLog log)
    {
        _hooks = hooks;

        hooks.Patch(typeof(SharedBed), typeof(ActionCacheComponent), nameof(ActionCacheComponent.AddAction), prefix: nameof(BeforeAddAction),
            consequence: "you and she stand in the same spot beside a double bed");
        hooks.Patch(typeof(SharedBed), typeof(AS_StartSleepFix), nameof(AS_StartSleepFix.Run), prefix: nameof(BeforeLyingDown),
            consequence: "you and she lie in the same spot of a double bed");
    }

    public static bool IsDouble(int furnitureConfigId) => Array.IndexOf(DoubleBeds, furnitureConfigId) >= 0;

    /// <summary>Where she stands at the bedside, from the bed's own spot. You stand on the opposite side of it.</summary>
    public static Vector3 Side(Quaternion rotation) => rotation * Vector3.right * StandApart;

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

    /// <summary>
    /// The sleep's LieDownPhaseArgs keeps the point to line up with once it has looked it up, so putting ours in first
    /// is enough for the whole sleep. The args hold model ids, which the models turn into the ids the rest of the mod uses.
    /// </summary>
    private static void BeforeLyingDown(ShowBtArgs __0)
    {
        try
        {
            var her = GameCompanion.HerId;

            if (her == 0 || GameCompanion.Settings is not { } settings || !settings.IsOn(Settings.SleepShareBed)) return;

            var models = GameSingleton.Existing<BattleShowWorld>()?._AgentModelManager;

            if (models?.GetAgentModel(__0.TargetId) is not { } bed || !IsDouble(bed.configId)) return;

            if (models.GetAgentModel(__0.OwnerId) is not { } sleeper) return;

            var agents = GameSingleton.Existing<BattleLogicWorld>()?._AgentManager;

            if (agents?.GetLeadingRole() is not { } you) return;

            var across = BedSides.Across(sleeper.logicInstanceId, you.InstanceId, her, !IsHerInAnotherDoubleBed(agents, bed.logicInstanceId));

            if (across == 0f || bed.Obj == null) return;

            var middle = bed.Obj.transform.Find(SleepPoint);

            if (middle == null) throw new InvalidOperationException($"bed {bed.configId} has no {SleepPoint}");

            var phase = ShowBtArgsExtension.AddorGetComponent<LieDownPhaseArgs>(__0);

            phase.AlignPoint = PointBeside(middle, across);
            phase.AlignPointResolved = true;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("laying you and her on your own sides of the bed", ex);
        }
    }

    /// <summary>Our point this far across from the middle of the bed. Each bed's model keeps one for each side.</summary>
    private static Transform PointBeside(Transform middle, float across)
    {
        var name = OurPoint + (across > 0f ? ".Hers" : ".Yours");
        var point = middle.Find(name);

        if (point == null)
        {
            point = new GameObject(name).transform;
            point.SetParent(middle, false);
        }

        point.localPosition = new Vector3(across, 0f, 0f);

        return point;
    }

    /// <summary>She is in the other double bed, so you have this one to yourself and lie in the middle.</summary>
    private static bool IsHerInAnotherDoubleBed(AgentManager agents, long yourBedId)
    {
        var hers = GameSingleton.Existing<BattleLogicWorld>()?._ActionManager?.GetActionSource(GameCompanion.HerId)?.CurrentAction?.TargetId ?? 0;

        return hers > 0 && hers != yourBedId && agents.GetAgent(hers) is { } target && IsDouble(target.AgentConfigId);
    }
}
