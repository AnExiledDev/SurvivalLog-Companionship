using System;

namespace Companionship.Core;

/// <summary>When a repair or a reinforce is due. Pure, so the jobs and the tests share one rule.</summary>
public static class RepairDue
{
    /// <summary>Durability as a whole percent, rounded down the way a "54%" reads. Something with no max counts as whole.</summary>
    public static int Percent(int current, int max)
    {
        if (max <= 0) return 100;

        return (int)Math.Clamp((long)Math.Max(0, current) * 100 / max, 0, 100);
    }

    /// <summary>
    /// How a repair stands: null when it is whole (nothing to do), Due below the line when she has what it takes,
    /// Waiting below the line when she doesn't, and NotDue above the line, which Repair now can still ask for.
    /// </summary>
    public static JobState? State(int percent, int below, bool canPay)
    {
        if (percent >= 100) return null;
        if (percent >= below) return JobState.NotDue;

        return canPay ? JobState.Due : JobState.Waiting;
    }

    /// <summary>Whether a fix that uses each of an item still leaves keep of it. A fix that uses none can always go.</summary>
    public static bool CanSpare(int have, int each, int keep) => each <= 0 || have - each >= keep;

    /// <summary>Whether she has enough of an item for one fix, before the keep line.</summary>
    public static bool HasEnough(int have, int each) => each <= 0 || have >= each;

    /// <summary>
    /// The line Repair Workbench, Stairs and Entrance shows for one fix: done (on the day she did it, when known), or
    /// what it waits for, or still to do.
    /// </summary>
    public static FixView Fix(string name, bool isBroken, int doneDay, string waitingFor, bool isChinese)
    {
        if (!isBroken) return new FixView(name, doneDay > 0 ? RepairTexts.DoneOnDay.Say(isChinese, doneDay) : RepairTexts.Done.Pick(isChinese), true);

        return new FixView(name, waitingFor.Length > 0 ? waitingFor : RepairTexts.NotFixedYet.Pick(isChinese), false);
    }
}
