using System;
using System.Linq;
using Companionship.Core;
using ExiledToolkit;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using UnityEngine;
using DynamicNpc = GameCore.HotUpdate.Battle.Logic.DynamicNpc;

namespace Companionship.Adapters;

/// <summary>
/// [Uninstall] UninstallPrep. It runs when the setting turns on and when a home map loads while it is on. Her chore
/// stops, her bag goes into storage, she is taken out of the house, and her move-in mark, the marks on her benches and
/// her saved entries are removed from the save.
///
/// What the game keeps of her: AgentManager.SaveGame rebuilds the current chapter's ChapterAgentMap list from the
/// agents in the world, so once she is out the next save drops her there. Her bag is saved inside her AgentSave, so
/// it is emptied first. Her entries in other chapters' lists are removed here. Nothing else in the save holds her id:
/// tool tables hold furniture ids, and the bench buttons Craft and the farm jobs add are only config rows (a bench's
/// saved cooldowns are read back only for buttons its own config lists). Her brain's decision name lives only on her
/// row. The tags are strings the game keeps as they are, and no game code reads ours.
///
/// While it is on she stays out: the move-in check answers Uninstalling. When it goes off at home, the move-in check
/// runs again, and since her move-in mark is gone, [MoveIn] When decides. With the question's marks gone too, the game
/// goes on with the neighbor's story if it is still open.
/// </summary>
internal sealed class UninstallPrep
{
    private readonly ModLog _log;
    private readonly SettingsBinding _settings;
    private readonly TaggedStorage _storage;
    private readonly CompanionWork _work;
    private readonly WentLogOnDisk _disk;

    private UninstallPrep(ModLog log, SettingsBinding settings, TaggedStorage storage, CompanionWork work, WentLogOnDisk disk)
    {
        _log = log;
        _settings = settings;
        _storage = storage;
        _work = work;
        _disk = disk;
    }

    /// <summary>Call after CompanionWork.Hook, so a home load has read Where things went from disk before the sweep adds to it.</summary>
    public static void Apply(ModLog log, SettingsBinding settings, TaggedStorage storage, CompanionWork work, WentLogOnDisk disk)
    {
        var prep = new UninstallPrep(log, settings, storage, work, disk);

        GameCompanion.HomeLoaded += prep.OnHomeLoaded;
        settings.Changed += prep.OnSettingChanged;
    }

    private bool IsOn => _settings.IsOn(Settings.UninstallPrep);

    private void OnHomeLoaded() => Run(Uninstall.OnHomeLoaded(IsOn));

    private void OnSettingChanged(Setting setting)
    {
        if (setting != Settings.UninstallPrep) return;

        Run(Uninstall.OnSettingChanged(IsOn, GameCompanion.IsHomeLoaded));
    }

    private void Run(UninstallStep step)
    {
        switch (step)
        {
            case UninstallStep.Sweep:
                Sweep();
                break;
            case UninstallStep.WaitForHome:
                _log.Write("uninstall prep is on: she leaves when you're next home");
                break;
            case UninstallStep.MoveInCheck:
                GameCompanion.MoveInNow();
                _work.Refresh();
                HerBrain.ThinkSoon();
                break;
        }
    }

    private void Sweep()
    {
        var world = GameSingleton.Existing<BattleLogicWorld>();
        var agents = world?._AgentManager;

        if (world == null || agents == null) return;

        var her = Try("finding her", () => GameCompanion.FindHer(agents), null);

        if (her != null)
        {
            Try("stopping her chore", JobRunner.Cancel);
            Try("stopping her meal or sleep", JobRunner.StopNeed);

            var bag = Try("emptying her bag", () => EmptyBag(world, her), null);

            if (bag != null) LogBag(bag);

            Try("taking her out", () => GameCompanion.TakeOut(world));
        }

        var hadMark = Try("removing her move-in mark", () => ForgetMoveIn(world), false);
        Try("removing the marks from the neighbor's question", () => GameCompanion.RemoveTags(new[] { GameCompanion.QuestMoveInTag, GameCompanion.SaidStayTag }));
        Try("removing the marks on her benches", () => GameCompanion.RemoveTags(GameCompanion.CraftTags()));

        var saved = Try("removing her from the save", RemoveFromSave, 0);

        _log.Write($"uninstall prep: she {(her != null ? "left the house" : "was not in the house")}, move-in mark {(hadMark ? "removed" : "not there")}, {saved} saved entries removed. Save the game, then remove Companionship.dll.");
        _work.Refresh();
        Try("saving Where things went", () => _disk.Save(_work.Went, _work.Last));
    }

    private BagEmptied? EmptyBag(BattleLogicWorld world, DynamicNpc her)
    {
        if (world._ItemManager is not { } items) return null;

        var at = AgentTools.GetAgentComponent<TransformComponent>(her);
        var places = new BagPlaces(this, world, items, her.InstanceId, at?.Position ?? Vector3.zero, ExploreSearchStateManager.GetCurrentMapId());
        var stacks = GameFarm.AllStacks(items, her.InstanceId).Select(stack => new BagStack(stack.InstanceId, stack.ItemCount)).ToList();

        return Uninstall.EmptyBag(stacks, places);
    }

    private void LogBag(BagEmptied bag)
    {
        var line = $"uninstall prep: {bag.Tagged} items from her bag went to tagged storage or a shopping bag, {bag.OtherStorage} to other storage, {bag.Floor} to the floor";

        if (bag.Left > 0) _log.WriteError($"{line}, and {bag.Left} could not be moved and leave with her");
        else _log.Write(line);
    }

    private static bool ForgetMoveIn(BattleLogicWorld world)
    {
        if (world._TagManager is not { } tags || !tags.HasTag(GameCompanion.MovedInTag)) return false;

        tags.RemoveTags(GameCompanion.Tags(GameCompanion.MovedInTag));

        return true;
    }

    /// <summary>Her entries in every chapter's saved agent list. The current chapter's list is rebuilt at the next save anyway.</summary>
    private int RemoveFromSave()
    {
        var chapters = GameSingleton.Existing<GameSaveManager>()?._gameSave_k__BackingField?._CurSave_k__BackingField?._ChapterAgentMap_k__BackingField;
        var removed = 0;

        if (chapters == null) return 0;

        foreach (var list in chapters.Values)
        {
            if (list == null) continue;

            for (var i = list.Count - 1; i >= 0; i--)
            {
                if (list[i] is not { } agent || !Uninstall.IsHers((int)agent._InstanceIdType_k__BackingField, agent._AgentConfigId_k__BackingField, HerRow.Id)) continue;

                list.RemoveAt(i);
                removed++;
            }
        }

        return removed;
    }

    private void Went(WentEntry entry)
    {
        var clock = GameTime.Read() ?? (0, 0);

        _work.Went.Add(entry with { Day = clock.Day, Time = GameClock.Time(clock.Now) });
    }

    private T Try<T>(string what, Func<T> read, T fallback)
    {
        try
        {
            return read();
        }
        catch (Exception ex)
        {
            _log.WriteError($"uninstall prep: {what} failed: {ex}");

            return fallback;
        }
    }

    private void Try(string what, Action act) => Try(what, () => { act(); return true; }, false);

    /// <summary>The game side of each place her bag can go. Every move is noted in Where things went.</summary>
    private sealed class BagPlaces : IBagPlaces
    {
        private readonly UninstallPrep _prep;
        private readonly BattleLogicWorld _world;
        private readonly ItemManager _items;
        private readonly long _herId;
        private readonly Vector3 _at;
        private readonly int _map;

        public BagPlaces(UninstallPrep prep, BattleLogicWorld world, ItemManager items, long herId, Vector3 at, int map)
        {
            _prep = prep;
            _world = world;
            _items = items;
            _herId = herId;
            _at = at;
            _map = map;
        }

        public int ToTagged(BagStack stack) => _prep.Try("putting her bag in tagged storage", () =>
        {
            var itemId = ItemId(stack);
            var before = Left(stack);
            var (went, _) = GameFarm.Store(_prep._storage, stack.Id, itemId, _herId, _prep._settings);

            foreach (var entry in went) _prep.Went(entry);

            return before - Left(stack);
        }, 0);

        public int ToAnyStorage(BagStack stack, int count) => _prep.Try("putting her bag in any storage", () =>
        {
            var itemId = ItemId(stack);
            var look = GameLooks.Item(itemId);
            var moved = 0;

            foreach (var place in _prep._storage.Storages())
            {
                var before = Left(stack);

                if (before == 0) break;

                _items.TryQuickMoveItem(stack.Id, _herId, place.OwnerId, true, true);

                var here = before - Left(stack);

                if (here <= 0) continue;

                moved += here;
                _prep.Went(new WentEntry(0, "", 0, itemId, here, look?.Name ?? "", look?.Icon ?? "", place.Name, ""));
            }

            return moved;
        }, 0);

        public int ToFloor(BagStack stack, int count) => _prep.Try("dropping her bag on the floor", () =>
        {
            var itemId = ItemId(stack);
            var look = GameLooks.Item(itemId);
            var before = Left(stack);

            if (before == 0 || _world._DropItemManager is not { } drops || !drops.DropItemFromBagAt(stack.Id, _at, _map)) return 0;

            var dropped = before - Left(stack);

            if (dropped > 0) _prep.Went(new WentEntry(0, "", 0, itemId, dropped, look?.Name ?? "", look?.Icon ?? "", PickerTexts.Floor.Pick(GameLanguage.IsChinese()), ""));

            return dropped;
        }, 0);

        private int Left(BagStack stack) => GameFarm.CountAt(_items, stack.Id, _herId);

        private int ItemId(BagStack stack) => _items.GetItemData(stack.Id)?.ItemConfigId ?? 0;
    }
}
