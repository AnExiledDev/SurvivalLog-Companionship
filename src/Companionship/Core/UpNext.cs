using System.Collections.Generic;

namespace Companionship.Core;

/// <summary>What a job's check says about one thing it could work on.</summary>
public enum JobState
{
    /// <summary>It needs doing now and she has what it takes.</summary>
    Due,

    /// <summary>It needs doing, but something is missing (no planks, no seeds, no room).</summary>
    Waiting,

    /// <summary>She could do it, but it isn't due yet (a window at 72% with the line at 60%). Shown only when you ask.</summary>
    NotDue,
}

/// <summary>
/// One thing a job could do: one planter to water, one door to fix, one dish to cook. Key is unique across every job
/// and stays the same while the thing is there ("1615:planter:3"), so an ask or a skip sticks to it between checks.
/// What, Where and Why are already in the game's language. NeedsYou marks a wait only the player can fix, which puts
/// it under Needs you and on the badge.
/// </summary>
public sealed record JobCheck(int ActionId, string Key, JobState State, string What, string Where, string Why)
{
    public bool NeedsYou { get; init; }

    /// <summary>The click menu's small text for this check ("Corn in planter 6 is ripe"). "" means use Why.</summary>
    public string MenuText { get; init; } = "";
}

/// <summary>Where a row sits in Up next. The numbers are the sort order.</summary>
public enum UpNextGroup
{
    Now = 0,
    Due = 1,
    Waiting = 2,
    Skipped = 3,
}

/// <summary>One row of Up next, in the order she'll do it.</summary>
public sealed record UpNextRow(JobCheck Check, UpNextGroup Group, bool IsAsked);

/// <summary>
/// What the picker sorts. AskedAt holds when each ask was made (a growing number, newest is biggest), keyed by
/// JobCheck.Key. SkippedToday holds the keys skipped until the next morning. CurrentKey is the job she is on now.
/// </summary>
public sealed record PickerInput(
    IReadOnlyList<JobCheck> Checks,
    string? CurrentKey,
    IReadOnlyDictionary<string, long> AskedAt,
    IReadOnlySet<string> SkippedToday,
    ISettings Settings);
