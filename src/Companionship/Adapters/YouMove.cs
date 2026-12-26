using System;
using ExiledToolkit.Game;
using GameCore.HotUpdate.Battle.Logic;

namespace Companionship.Adapters;

/// <summary>
/// You picked Move on a piece of furniture. A postfix on InstallPlanManager.OnSetPendingMoveFurniture, which runs when
/// the piece goes into move mode, tells HerPastime, so she gets up from it then and not only once you set it down and
/// walk over to carry it (SharedBed's AddAction prefix). The target passes the Dobby rule.
/// </summary>
internal static class YouMove
{
    private static PatchKit? _hooks;

    /// <summary>You are moving this furniture, so she gives it up if she is on it (HerPastime.YouUse).</summary>
    public static Action<long>? YouUse { get; set; }

    public static void Apply(PatchKit hooks)
    {
        _hooks = hooks;

        hooks.Patch(typeof(YouMove), typeof(InstallPlanManager), "OnSetPendingMoveFurniture", postfix: nameof(AfterPendingMove),
            consequence: "she stays on a seat you pick up to move until you set it down");
    }

    private static void AfterPendingMove(long __0)
    {
        try
        {
            if (__0 > 0) YouUse?.Invoke(__0);
        }
        catch (Exception ex)
        {
            _hooks?.Fail("getting her off furniture you move", ex);
        }
    }
}
