using System;
using System.Collections.Generic;
using System.Linq;
using Companionship.Core;
using Quaternion = UnityEngine.Quaternion;
using Vector3 = UnityEngine.Vector3;

namespace Companionship.Adapters;

/// <summary>
/// What she does when no meal, sleep or chore is due, from the [Pastimes] settings. HerBrain asks last. Pastimes
/// (Core) picks the kind; this finds where. A walk is the plain move action to a spot (the way a click on the ground
/// walks you). A rest is a sofa or lounge chair's own Nap button, which has no daily limit, no cooldown and no reward,
/// and only changes her Stamina. Everything else is one of the mod's own action rows (PastimeRows), so nothing is
/// given or counted and nothing she touches changes. Afterwards she waits a moment (Pastimes.PauseAfter) before she
/// thinks again. Main thread only. Fails soft: a failure is logged once and she stands where she is.
/// </summary>
internal sealed class HerPastime
{
    /// <summary>How many spots she checks the way to before she gives up on a walk.</summary>
    private const int TriesAtMost = 4;

    private readonly ISettings _settings;
    private readonly StepAway _stepAway;
    private readonly Action<string> _log;
    private readonly HashSet<string> _reported = new();
    private readonly PastimeTurns _turns = new();
    private readonly RetryPace _pace = new();
    private readonly Dictionary<PastimeKind, long> _lastUsed = new();
    private readonly Random _random = new();

    private PastimeKind? _running;
    private FloorSpot? _lastSpot;

    public HerPastime(ISettings settings, StepAway stepAway, Action<string> log)
    {
        _settings = settings;
        _stepAway = stepAway;
        _log = log;
    }

    /// <summary>Starts a pastime when the settings and the house allow one. True when it started.</summary>
    public bool TryStart()
    {
        try
        {
            if (!_settings.IsOn(Settings.PastimesOn) || HomeSpots.Read() is not { } home) return false;

            _running = _turns.Next(_settings, _random.Next, (kind, staysPut) => Start(kind, home, staysPut));

            if (_running == null && Pastimes.Kinds.Any(kind => Pastimes.IsAllowed(kind, _settings))) HerBrain.ThinkAfter(Pastimes.StandFor(_random.Next));

            return _running != null;
        }
        catch (Exception ex)
        {
            if (_reported.Add("start")) _log($"her pastime failed: {ex}");

            return false;
        }
    }

    private bool Start(PastimeKind kind, HomeSpots home, bool staysPut)
    {
        var plan = kind switch
        {
            PastimeKind.Walk => WalkPlan(home),
            PastimeKind.Rest => RestPlan(),
            PastimeKind.Window => WindowPlan(home),
            PastimeKind.Read => FurniturePlan(kind, PastimeRows.Read, "reading at", PastimeFurniture.FreeShelves()),
            PastimeKind.Sit => SitPlan(home),
            PastimeKind.Plants => FurniturePlan(kind, _random.Next(2) == 0 ? PastimeRows.Water : PastimeRows.Tend, "fussing over plant", PastimeFurniture.FreePlants()),
            PastimeKind.Art => FurniturePlan(kind, PastimeRows.Art, "a look at picture", PastimeFurniture.FreeArt()),
            PastimeKind.Tidy => FurniturePlan(kind, PastimeRows.Tidy, "cleaning around", PastimeFurniture.FreeToTidy()),
            PastimeKind.Stretch => (staysPut ? null : FurniturePlan(kind, PastimeRows.Yoga, "yoga on", PastimeFurniture.FreeMats()))
                ?? FloorPlan(home, PastimeRows.Stretch, "a stretch", staysPut),
            PastimeKind.Dance => FloorPlan(home, PastimeRows.Dance, "a dance", staysPut),
            PastimeKind.SitOnFloor => FloorPlan(home, PastimeRows.SitOnFloor, "a sit on the floor", staysPut),
            _ => null,
        };

        return plan != null && JobRunner.StartNeed(plan with { IsPastime = true, OnEnd = Ended });
    }

    /// <summary>
    /// You are about to use this furniture. If she is on it for a pastime she stops, steps clear and leaves it to you.
    /// </summary>
    public void YouUse(long furnitureId)
    {
        if (furnitureId <= 0 || furnitureId != JobRunner.PastimeFurnitureId) return;

        JobRunner.StopPastime();
        _stepAway.From(furnitureId);
        HerBrain.ThinkSoon();
    }

    /// <summary>A pastime setting changed. A pastime that is now off stops, and she thinks again.</summary>
    public void OnSettingChanged(Setting setting)
    {
        if (!Pastimes.IsPastimeSetting(setting)) return;

        if (_running is { } kind && !Pastimes.IsAllowed(kind, _settings)) JobRunner.StopPastime();

        HerBrain.ThinkSoon();
    }

    /// <summary>
    /// One of her own actions on a piece of furniture, after the walk there a click on it gives you. Never the one she
    /// used last when there is another. Null when there is none, or its row can't be added.
    /// </summary>
    private NeedPlan? FurniturePlan(PastimeKind kind, PastimeRow row, string label, IReadOnlyList<long> free)
    {
        if (Pastimes.PickFurniture(free, _lastUsed.GetValueOrDefault(kind), _random.Next) is not { } id || !HasRow(row)) return null;

        _lastUsed[kind] = id;

        return new NeedPlan($"{label} {id}", id, 0) { Work = new[] { (row.Id, id) } };
    }

    /// <summary>
    /// A seat. A plain chair has no spot of its own to walk to, so she goes to the front of its seat, and it gets a
    /// SitPoint first (PastimeFurniture.GiveSeatPoint).
    /// </summary>
    private NeedPlan? SitPlan(HomeSpots home)
    {
        if (FurniturePlan(PastimeKind.Sit, PastimeRows.Sit, "a sit on", PastimeFurniture.FreeSeats()) is not { } plan) return null;

        if (PastimeFurniture.ChairStand(plan.FurnitureId) is not { } chair) return plan;

        return PastimeFurniture.GiveSeatPoint(plan.FurnitureId) ? plan with { StandAt = InFrontOf(home, chair) } : null;
    }

    /// <summary>
    /// Something that needs no furniture. She walks to another spot in the house for it, or does it where she is when
    /// she stays put or has nowhere to walk to. The game only plays a pose on a target that is there, so it is herself.
    /// </summary>
    private NeedPlan? FloorPlan(HomeSpots home, PastimeRow row, string label, bool staysPut)
    {
        if (!HasRow(row)) return null;

        var plan = staysPut ? null : WalkPlan(home);

        return (plan ?? new NeedPlan("", 0, 0)) with { Label = label, Work = new[] { (row.Id, GameCompanion.HerId) } };
    }

    /// <summary>Whether her action row is there. One that can't be added is logged once.</summary>
    private bool HasRow(PastimeRow row)
    {
        if (PastimeFurniture.EnsureRow(row)) return true;

        if (_reported.Add("row " + row.Id)) _log($"one of her pastimes is off: action row {row.Id} could not be added");

        return false;
    }

    /// <summary>
    /// The spot in front of a chair when she can get there. Otherwise the game picks a free side, as it does for a
    /// click on the chair, and the pose still puts her on the seat.
    /// </summary>
    private static (Vector3 Position, Quaternion Facing)? InFrontOf(HomeSpots home, (Vector3 Stand, Quaternion Facing) chair) =>
        home.Reachable(chair.Stand) is { } spot ? (spot, chair.Facing) : null;

    private NeedPlan? WalkPlan(HomeSpots home)
    {
        var spots = home.Open.Select(place => HomeSpots.Flat(place.Position)).ToList();
        var order = Pastimes.WalkSpots(spots, HomeSpots.Flat(home.Her), home.You, _lastSpot, home.Avoid, _random.Next);

        foreach (var i in order.Take(TriesAtMost))
        {
            if (home.Reachable(home.Open[i].Position) is not { } spot) continue;

            _lastSpot = HomeSpots.Flat(spot);

            return new NeedPlan($"a walk over to {home.Open[i].FurnitureId}", 0, 0) { WalkTo = spot, Facing = home.Open[i].Facing };
        }

        return null;
    }

    private NeedPlan? RestPlan()
    {
        var seats = Sleep.FreeSeats();

        if (Pastimes.PickFurniture(seats.Select(seat => seat.Id).ToList(), _lastUsed.GetValueOrDefault(PastimeKind.Rest), _random.Next) is not { } id) return null;

        _lastUsed[PastimeKind.Rest] = id;

        return new NeedPlan($"a rest on {id}", id, seats.First(seat => seat.Id == id).NapButton);
    }

    /// <summary>A window you aren't standing at, never the one she looked out of last.</summary>
    private NeedPlan? WindowPlan(HomeSpots home)
    {
        var free = home.Windows
            .Where(window => home.You is not { } you || HomeSpots.Flat(window.Position).DistanceTo(you) >= Pastimes.GiveYouRoom)
            .ToList();

        if (Pastimes.PickFurniture(free.ConvertAll(window => window.FurnitureId), _lastUsed.GetValueOrDefault(PastimeKind.Window), _random.Next) is not { } id) return null;

        var window = free.First(place => place.FurnitureId == id);

        _lastUsed[PastimeKind.Window] = id;

        if (home.Reachable(window.Position) is not { } spot || !HasRow(PastimeRows.Window)) return null;

        return new NeedPlan($"a look out of window {id}", 0, 0)
        {
            WalkTo = spot,
            Facing = window.Facing,
            Work = new[] { (PastimeRows.Window.Id, GameCompanion.HerId) },
        };
    }

    /// <summary>
    /// She waits a moment before she thinks again. One that was broken off may break again as soon as it starts, so
    /// those make her wait longer and longer. One stopped on purpose doesn't count.
    /// </summary>
    private void Ended(bool ranToEnd, bool hasFailed)
    {
        _running = null;

        HerBrain.ThinkAfter(Math.Max(Pastimes.PauseAfter(_random.Next), _pace.Ended(ranToEnd, hasFailed)));
    }
}
