using System;
using System.Collections.Generic;
using Companionship.Core;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using Il2CppCounts = Il2CppSystem.Collections.Generic.Dictionary<int, int>;

namespace Companionship.Adapters.Jobs;

/// <summary>
/// Tidy Magazines, button 217 on a magazine pile (action 117, once a day). The pattern every job copies: Check asks
/// the game's button code whether the button shows and can be pressed, Plan names the pile and the button, and
/// Finish reports. The game gives the button's reward itself when her action ends, so nothing here moves items.
/// </summary>
internal sealed class TidyMagazines : IChoreJob
{
    private const int Button = 217;

    public int ActionId => Button;

    public IReadOnlyList<JobCheck> Check(ISettings settings)
    {
        var checks = new List<JobCheck>();
        var world = GameSingleton.Existing<BattleLogicWorld>();
        var config = GameSingleton.Existing<ConfigManager>();
        var agents = world?._AgentManager;
        var furnitures = agents?.GetAllFurnitures();

        if (world == null || config == null || agents == null || furnitures == null) return checks;

        var isChinese = GameLanguage.IsChinese();
        var chapter = world._GameTimeManager?.WorldStateType ?? WorldStateType.PostDisaster;
        var now = world._GameTimeManager?.GetTotalSeconds() ?? 0;
        var what = GameNames.Translate(config, config.Get_Config_FurnitureFunc(Button)?.BtnName) ?? "";

        for (var i = 0; i < furnitures.Count; i++)
        {
            if (furnitures[i] is not { } pile || !IsHomePile(pile, agents, config)) continue;

            if (CheckPile(pile, config, chapter, now, what, isChinese) is { } check) checks.Add(check);
        }

        return checks;
    }

    public JobPlan? Plan(JobCheck check, ISettings settings)
    {
        var agents = GameSingleton.Existing<BattleLogicWorld>()?._AgentManager;
        var config = GameSingleton.Existing<ConfigManager>();

        if (agents == null || config == null || !TryPileId(check.Key, out var pileId)) return null;

        // GetAgent's wrapper is a BaseAgent, so a C# type test never sees a Furniture; the cast has to go through IL2CPP.
        if (agents.GetAgent(pileId)?.TryCast<Furniture>() is not { } pile || !IsHomePile(pile, agents, config)) return null;

        return new JobPlan(pileId, Button);
    }

    public JobOutcome Finish(JobCheck check, bool ranToEnd, ISettings settings) =>
        new(ranToEnd, Array.Empty<WentEntry>(), ranToEnd ? "" : HerTexts.Interrupted.Pick(GameLanguage.IsChinese()));

    /// <summary>The start of one pile's Key, which ends with the pile's furniture id.</summary>
    private const string KeyStart = "217:pile:";

    private static string KeyFor(long pileId) => KeyStart + pileId;

    private static bool TryPileId(string key, out long pileId)
    {
        pileId = 0;

        return key.StartsWith(KeyStart, StringComparison.Ordinal) && long.TryParse(key.Substring(KeyStart.Length), out pileId);
    }

    /// <summary>A pile that is out, in the home, and has the button.</summary>
    private static bool IsHomePile(Furniture pile, AgentManager agents, ConfigManager config)
    {
        if (!pile.IsShow || pile.IsDead || !agents.IsHomeMap(pile.MapConfigId)) return false;

        return config.Get_Config_Furniture(pile.AgentConfigId)?.FurnitureFunc is { } buttons && buttons.Contains(Button);
    }

    /// <summary>
    /// The pile's button the way the game's menu builds it (Furniture.BuildBtnDataList): hidden buttons are
    /// skipped, and a locked one waits with the game's reason. The stamina check is the player's, so it is skipped.
    /// </summary>
    private static JobCheck? CheckPile(Furniture pile, ConfigManager config, WorldStateType chapter, int now, string what, bool isChinese)
    {
        if (!pile.IsFurnitureFuncVisible(Button, chapter)) return null;

        var used = AgentTools.GetAgentComponent<FurnitureFuncCDComponent>(pile);
        var cooldowns = used?.GetCDDict() ?? new Il2CppCounts();
        var daily = used?.GetDailyUsageDict() ?? new Il2CppCounts();
        var button = pile.BuildSingleBtnData(0, Button, cooldowns, daily, now, true);

        if (button == null || !button.IsVisible) return null;

        var where = GameNames.Translate(config, config.Get_Config_Furniture(pile.AgentConfigId)?.Name) ?? "";
        var key = KeyFor(pile.InstanceId);

        if (!button.IsLocked) return new JobCheck(Button, key, JobState.Due, what, where, HerTexts.MagazinesMessy.Pick(isChinese));

        var why = string.IsNullOrWhiteSpace(button.LockTipText) ? HerTexts.MagazinesNotYet.Pick(isChinese) : button.LockTipText;

        return new JobCheck(Button, key, JobState.Waiting, what, where, why);
    }
}
