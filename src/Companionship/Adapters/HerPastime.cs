using System;
using System.Collections.Generic;
using System.Linq;
using Companionship.Core;

namespace Companionship.Adapters;

/// <summary>
/// What she does when no meal, sleep or chore is due, from the [Pastimes] settings. HerBrain asks last. Pastimes
/// (Core) picks the kind; this finds where. A walk and a look out a window are the plain move action to a spot (the
/// way a click on the ground walks you), so they touch nothing. A rest is a sofa or lounge chair's own Nap button,
/// which has no daily limit, no cooldown and no reward, and only changes her Stamina. Afterwards she stays put for a
/// bit (Pastimes.PauseAfter) before she thinks again. Main thread only. Fails soft: a failure is logged once and she
/// stands where she is.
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
            var kind = _turns.Next(_settings, Possible(home, seats), _random.Next);
            var plan = kind switch
            {
                PastimeKind.Walk => WalkPlan(home),
                PastimeKind.Rest => RestPlan(seats),
                PastimeKind.Window => WindowPlan(home),
                _ => null,
            };

            if (kind is not { } started || plan == null) return false;

            if (!JobRunner.StartNeed(plan with { IsPastime = true, OnEnd = _ => Ended() })) return false;

            _running = started;

            return true;
        }
        catch (Exception ex)
        {
            if (_reported.Add("start")) _log($"her pastime failed: {ex}");

            return false;
        }
    }

    /// <summary>
    /// You are about to use this furniture. If she is resting on it she gets up, steps clear and leaves it to you.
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

    /// <summary>The kinds there is somewhere for on her floor right now.</summary>
    private static List<PastimeKind> Possible(HomeSpots home, IReadOnlyList<(long Id, int NapButton)> seats)
    {
        var possible = new List<PastimeKind>();

        if (home.Open.Count > 0) possible.Add(PastimeKind.Walk);
        if (seats.Count > 0) possible.Add(PastimeKind.Rest);
        if (home.Windows.Count > 0) possible.Add(PastimeKind.Window);

        return possible;
    }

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
