using System.Collections.Generic;

namespace Companionship.Core;

/// <summary>What one finished action means for the job she is running.</summary>
public enum RunStep
{
    /// <summary>Nothing new: someone else's action, or one that changes nothing.</summary>
    None,

    /// <summary>She finished walking to the furniture. The runner calls the plan's OnArrive now.</summary>
    Arrived,

    /// <summary>She finished every action of the button. The job ran to the end.</summary>
    WorkDone,
}

/// <summary>
/// Follows one job's action list in her queue. The game queues the walk to the furniture first (the furniture's own
/// ActionId, 0 when it has none), then the button's actions. An action that ends without being broken off counts as
/// done; the game gives the button's reward at that same moment (ActionManager.RemoveAction). The job ran to the end
/// when every one of the button's actions was done.
/// </summary>
public sealed class HerRun
{
    private readonly int _approachActionId;
    private readonly List<int> _workLeft;

    public HerRun(long listId, int approachActionId, IReadOnlyList<int> workActionIds)
    {
        ListId = listId;
        _approachActionId = approachActionId;
        _workLeft = new List<int>(workActionIds);
        HasArrived = approachActionId <= 0;
    }

    /// <summary>The id the game gave her queued list (DoActionCache's return).</summary>
    public long ListId { get; }

    public bool HasArrived { get; private set; }

    public bool RanToEnd => _workLeft.Count == 0;

    /// <summary>One of her actions ended. ParentId is the list it belongs to; IsBroken is the game's forceBroken.</summary>
    public RunStep OnActionEnded(long parentId, int actionId, bool isBroken)
    {
        if (parentId != ListId || isBroken) return RunStep.None;

        if (!HasArrived && actionId == _approachActionId)
        {
            HasArrived = true;

            return RunStep.Arrived;
        }

        if (!_workLeft.Remove(actionId)) return RunStep.None;

        return RanToEnd ? RunStep.WorkDone : RunStep.None;
    }
}
