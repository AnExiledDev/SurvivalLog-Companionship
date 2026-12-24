namespace Companionship.Core;

/// <summary>What the open panel should build this frame.</summary>
public readonly record struct PanelDue(bool Show, bool Slow)
{
    public static readonly PanelDue Nothing = new(false, false);
}

/// <summary>
/// When the open panel gets a new view, and whether that view reads the slow parts again. The live parts (her bars,
/// the clock, Up next) go every couple of seconds, since the game sends no event when they change. The slow parts
/// look through every storage and the cook book (storages, bags, Cook a Meal, where items go, her next meal), so they
/// are read again only after something changed (her work, a setting, a press in the panel) or every ten seconds while
/// the panel stays open, for items you move yourself. Items move through too many game paths (bags, pickups, crafts,
/// cooking, trades) for one hook to catch them all. Both timers run only while her panel or the click menu is open.
/// Opening the panel reads everything. Any number of changes in one
/// frame make one build.
/// </summary>
public sealed class PanelRefresh
{
    public const double LiveSeconds = 2;
    public const double SlowSeconds = 10;

    private double _nextLive = double.MinValue;
    private double _nextSlow = double.MinValue;
    private bool _isPending;
    private bool _isSlowStale = true;
    private bool _wasOpen;

    /// <summary>Something the slow parts read changed: the next build reads them again, and comes on the next frame.</summary>
    public void Changed()
    {
        _isPending = true;
        _isSlowStale = true;
    }

    /// <summary>A view was just built and sent outside <see cref="Due"/>, for the click menu or a toast that opens the panel.</summary>
    public void Built(double now, bool wasSlow)
    {
        _wasOpen = true;
        _isPending = false;
        _nextLive = now + LiveSeconds;

        if (!wasSlow) return;

        _isSlowStale = false;
        _nextSlow = now + SlowSeconds;
    }

    /// <summary>Main thread, once a frame. Nothing is built while the panel and the click menu are both shut.</summary>
    public PanelDue Due(double now, bool isOpen)
    {
        var hasJustOpened = isOpen && !_wasOpen;

        _wasOpen = isOpen;

        if (hasJustOpened) Changed();

        if (!isOpen || !_isPending && now < _nextLive) return PanelDue.Nothing;

        var isSlow = _isSlowStale || now >= _nextSlow;

        Built(now, isSlow);

        return new PanelDue(true, isSlow);
    }
}
