namespace Companionship.Core;

/// <summary>What happened on one of her thinks.</summary>
public enum ThinkResult
{
    /// <summary>She is on a chore, a meal or a nap of ours.</summary>
    OnOurWork,

    /// <summary>The game has her on an action or has actions queued for her.</summary>
    GameBusy,

    /// <summary>She started a meal or went to bed.</summary>
    StartedNeed,

    /// <summary>Nothing is due, or her chores are paused.</summary>
    NothingDue,

    /// <summary>She started a chore.</summary>
    StartedJob,

    /// <summary>Nothing was due, so she started a pastime.</summary>
    StartedPastime,
}

/// <summary>
/// The log line for a think, given only when the result or its reason differs from the last one, so a think every
/// game hour can't fill the log. Starting a meal or a chore already writes its own line, so those only reset the
/// note. A new map starts fresh (Reset), so the first think after a load always says where she stands.
/// </summary>
public sealed class ThinkNotes
{
    private ThinkResult? _last;
    private string? _lastWhy;

    /// <param name="why">For GameBusy, what the game has her on (HerQueue.Why).</param>
    public string? Note(ThinkResult result, string? why = null)
    {
        if (result == _last && why == _lastWhy) return null;

        _last = result;
        _lastWhy = why;

        return result switch
        {
            ThinkResult.GameBusy => $"she thought: {why ?? "the game has her busy"}, so she waits",
            ThinkResult.NothingDue => "she thought: nothing is due right now",
            _ => null,
        };
    }

    public void Reset()
    {
        _last = null;
        _lastWhy = null;
    }
}
