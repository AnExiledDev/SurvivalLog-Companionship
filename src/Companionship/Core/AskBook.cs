using System.Collections.Generic;
using System.Linq;

namespace Companionship.Core;

/// <summary>
/// What you asked her to do next and what you skipped today, keyed by JobCheck.Key. Kept in memory only, so a reload
/// starts clean. Also holds ask-only checks, the click menu's asks that no job's Check makes ("1700:ask:Satiety").
/// </summary>
public sealed class AskBook
{
    private readonly Dictionary<string, long> _askedAt = new();
    private readonly HashSet<string> _skipped = new();
    private readonly Dictionary<string, JobCheck> _extras = new();
    private long _asks;
    private int? _day;

    public IReadOnlyDictionary<string, long> AskedAt => _askedAt;

    public IReadOnlySet<string> SkippedToday => _skipped;

    /// <summary>Do it next: this key goes first, ahead of every earlier ask, and comes off the skipped list.</summary>
    public void Ask(string key)
    {
        _askedAt[key] = ++_asks;
        _skipped.Remove(key);
    }

    /// <summary>Asks for a check no job makes, so Up next lists it until it ends.</summary>
    public void AskExtra(JobCheck check)
    {
        _extras[check.Key] = check;
        Ask(check.Key);
    }

    /// <summary>Skip today. The ask stays, so Undo puts the row back where it was.</summary>
    public void Skip(string key) => _skipped.Add(key);

    public void Unskip(string key) => _skipped.Remove(key);

    /// <summary>The job with this key ended (done, failed or cancelled), so its ask is used up.</summary>
    public void Ended(string key)
    {
        _askedAt.Remove(key);
        _extras.Remove(key);
    }

    /// <summary>Skips last until morning. The first call only notes the day; a later call with another day clears them.</summary>
    public void NewDay(int day)
    {
        if (_day != null && _day != day) _skipped.Clear();

        _day = day;
    }

    /// <summary>The jobs' checks plus every ask-only check whose key no job check has.</summary>
    public IReadOnlyList<JobCheck> Checks(IReadOnlyList<JobCheck> fromJobs)
    {
        var keys = new HashSet<string>(fromJobs.Select(check => check.Key));

        return fromJobs.Concat(_extras.Values.Where(check => !keys.Contains(check.Key))).ToList();
    }

    /// <summary>What the picker needs, built from the jobs' checks and this book.</summary>
    public PickerInput Input(IReadOnlyList<JobCheck> fromJobs, string? currentKey, ISettings settings) =>
        new(Checks(fromJobs), currentKey, new Dictionary<string, long>(_askedAt), new HashSet<string>(_skipped), settings);
}
