using System;
using System.Collections.Generic;
using System.Linq;
using Companionship.Core;
using ExiledToolkit;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using GameCore.HotUpdate.ReduxUI;
using Il2CppInts = Il2CppSystem.Collections.Generic.List<int>;
using Il2CppStrings = Il2CppSystem.Collections.Generic.List<string>;

namespace Companionship.Adapters;

/// <summary>
/// The move in question, in the game's event window. It opens at the next full hour at home once the second part of
/// the neighbor's story is done, or from the button on the Her tab. The window only needs a Config_Event row to show, so
/// the question never enters the game's event list or the save; the answer comes back through OnChoiceSelected. After a
/// yes, a mark in the save closes the gates of the bridge and of the neighbor's small visits, and stops their gifts and texts.
/// </summary>
internal static class NeighborOffer
{
    private const string ModGuid = "com.dev.survivallog.companionship";
    private const string NoQuestion = "the move in question doesn't open on its own, use the button on the Her tab";
    private const string StillWrites = "after moving in, the neighbor may still send gifts or texts from across the street";

    private static readonly HashSet<IntPtr> _ours = new();

    private static PatchKit? _hooks;
    private static ModLog? _log;

    public static void Apply(PatchKit hooks, ModLog log)
    {
        _hooks = hooks;
        _log = log;

        hooks.Patch(typeof(NeighborOffer), typeof(DynamicEventManager), nameof(DynamicEventManager.OnChoiceSelected), prefix: nameof(TakeAnswer),
            consequence: "the buttons in the move in question do nothing");
        hooks.Patch(typeof(NeighborOffer), typeof(NeighborRescueManager), nameof(NeighborRescueManager.OnHourUpdate), postfix: nameof(EachHour), consequence: NoQuestion);
        hooks.Patch(typeof(NeighborOffer), typeof(GirlCompanionManager), nameof(GirlCompanionManager.OnHourUpdate), postfix: nameof(EachHour), consequence: NoQuestion);
        hooks.Patch(typeof(NeighborOffer), typeof(NeighborRescueManager), nameof(NeighborRescueManager.TryProactiveGift), prefix: nameof(MayWrite), consequence: StillWrites);
        hooks.Patch(typeof(NeighborOffer), typeof(NeighborRescueManager), nameof(NeighborRescueManager.TryCompanionDailySms), prefix: nameof(MayWrite), consequence: StillWrites);
        hooks.Patch(typeof(NeighborOffer), typeof(GirlCompanionManager), nameof(GirlCompanionManager.TryProactiveGift), prefix: nameof(MayWrite), consequence: StillWrites);
        hooks.Patch(typeof(NeighborOffer), typeof(GirlCompanionManager), nameof(GirlCompanionManager.TryCompanionDailySms), prefix: nameof(MayWrite), consequence: StillWrites);
    }

    /// <summary>Adds the question's rows and puts our mark on the story's gates, before a run starts.</summary>
    public static void WriteRows(ConfigManager config)
    {
        foreach (var neighbor in NeighborQuest.All)
        {
            if (WriteQuestion(config, neighbor) is { } problem) _log?.WriteError($"the move in question can't be asked: {problem}");

            CloseAfterMoveIn(config, neighbor);
        }
    }

    /// <summary>Whether the Her tab shows its button.</summary>
    public static bool CanAsk() => Answer() is MoveInAnswer.Ask or MoveInAnswer.SaidStay;

    /// <summary>Opens the question. False when it can't be asked now or another event is on screen.</summary>
    public static bool Ask()
    {
        try
        {
            return CanAsk() && Open();
        }
        catch (Exception ex)
        {
            _hooks?.Fail("opening the move in question", ex);

            return false;
        }
    }

    private static MoveInAnswer? Answer() =>
        GameCompanion.IsHomeLoaded && GameCompanion.Settings is { } settings && GameCompanion.RunState() is { } run
            ? MoveIn.Decide(settings.Choice(Settings.MoveInWhen), run)
            : null;

    private static bool Open()
    {
        var config = GameSingleton.Existing<ConfigManager>();
        var events = GameSingleton.Existing<BattleLogicWorld>()?._DynamicEventManager;

        if (config == null || events == null || GameCompanion.Neighbor is not { } neighbor) return false;

        if (events._IsChoiceUIShowing_k__BackingField || events._choicePanelOpen || events._UIEventQueue_k__BackingField is { Count: > 0 }) return false;

        if (config._Config_Event_Dict is not { } rows || !rows.ContainsKey(neighbor.EventId) || !_ours.Contains(rows[neighbor.EventId].Pointer)) return false;

        if (GameText.Of(config) is not { } text) return false;

        // Written each time it opens, so it's in the language the game has now.
        WriteTexts(text, neighbor);

        // The same two steps the game takes for its own choices, with the mark it sets after them.
        Ac_EventChoice_OpenUI.SendAction(neighbor.EventId, null, (DynamicEventType)1, DynamicEventChoseMode.Default, 1f, 1f, 1f, 1f, false);
        Ac_CoreUI1_SetEventChoseActive.SendAction(true);
        events._IsChoiceUIShowing_k__BackingField = true;

        return true;
    }

    private static string? WriteQuestion(ConfigManager config, Neighbor neighbor)
    {
        var table = config._Config_Event_Dict;

        if (table == null || !table.ContainsKey(neighbor.CopyFrom) || table[neighbor.CopyFrom] is not { } stock) return $"Config_Event has no row {neighbor.CopyFrom} to copy";

        if (table.ContainsKey(neighbor.EventId) && table[neighbor.EventId] is { } existing && !_ours.Contains(existing.Pointer)) return $"Config_Event row {neighbor.EventId} is already taken by something else";

        var names = new Il2CppStrings();
        var ids = new Il2CppInts();

        foreach (var choice in new[] { OfferChoice.MoveIn, OfferChoice.Stay })
        {
            names.Add(ChoiceKey(neighbor, choice));
            ids.Add(NeighborQuest.ChoiceId(neighbor, choice));
        }

        var row = new Config_Event();

        HerRow.CopyAll(stock, row);
        row._ID_k__BackingField = neighbor.EventId;
        row._Name_k__BackingField = NameKey(neighbor);
        row._EventDes_k__BackingField = QuestionKey(neighbor);
        row._EventDesTaskEnd_k__BackingField = QuestionKey(neighbor);
        row._StartThink_k__BackingField = "";
        row._ChoseName_k__BackingField = names;
        row._ChoseID_k__BackingField = ids;
        row._Default_k__BackingField = NeighborQuest.ChoiceId(neighbor, OfferChoice.Stay);
        row._Countdown_k__BackingField = 0;

        table[neighbor.EventId] = row;
        _ours.Add(row.Pointer);
        Claims.AddedRows(ModGuid, nameof(Config_Event), new[] { neighbor.EventId });

        return null;
    }

    private static void WriteTexts(GameText text, Neighbor neighbor)
    {
        text.Write(NameKey(neighbor), neighbor.Title);
        text.Write(QuestionKey(neighbor), neighbor.Question);
        text.Write(ChoiceKey(neighbor, OfferChoice.MoveIn), OfferTexts.MoveIn);
        text.Write(ChoiceKey(neighbor, OfferChoice.Stay), OfferTexts.Stay);
    }

    private static string NameKey(Neighbor neighbor) => $"Event_Name_{neighbor.EventId}";

    private static string QuestionKey(Neighbor neighbor) => $"Event_EventDes_{neighbor.EventId}";

    private static string ChoiceKey(Neighbor neighbor, OfferChoice choice) => $"Event_ChoseName_{NeighborQuest.ChoiceId(neighbor, choice)}";

    /// <summary>The game reads EventNoTag each time it checks a gate, so the mark works the moment it is set. The list is replaced, never edited, since rows can share one.</summary>
    private static void CloseAfterMoveIn(ConfigManager config, Neighbor neighbor)
    {
        if (config._Config_ConditionSet_Dict is not { } gates) return;

        foreach (var id in neighbor.VisitGates.Append(neighbor.BridgeGate))
        {
            if (!gates.ContainsKey(id) || gates[id] is not { } gate)
            {
                _log?.WriteError($"Config_ConditionSet has no row {id}, so part of the neighbor's story goes on after they move in");

                continue;
            }

            var blockers = new Il2CppStrings();

            if (gate._EventNoTag_k__BackingField is { } stock)
            {
                if (stock.Contains(GameCompanion.QuestMoveInTag)) continue;

                foreach (var tag in stock) blockers.Add(tag);
            }

            blockers.Add(GameCompanion.QuestMoveInTag);
            gate._EventNoTag_k__BackingField = blockers;
        }
    }

    private static void EachHour()
    {
        try
        {
            if (Answer() == MoveInAnswer.Ask && Open()) _log?.Write("asked whether the neighbor can move in");
        }
        catch (Exception ex)
        {
            _hooks?.Fail("asking whether the neighbor can move in", ex);
        }
    }

    /// <summary>Takes the answer to our question. The game has no such event running, so its own code is skipped. The window closes itself after this.</summary>
    private static bool TakeAnswer(DynamicEventManager __instance, int __0, int __1)
    {
        if (NeighborQuest.Answer(__0, __1) is not { } choice) return true;

        try
        {
            __instance._IsChoiceUIShowing_k__BackingField = false;

            // The run could have changed under the open window, so it's checked again.
            if (!CanAsk())
            {
                _log?.Write("the neighbor can't move in any more, so the answer changes nothing");
            }
            else if (choice == OfferChoice.Stay)
            {
                GameCompanion.AddTag(GameCompanion.SaidStayTag);
                _log?.Write("the neighbor stays next door");
            }
            else if (GameCompanion.MoveInFromQuest())
            {
                _log?.Write("the neighbor moved in, and their storyline ends here");
            }
        }
        catch (Exception ex)
        {
            _hooks?.Fail("taking the answer to the move in question", ex);
        }

        return false;
    }

    /// <summary>Once they live here, nobody writes or sends gifts from across the street.</summary>
    private static bool MayWrite()
    {
        try
        {
            return GameSingleton.Existing<BattleLogicWorld>()?._TagManager?.HasTag(GameCompanion.QuestMoveInTag) != true;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("checking whether the neighbor moved in", ex);

            return true;
        }
    }
}
