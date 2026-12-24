using System;
using System.Collections.Generic;
using System.Linq;
using Companionship.Core;
using ExiledToolkit;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;

namespace Companionship.Adapters.Jobs;

/// <summary>
/// Unload the Drones. A drone that is back holds its cargo in its own bag until someone presses Retrieve Supplies
/// (button 1753, action 9010, which opens that bag for the player). A Drone Control Hub's bay holds what its drones
/// unloaded on their own (button 5, Organize Supplies). She walks to the drone or the hub and moves what it holds into
/// tagged storage in code. Once a drone's bag is empty she confirms its receipt with the method action 9010 calls
/// (StrangerTradeActiveManager.ConfirmDroneReceipt) and tells the game's events about it.
/// </summary>
internal sealed class UnloadDrones : IChoreJob
{
    private const int Job = 1753;
    private const int Drone = 9054;
    private const int BayButton = 5;

    /// <summary>Retrieve Supplies, the action events such as "Conduct Drone trade and retrieve supplies" wait for.</summary>
    private const int RetrieveSuppliesAction = 9010;

    private readonly TaggedStorage _storage;
    private readonly Action<string> _log;
    private readonly List<WentEntry> _went = new();
    private TaggedPut.Reason _why = TaggedPut.Reason.None;

    public UnloadDrones(TaggedStorage storage, Action<string> log)
    {
        _storage = storage;
        _log = log;
    }

    public int ActionId => Job;

    public IReadOnlyList<JobCheck> Check(ISettings settings)
    {
        if (GameHouse.Scene() is not { } scene || scene.World._StrangerTradeActiveManager is not { IsLocked: false } trade) return Array.Empty<JobCheck>();

        var rows = new List<JobCheck>();

        foreach (var drone in GameHouse.WithButton(scene, Job).Where(furniture => furniture.AgentConfigId == Drone && trade.IsDroneReturned(furniture.InstanceId)))
        {
            if (Row(scene, drone, Job, "drone", HouseTexts.DroneBack) is { } row) rows.Add(row);
        }

        foreach (var hub in GameHouse.WithButton(scene, BayButton).Where(furniture => StrangerTradeActiveManager.IsDroneHub(furniture.AgentConfigId)))
        {
            if (Row(scene, hub, BayButton, "bay", HouseTexts.BayFull) is { } row) rows.Add(row);
        }

        return rows;
    }

    public JobPlan? Plan(JobCheck check, ISettings settings)
    {
        if (GameHouse.Scene() is not { } scene || Find(scene, check.Key) is not { } found) return null;

        if (GameHouse.Button(scene, found.Furniture, found.Button) is not { IsLocked: false }) return null;

        _went.Clear();
        _why = TaggedPut.Reason.None;

        var id = found.Furniture.InstanceId;
        var isDrone = found.Button == Job;

        return new JobPlan(id, found.Button) { OnArrive = () => Unload(id, isDrone, settings) };
    }

    public JobOutcome Finish(JobCheck check, bool ranToEnd, ISettings settings)
    {
        var isChinese = GameLanguage.IsChinese();
        var went = _went.ToList();

        _went.Clear();

        if (went.Count == 0)
        {
            var why = GameHouse.Why(_why, isChinese);

            return new JobOutcome(false, went, why.Length > 0 ? why : HouseTexts.NothingToUnload.Pick(isChinese));
        }

        return new JobOutcome(true, went, "");
    }

    private JobCheck? Row(HomeScene scene, Furniture furniture, int button, string kind, ExiledToolkit.Kit.Phrase dueText)
    {
        if (GameHouse.Button(scene, furniture, button) is not { } state || GameHouse.Held(scene.Items, furniture.InstanceId).Count == 0) return null;

        var key = GameHouse.Key(Job, kind, furniture.InstanceId);
        var what = GameHouse.ButtonName(scene, Job);
        var where = GameHouse.Name(scene, furniture);
        var isChinese = scene.IsChinese;

        if (state.IsLocked) return new JobCheck(Job, key, JobState.Waiting, what, where, state.LockText.Length > 0 ? state.LockText : RepairTexts.NotNow.Pick(isChinese));

        return new JobCheck(Job, key, JobState.Due, what, where, dueText.Pick(isChinese));
    }

    /// <summary>Moves everything the drone or hub holds into tagged storage. Returns false so the button's action never runs.</summary>
    private bool Unload(long ownerId, bool isDrone, ISettings settings)
    {
        if (GameHouse.Scene() is not { } scene) return false;

        var isChinese = scene.IsChinese;
        var noRoom = GameHouse.NoRoom(settings);

        foreach (var item in GameHouse.Held(scene.Items, ownerId).ToList())
        {
            var configId = item.ItemConfigId;
            var result = _storage.Move(item.InstanceId, ownerId, noRoom);

            _went.AddRange(GameHouse.Went(result, configId, isChinese));

            if (result.Reason != TaggedPut.Reason.None) _why = result.Reason;
        }

        if (isDrone && GameHouse.Held(scene.Items, ownerId).Count == 0) FinishRetrieve(scene, ownerId);

        return false;
    }

    /// <summary>
    /// Finishes the retrieve of a drone she emptied, without opening its bag. ConfirmDroneReceipt does the hub log, the
    /// trip reset, the tags and the cue over the drone. The hub panel and the events that wait for action 9010 are told
    /// separately. A failure is logged and the drone keeps offering its retrieve.
    /// </summary>
    private void FinishRetrieve(HomeScene scene, long droneId)
    {
        try
        {
            var trade = scene.World._StrangerTradeActiveManager;
            var drone = StrangerTradeActiveManager.GetDroneById(droneId);
            var trip = drone == null ? null : StrangerTradeActiveManager.TripOf(drone);

            if (trade == null || trade.IsLocked || drone == null || trip == null || !trade.IsDroneReturned(droneId)) return;

            trade.ConfirmDroneReceipt(drone, trip);
            trade.PushDroneHubUpdate();
            scene.World._DynamicEventManager?.OnActionCompleted(RetrieveSuppliesAction);
        }
        catch (Exception ex)
        {
            _log($"finishing the retrieve of drone {droneId} failed, it may still offer one: {ex.Message}");
        }
    }

    private static (Furniture Furniture, int Button)? Find(HomeScene scene, string key)
    {
        if (GameHouse.TryId(key, Job, "drone", out var droneId)) return GameHouse.Find(scene, droneId, Job) is { } drone ? (drone, Job) : null;

        if (GameHouse.TryId(key, Job, "bay", out var hubId)) return GameHouse.Find(scene, hubId, BayButton) is { } hub ? (hub, BayButton) : null;

        return null;
    }
}
