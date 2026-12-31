using System;

namespace Companionship.Core;

/// <summary>
/// How soon she thinks again when things keep going wrong. After one failure she thinks right away. Each one after that
/// in a row waits twice as long, so something that fails the moment it starts can't make her think on every frame.
/// </summary>
public sealed class RetryPace
{
    /// <summary>The first wait, in game seconds: half a second of real time at normal speed.</summary>
    public const int FirstWait = 60;

    /// <summary>The longest wait after a meal, a sleep or anything the game had her on: 15 real seconds.</summary>
    public const int LongestWait = 1800;

    /// <summary>The longest wait after a chore. A failed chore is skipped for an hour, so the next one may well work.</summary>
    public const int LongestChoreWait = 120;

    private int _failures;

    /// <summary>Something she did ran to the end.</summary>
    public void Worked() => _failures = 0;

    /// <summary>
    /// Something ended. Gives the game seconds to wait before she thinks again. One that was stopped on purpose leaves
    /// the count as it is.
    /// </summary>
    public int Ended(bool ranToEnd, bool hasFailed)
    {
        if (ranToEnd) Worked();

        return hasFailed && !ranToEnd ? Failed() : 0;
    }

    /// <summary>Something failed. Gives the game seconds to wait before she thinks again.</summary>
    public int Failed(int longest = LongestWait)
    {
        var wait = _failures == 0 ? 0 : Math.Min(longest, FirstWait << Math.Min(_failures - 1, 10));

        _failures++;

        return wait;
    }
}
