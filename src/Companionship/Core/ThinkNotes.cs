namespace Companionship.Core;

/// <summary>What happened on one of her thinks.</summary>
public enum ThinkResult
{
    /// <summary>A siege is on, so her chores stopped.</summary>
    Siege,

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
}

/// <summary>
/// The log line for a think, given only when the result differs from the last one, so a think every game hour can't
/// fill the log. Starting a meal or a chore already writes its own line, so those only reset the note.
/// </summary>
public sealed class ThinkNotes
{
    private ThinkResult? _last;

    public string? Note(ThinkResult result)
    {
        if (result == _last) return null;

        _last = result;

        return result switch
        {
            ThinkResult.Siege => "she thought: a siege is on, so no chores",
            ThinkResult.GameBusy => "she thought: the game has her busy, so she waits",
            ThinkResult.NothingDue => "she thought: nothing is due right now",
            _ => null,
        };
    }
}
