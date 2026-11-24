using System;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;

namespace Companionship.Adapters;

/// <summary>
/// She can't be hurt and she can't die. Every change to a need or to health goes through the long
/// AttributeComponent.CostAttrValue (the short one only calls it), and a value below 0 is a loss, so a loss of Health
/// or Vitality on her is skipped. BaseAgent.TriggerDead is the backstop: she only goes when the mod takes her out.
/// Zombies never reach her anyway (they only attack furniture), so she works through every wave. Both targets pass
/// the Dobby rule.
/// </summary>
internal static class Danger
{
    private static readonly Type[] LongCost =
    {
        typeof(AttrName), typeof(float), typeof(long), typeof(EffectArgsType), typeof(bool), typeof(bool), typeof(VitalityChangeSourceType), typeof(int),
    };

    private static PatchKit? _hooks;

    public static void Apply(PatchKit hooks, ModLog log)
    {
        _hooks = hooks;

        hooks.Patch(typeof(Danger), typeof(AttributeComponent), nameof(AttributeComponent.CostAttrValue), LongCost, prefix: nameof(SkipHarm), consequence: "she can be hurt");
        hooks.Patch(typeof(Danger), typeof(BaseAgent), nameof(BaseAgent.TriggerDead), prefix: nameof(SkipDeath), consequence: "she can die");
    }

    private static bool SkipHarm(AttributeComponent __instance, AttrName __0, float __1)
    {
        try
        {
            var isHarm = __1 < 0 && (__0 == AttrName.Health || __0 == AttrName.Vitality);

            return !isHarm || GameCompanion.HerId == 0 || __instance.ownerInstanceId != GameCompanion.HerId;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("keeping her safe", ex);

            return true;
        }
    }

    private static bool SkipDeath(BaseAgent __instance)
    {
        try
        {
            return GameCompanion.IsLeaving || __instance.AgentConfigId != HerRow.Id;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("keeping her alive", ex);

            return true;
        }
    }
}
