using System;
using System.Collections.Generic;
using System.Linq;
using Companionship.Core;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using Quaternion = UnityEngine.Quaternion;
using Vector3 = UnityEngine.Vector3;

namespace Companionship.Adapters;

/// <summary>
/// Gets her out of the way of a bed, sofa or chair she just left. Getting up leaves her on the spot you would walk to
/// for it (for a plain chair, the front of its seat), so on her next think (HerBrain asks before anything else) she
/// walks a couple of metres off to a spot by other furniture, or straight back from it when there is none. Main
/// thread only. Fails soft: a failure is logged once and she stays where she is.
/// </summary>
internal sealed class StepAway
{
    /// <summary>How far straight back from the bed she goes when no spot by other furniture will do, in metres.</summary>
    private const float StraightBack = 2.5f;

    /// <summary>How many spots she checks the way to, nearest first.</summary>
    private const int TriesAtMost = 4;

    private readonly Action<string> _log;
    private readonly HashSet<string> _reported = new();

    private (long Id, Vector3 Spot, Quaternion Facing)? _from;

    public StepAway(Action<string> log) => _log = log;

    /// <summary>She just got out of this bed or off this sofa. Her next think walks her clear of it.</summary>
    public void From(long furnitureId)
    {
        try
        {
            var world = GameSingleton.Existing<BattleLogicWorld>();
            var config = GameSingleton.Existing<ConfigManager>();
            var furniture = world?._AgentManager?.GetAgent(furnitureId);

            if (world == null || config == null || furniture == null) return;

            if (!config._Config_Furniture_Dict.TryGetValue(furniture.AgentConfigId, out var row) || row == null) return;

            if (HomeSpots.ActionSpot(world, furnitureId, row) is { } spot) _from = (furnitureId, spot.Position, spot.Facing);
            else if (PastimeFurniture.ChairStand(furnitureId) is { } chair) _from = (furnitureId, chair.Stand, chair.Facing);
        }
        catch (Exception ex)
        {
            if (_reported.Add("from")) _log($"reading where she got up failed: {ex}");
        }
    }

    /// <summary>A new map loaded, so the bed she left is in another world.</summary>
    public void Forget() => _from = null;

    /// <summary>Walks her clear of the bed or sofa she just left, if she is still by it. True when the walk started.</summary>
    public bool TryStart()
    {
        if (_from is not { } from) return false;

        _from = null;

        try
        {
            if (HomeSpots.Read() is not { } home) return false;

            var left = HomeSpots.Flat(from.Spot);

            if (HomeSpots.Flat(home.Her).DistanceTo(left) >= Pastimes.StepAwayDistance) return false;

            var places = home.Open.Select(place => (place.Position, place.Facing)).ToList();

            places.Add((from.Spot - from.Facing * Vector3.forward * StraightBack, from.Facing));

            var order = Pastimes.StepAwaySpots(places.ConvertAll(place => HomeSpots.Flat(place.Position)), left, home.Avoid);

            foreach (var i in order.Take(TriesAtMost))
            {
                if (home.Reachable(places[i].Position) is not { } spot) continue;

                return JobRunner.StartNeed(new NeedPlan($"a step away from {from.Id}", 0, 0) { WalkTo = spot, Facing = places[i].Facing });
            }

            _log($"she found no spot to step away from {from.Id}");

            return false;
        }
        catch (Exception ex)
        {
            if (_reported.Add("walk")) _log($"stepping away failed: {ex}");

            return false;
        }
    }
}
