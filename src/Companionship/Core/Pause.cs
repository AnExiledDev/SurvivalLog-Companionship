using ExiledToolkit.Kit;

namespace Companionship.Core;

/// <summary>
/// Pause chores. Times are GameClock seconds. It is checked when she picks her next job, so an end time that has
/// passed just ends it then. She still eats and sleeps, since those are her own goals.
/// </summary>
public sealed class Pause
{
    private const long Morning = 6 * 3600;
    private const long TwoHours = 2 * 3600;

    public static readonly Phrase Until = new("until {0}", "到 {0}");
    public static readonly Phrase UntilTomorrow = new("until {0} tomorrow", "到明天 {0}");
    public static readonly Phrase UntilYouSay = new("until you say", "直到你说继续");

    /// <summary>When it ends, or null while it lasts until you say. Only read while IsOn.</summary>
    private long? _until;

    public bool IsOn { get; private set; }

    public void Start(PauseFor kind, long now)
    {
        IsOn = true;
        _until = kind switch
        {
            PauseFor.TwoHours => now + TwoHours,
            PauseFor.Tomorrow => (now / GameClock.Day + 1) * GameClock.Day + Morning,
            _ => null,
        };
    }

    public void Resume()
    {
        IsOn = false;
        _until = null;
    }

    /// <summary>Whether her chores are paused at this time. A pause whose end has come is over from then on.</summary>
    public bool IsPausedAt(long now)
    {
        if (IsOn && _until is { } until && now >= until) Resume();

        return IsOn;
    }

    /// <summary>What Today and the click menu say after "Chores paused": "until 16:20", or "" when she's working.</summary>
    public string Text(long now, bool isChinese)
    {
        if (!IsPausedAt(now)) return "";

        if (_until is not { } until) return UntilYouSay.Pick(isChinese);

        var clock = GameClock.Time(until);

        return GameClock.DayOf(until) > GameClock.DayOf(now) ? UntilTomorrow.Say(isChinese, clock) : Until.Say(isChinese, clock);
    }
}
