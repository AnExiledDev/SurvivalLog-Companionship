using System;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using GameCore.HotUpdate.Battle.Logic;

namespace Companionship.Adapters;

/// <summary>
/// A click on her. CameraManager.OnSelectModel raycasts the click, finds the agent the collider belongs to and sends
/// its id as Show.SelectModel. AgentManager.SelectModel handles that and calls the agent's own OnSelectModel, which
/// for a DynamicNpc only opens the robot panel. So a postfix on AgentManager.SelectModel with her id is her click.
/// The hover hotkey (HotKeyManager.TryOpenHoveredFurnitureMenu) sends the same message. The target passes the Dobby rule.
/// </summary>
internal static class HerClick
{
    /// <summary>The method is private in the game, so it is named here instead of with nameof.</summary>
    private const string SelectModel = "SelectModel";

    private static PatchKit? _hooks;

    /// <summary>The player clicked her.</summary>
    public static event Action? Clicked;

    public static void Apply(PatchKit hooks, ModLog log)
    {
        _hooks = hooks;

        hooks.Patch(typeof(HerClick), typeof(AgentManager), SelectModel, postfix: nameof(AfterSelect), consequence: "clicking her does nothing");
    }

    private static void AfterSelect(AgentManager __instance, long __0)
    {
        try
        {
            if (!GameCompanion.IsHer(__instance, __0)) return;

            Clicked?.Invoke();
        }
        catch (Exception ex)
        {
            _hooks?.Fail("opening her card", ex);
        }
    }
}
