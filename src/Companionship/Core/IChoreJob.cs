using System;
using System.Collections.Generic;

namespace Companionship.Core;

/// <summary>One chore she can do. Each job lives in Adapters/Jobs and reads the game only through its own code.</summary>
public interface IChoreJob
{
    int ActionId { get; }

    /// <summary>
    /// Every instance of this job right now (Due, Waiting or NotDue), each with a stable Key. Called when she's
    /// choosing her next job and when the panel is open, never on a timer.
    /// </summary>
    IReadOnlyList<JobCheck> Check(ISettings settings);

    /// <summary>Where she goes and what she runs for one check, or null when it can't start now.</summary>
    JobPlan? Plan(JobCheck check, ISettings settings);

    /// <summary>After the runner ends: move results to tagged storage, say what went where.</summary>
    JobOutcome Finish(JobCheck check, bool ranToEnd, ISettings settings);

    /// <summary>Another save's home has loaded: forget whatever the job remembers about the last one.</summary>
    void OnSaveChanged()
    {
    }
}

/// <summary>The furniture she walks to and the button (Config_FurnitureFunc id) she runs there.</summary>
public sealed record JobPlan(long FurnitureId, int FurnitureActionId)
{
    /// <summary>Called when she arrives; false cancels.</summary>
    public Func<bool>? OnArrive { get; init; }
}

/// <summary>How a job ended. Went is what went where; FailWhy is "" when it is done, else why not, in the game's language.</summary>
public sealed record JobOutcome(bool IsDone, IReadOnlyList<WentEntry> Went, string FailWhy)
{
    /// <summary>
    /// What the "Last:" line on the job's card says after the time ("Front Door 54% to 100%"), in the game's
    /// language. "" lists what went where instead.
    /// </summary>
    public string Detail { get; init; } = "";

    /// <summary>She was stopped on purpose (you, a pause, a setting), so it doesn't count as a chore that failed.</summary>
    public bool WasStopped { get; init; }

    /// <summary>This outcome with why the run ended. A stop on purpose beats the job's own reason, any other end only fills in a missing one.</summary>
    public JobOutcome EndedBecause(string why, bool wasStopped)
    {
        if (IsDone) return this;

        if (wasStopped) return this with { FailWhy = why, WasStopped = true };

        return FailWhy.Length > 0 ? this : this with { FailWhy = why };
    }
}
