using System.Collections.Generic;

namespace Companionship.Core;

/// <summary>
/// Furniture she set off for and never got to use, because something blocks the way there. Two misses within a game
/// hour and she leaves it alone for a game hour, so she eats, sleeps or sits somewhere else and doesn't start the same
/// walk over and over. One miss isn't enough: a trip to the toilet can stop a walk too. Times are GameClock seconds.
/// </summary>
public sealed class BlockedPlaces
{
    public const long Rest = 3600;

    private const int MissesAllowed = 2;

    private readonly Dictionary<long, (int Misses, long At)> _missed = new();

    public void Missed(long furnitureId, long now)
    {
        if (furnitureId <= 0) return;

        var misses = IsRecent(furnitureId, now) ? _missed[furnitureId].Misses : 0;

        _missed[furnitureId] = (misses + 1, now);
    }

    public void Reached(long furnitureId) => _missed.Remove(furnitureId);

    public void Clear() => _missed.Clear();

    public bool IsBlocked(long furnitureId, long now) => IsRecent(furnitureId, now) && _missed[furnitureId].Misses >= MissesAllowed;

    private bool IsRecent(long furnitureId, long now) => _missed.TryGetValue(furnitureId, out var miss) && now >= miss.At && now - miss.At < Rest;
}
