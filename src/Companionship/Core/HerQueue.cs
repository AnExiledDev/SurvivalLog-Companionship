using System;
using System.Collections.Generic;
using System.Linq;

namespace Companionship.Core;

/// <summary>
/// What the game has her doing, read from her action source in ActionManager: the action she is on, the actions
/// waiting behind it and the ids of her queued lists. Busy follows the test the game uses to see if a robot is idle
/// (DecideComponent.IsRobotBusy): walking (Move) and heading home (Return to Dock) don't count, and having no action
/// source counts as idle. The game makes her action source only when it queues her first action, so after a load or
/// a move-in she has none until we queue something.
///
/// An action whose list is no longer in her queue is a leftover and doesn't count either. Taking a list out
/// (ActionManager.RemoveParentList) drops its list and its waiting actions right away, but the action she is on stays
/// current until the game handles its end event on a later frame. A new list waits for it to clear
/// (ActionManager.Update only takes the next action once there is none), so it is safe to queue behind.
/// </summary>
public sealed class HerQueue
{
    /// <summary>ActionManager.DefaultMovingAction, the walk the game puts in front of an action at furniture.</summary>
    public const int Move = 1;

    /// <summary>Return to Dock, the walk a robot takes home.</summary>
    public const int ReturnToDock = 9101;

    /// <summary>No action source: the game has never queued anything for her in this map.</summary>
    public static readonly HerQueue Empty = new(null, Array.Empty<int>(), Array.Empty<long>());

    public HerQueue(int? current, IReadOnlyList<int> waiting, IReadOnlyList<long> lists, long currentList = 0)
    {
        Current = current;
        Waiting = waiting;
        Lists = lists;
        CurrentList = currentList;
    }

    /// <summary>The action id she is on, or null.</summary>
    public int? Current { get; }

    /// <summary>The action ids queued behind it, in order.</summary>
    public IReadOnlyList<int> Waiting { get; }

    /// <summary>The ids of the lists in her queue (each a DoActionCache return).</summary>
    public IReadOnlyList<long> Lists { get; }

    /// <summary>The list the action she is on belongs to (its ParentId), 0 when unknown.</summary>
    public long CurrentList { get; }

    /// <summary>True when the action she is on belongs to a list that was already taken out of her queue.</summary>
    public bool IsLeftover => Current != null && CurrentList > 0 && !Lists.Contains(CurrentList);

    public bool IsBusy => Why != null;

    /// <summary>Why she counts as busy, for the log, or null when she is idle.</summary>
    public string? Why
    {
        get
        {
            if (Current is { } current && IsWork(current) && !IsLeftover) return $"the game has her on action {current}";

            var work = Waiting.Where(IsWork).ToList();

            if (work.Count == 0) return null;

            return $"the game has {(work.Count == 1 ? "action" : "actions")} {string.Join(", ", work)} queued for her";
        }
    }

    /// <summary>True when the list with this id is still in her queue.</summary>
    public bool HasList(long listId) => Lists.Contains(listId);

    private static bool IsWork(int actionId) => actionId != Move && actionId != ReturnToDock;
}
