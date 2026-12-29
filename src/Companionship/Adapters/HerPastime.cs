using System;
using System.Collections.Generic;
using System.Linq;
using Companionship.Core;
using Quaternion = UnityEngine.Quaternion;
using Vector3 = UnityEngine.Vector3;

namespace Companionship.Adapters;

/// <summary>
/// What she does when no meal, sleep or chore is due, from the [Pastimes] settings. HerBrain asks last. Pastimes
/// (Core) picks the kind; this finds where. A walk and a look out a window are the plain move action to a spot (the
/// way a click on the ground walks you), so they touch nothing. A rest is a sofa or lounge chair's own Nap button,
/// which has no daily limit, no cooldown and no reward, and only changes her Stamina. Reading and sitting are the
/// mod's own action rows (PastimeRows), run on a shelf or seat whose buttons don't hold them, so nothing is given or
/// counted. Afterwards she stays put for a bit (Pastimes.PauseAfter) before she thinks again. Main thread only. Fails
/// soft: a failure is logged once and she stands where she is.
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
    private readonly Random _random = new();

    private PastimeKind? _running;
    private FloorSpot? _lastSpot;
    private long _lastSeat;
    private long _lastWindow;
    private long _lastShelf;
    private long _lastChair;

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

            var seats = Sleep.FreeSeats();
            var shelves = IsOn(PastimeKind.Read) ? PastimeFurniture.FreeShelves() : new List<long>();
            var chairs = IsOn(PastimeKind.Sit) ? PastimeFurniture.FreeSeats() : new List<long>();
            var possible = Possible(home, seats, shelves, chairs);

            bool Start(PastimeKind kind)
            {
                var plan = kind switch
                {
                    PastimeKind.Walk => WalkPlan(home),
                    PastimeKind.Rest => RestPlan(seats),
                    PastimeKind.Window => WindowPlan(home),
                    PastimeKind.Read => ActionPlan(PastimeKind.Read, home, shelves, ref _lastShelf),
                    PastimeKind.Sit => ActionPlan(PastimeKind.Sit, home, chairs, ref _lastChair),
                    _ => null,
                };

                return plan != null && JobRunner.StartNeed(plan with { IsPastime = true, OnEnd = _ => Ended() });
            }

            _running = _turns.Next(_settings, possible, _random.Next, Start);

            if (_running != null) return true;

            // She stands still this turn. With nowhere at all to go, the game's hour between thinks is soon enough.
            if (possible.Count > 0) HerBrain.ThinkAfter(Pastimes.PauseAfter(_random.Next));

            return false;
        }
        catch (Exception ex)
        {
            if (_reported.Add("start")) _log($"her pastime failed: {ex}");

            return false;
        }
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

    /// <summary>The kinds there is somewhere for right now. Every kind but reading stays on her floor.</summary>
    private static List<PastimeKind> Possible(
        HomeSpots home, IReadOnlyList<(long Id, int NapButton)> seats, IReadOnlyList<long> shelves, IReadOnlyList<long> chairs)
    {
        var possible = new List<PastimeKind>();

        if (home.Open.Count > 0) possible.Add(PastimeKind.Walk);
        if (seats.Count > 0) possible.Add(PastimeKind.Rest);
        if (home.Windows.Count > 0) possible.Add(PastimeKind.Window);
        if (shelves.Count > 0) possible.Add(PastimeKind.Read);
        if (chairs.Count > 0) possible.Add(PastimeKind.Sit);

        return possible;
    }

    /// <summary>Whether a kind may run now, so furniture is only looked over for kinds that are on.</summary>
    private bool IsOn(PastimeKind kind) => Pastimes.IsAllowed(kind, _settings);

    /// <summary>
    /// Reading at a shelf or sitting in a seat: the walk there the way a click on it walks you, then her own action
    /// on it. Never the one she used last when there is another. A plain chair has no spot of its own to walk to, so
    /// she goes to the front of its seat, and it gets a SitPoint first (PastimeFurniture.GiveSeatPoint).
    /// </summary>
    private NeedPlan? ActionPlan(PastimeKind kind, HomeSpots home, IReadOnlyList<long> free, ref long lastUsed)
    {
        if (Pastimes.PickFurniture(free, lastUsed, _random.Next) is not { } id) return null;

        if (!PastimeFurniture.EnsureRow(kind))
        {
            if (_reported.Add("row " + kind)) _log($"her {kind} pastime is off: its action row could not be added");

            return null;
        }

        var (action, label) = kind == PastimeKind.Read ? (PastimeRows.ReadId, "reading at") : (PastimeRows.SitId, "a sit on");
        var plan = new NeedPlan($"{label} {id}", id, 0) { Work = new[] { (action, id) } };
        var chair = kind == PastimeKind.Sit ? PastimeFurniture.ChairStand(id) : null;

        if (chair != null && !PastimeFurniture.GiveSeatPoint(id)) return null;

        lastUsed = id;

        return chair is { } at ? plan with { StandAt = InFrontOf(home, at) } : plan;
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

    private NeedPlan? RestPlan(IReadOnlyList<(long Id, int NapButton)> seats)
    {
        if (Pastimes.PickFurniture(seats.Select(seat => seat.Id).ToList(), _lastSeat, _random.Next) is not { } id) return null;

        _lastSeat = id;

        return new NeedPlan($"a rest on {id}", id, seats.First(seat => seat.Id == id).NapButton);
    }

    /// <summary>A window you aren't standing at, never the one she looked out of last.</summary>
    private NeedPlan? WindowPlan(HomeSpots home)
    {
        var free = home.Windows
            .Where(window => home.You is not { } you || HomeSpots.Flat(window.Position).DistanceTo(you) >= Pastimes.GiveYouRoom)
            .ToList();

        if (Pastimes.PickFurniture(free.ConvertAll(window => window.FurnitureId), _lastWindow, _random.Next) is not { } id) return null;

        var window = free.First(place => place.FurnitureId == id);

        if (home.Reachable(window.Position) is not { } spot) return null;

        _lastWindow = id;

        return new NeedPlan($"a look out of window {id}", 0, 0) { WalkTo = spot, Facing = window.Facing };
    }

    /// <summary>However it ended, she stays put for a bit before she thinks again.</summary>
    private void Ended()
    {
        _running = null;
        HerBrain.ThinkAfter(Pastimes.PauseAfter(_random.Next));
    }
}
