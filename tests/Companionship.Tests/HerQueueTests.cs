using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>
/// She only starts a meal, a nap or a chore when the game has her idle, by the rule the game uses for its robots
/// (DecideComponent.IsRobotBusy). Getting this wrong either leaves her standing around forever or breaks off
/// something the game gave her.
/// </summary>
public sealed class HerQueueTests
{
    private const int CookingPanel = 1702;
    private const int Water = 1610;

    [Fact]
    public void NoActionSourceIsIdle()
    {
        // The game makes her action source only when it queues her first action, so after a load she has none.
        Assert.False(HerQueue.Empty.IsBusy);
        Assert.Null(HerQueue.Empty.Why);
    }

    [Fact]
    public void WalkingIsIdle()
    {
        var queue = new HerQueue(HerQueue.Move, new int[0], new long[0]);

        Assert.False(queue.IsBusy);
    }

    [Fact]
    public void HeadingHomeIsIdle()
    {
        var queue = new HerQueue(HerQueue.ReturnToDock, new int[0], new long[0]);

        Assert.False(queue.IsBusy);
    }

    [Fact]
    public void AnActionAtFurnitureIsBusy()
    {
        var queue = new HerQueue(CookingPanel, new int[0], new long[] { 7 });

        Assert.True(queue.IsBusy);
        Assert.Equal("the game has her on action 1702", queue.Why);
    }

    [Fact]
    public void WorkWaitingBehindAWalkIsBusy()
    {
        var queue = new HerQueue(HerQueue.Move, new[] { HerQueue.Move, Water }, new long[] { 7 });

        Assert.True(queue.IsBusy);
        Assert.Equal("the game has action 1610 queued for her", queue.Why);
    }

    [Fact]
    public void NothingButWalksQueuedIsIdle()
    {
        var queue = new HerQueue(null, new[] { HerQueue.Move, HerQueue.ReturnToDock }, new long[] { 7 });

        Assert.False(queue.IsBusy);
    }

    [Fact]
    public void NamesEveryActionWaiting()
    {
        var queue = new HerQueue(null, new[] { Water, HerQueue.Move, CookingPanel }, new long[] { 7 });

        Assert.Equal("the game has actions 1610, 1702 queued for her", queue.Why);
    }

    [Fact]
    public void FindsAListStillInHerQueue()
    {
        var queue = new HerQueue(null, new[] { Water }, new long[] { 6, 7 });

        Assert.True(queue.HasList(7));
        Assert.False(queue.HasList(8));
    }

    [Fact]
    public void NoActionSourceHasNoLists()
    {
        // A chore from before a load points at a list in the old world. With no source it must count as gone.
        Assert.False(HerQueue.Empty.HasList(7));
    }

    [Fact]
    public void SleepLeftOverFromATakenOutListDoesNotHoldHer()
    {
        // You went to bed in her bed. Taking her sleep list out (list 7) leaves the Sleep action (1904) current until
        // the game handles its end on a later frame. Waiting on it left her standing at the bed for up to an hour.
        var queue = new HerQueue(1904, new int[0], new long[0], currentList: 7);

        Assert.True(queue.IsLeftover);
        Assert.False(queue.IsBusy);
    }

    [Fact]
    public void ActionOfAListStillQueuedHoldsHer()
    {
        var queue = new HerQueue(1904, new int[0], new long[] { 7 }, currentList: 7);

        Assert.False(queue.IsLeftover);
        Assert.Equal("the game has her on action 1904", queue.Why);
    }

    [Fact]
    public void ActionWithNoKnownListStillHoldsHer()
    {
        var queue = new HerQueue(1904, new int[0], new long[0]);

        Assert.True(queue.IsBusy);
    }

    [Fact]
    public void WorkQueuedBehindALeftoverStillHoldsHer()
    {
        var queue = new HerQueue(1904, new[] { Water }, new long[] { 8 }, currentList: 7);

        Assert.Equal("the game has action 1610 queued for her", queue.Why);
    }
}
