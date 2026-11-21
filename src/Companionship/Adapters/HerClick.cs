using System;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using GameCore.HotUpdate.Battle.Logic;

namespace Companionship.Adapters;

/// <summary>
/// A click on her. The game's click on any model with a collider (AgentModel.OnInit adds it to the ColliderMapManager)
/// goes through AgentModelManager.OnSelectFurnitureShow to BattleLogicWorld.OnRequestFurnitureSelectData with the
/// clicked agent's logic id, and that method only acts on furniture. So a postfix there with her id is her click.
/// The target passes the Dobby rule.
/// </summary>
internal static class HerClick
{
    /// <summary>The method is private in the game, so it is named here instead of with nameof.</summary>
    private const string SelectData = "OnRequestFurnitureSelectData";

    private static PatchKit? _hooks;

    /// <summary>The player clicked her.</summary>
    public static event Action? Clicked;

    public static void Apply(PatchKit hooks, ModLog log)
    {
        _hooks = hooks;

        hooks.Patch(typeof(HerClick), typeof(BattleLogicWorld), SelectData, postfix: nameof(AfterSelect), consequence: "clicking her does nothing");
    }

    private static void AfterSelect(long __1)
    {
        try
        {
            if (GameCompanion.HerId == 0 || __1 != GameCompanion.HerId) return;

            Clicked?.Invoke();
        }
        catch (Exception ex)
        {
            _hooks?.Fail("opening her card", ex);
        }
    }
}
