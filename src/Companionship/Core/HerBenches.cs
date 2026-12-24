using System;
using System.Collections.Generic;

namespace Companionship.Core;

/// <summary>
/// The benches she started. The game sends every bench's craft start and result to your open workbench screen, so
/// the hooks drop the ones for her benches. A bench is hers before the game starts it, because the start message goes
/// out during the start.
/// </summary>
public sealed class HerBenches
{
    private readonly HashSet<long> _benches = new();

    /// <summary>Marks the bench, then runs start. If it didn't start, a bench that wasn't hers before stops being hers.</summary>
    public bool Start(long benchId, Func<bool> start)
    {
        var wasHers = !_benches.Add(benchId);
        var started = false;

        try
        {
            started = start();
        }
        finally
        {
            if (!started && !wasHers) _benches.Remove(benchId);
        }

        return started;
    }

    /// <summary>
    /// A bench starts. True when the start is hers and stays hidden from you. Your start on a bench she used before makes
    /// it yours, so you see it and its result.
    /// </summary>
    public bool Hides(long benchId, bool isHerStart)
    {
        if (!isHerStart) _benches.Remove(benchId);

        return _benches.Contains(benchId);
    }

    public void Forget(long benchId) => _benches.Remove(benchId);

    public bool IsHers(long benchId) => _benches.Contains(benchId);
}
