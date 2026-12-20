using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ExiledToolkit.Kit;

namespace Companionship.Core;

/// <summary>
/// The last time she finished one job. Detail is the job's own words for what she did ("8 planters", "Front Door 54%
/// to 100%"), or what went where ("Tomato x4"), or "".
/// </summary>
public sealed record DoneAt(int ActionId, int Day, string Time, string Detail);

/// <summary>The "Last:" line on each job's card. Kept per save next to Where things went.</summary>
public sealed class LastDone
{
    private readonly Dictionary<int, DoneAt> _done = new();

    public IReadOnlyCollection<DoneAt> All => _done.Values;

    /// <summary>Goes up on every change, so the file is only written again when there is something new.</summary>
    public int Version { get; private set; }

    public void Add(DoneAt done)
    {
        _done[done.ActionId] = done;
        Version++;
    }

    /// <summary>Replaces everything with what a file held. A job listed twice keeps its later line.</summary>
    public void Load(IEnumerable<DoneAt> all)
    {
        _done.Clear();

        foreach (var done in all) _done[done.ActionId] = done;

        Version++;
    }

    /// <summary>"Today 14:12, Tomato x4" by action id, for every job done at least once. The page says Never for the rest.</summary>
    public IReadOnlyDictionary<int, string> Lines(int today, bool isChinese) =>
        _done.Values.ToDictionary(done => done.ActionId, done => GameClock.When(done.Day, done.Time, today, done.Detail, isChinese));

    /// <summary>The detail a job gave, or else what went where ("Tomato x4, Corn x2"), or "".</summary>
    public static string DetailOf(string detail, IReadOnlyList<WentEntry> went, bool isChinese)
    {
        if (detail.Length > 0) return detail;

        return JoinTexts.List(isChinese, went.Select(entry =>
            entry.ItemId == 0 ? entry.What : PickerTexts.ItemCount.Say(isChinese, entry.What, entry.Count)));
    }

    /// <summary>One job as one line of the save's file, the fields split by tabs, escaped like Where things went.</summary>
    public static string ToLine(DoneAt done) => string.Join("\t",
        done.ActionId.ToString(CultureInfo.InvariantCulture), done.Day.ToString(CultureInfo.InvariantCulture),
        WentLog.Escape(done.Time), WentLog.Escape(done.Detail));

    /// <summary>The job a line holds, or null when the line is not one ToLine wrote.</summary>
    public static DoneAt? Parse(string line)
    {
        var parts = line.Split('\t');

        if (parts.Length != 4) return null;
        if (!int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var actionId)) return null;
        if (!int.TryParse(parts[1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var day)) return null;
        if (WentLog.Unescape(parts[2]) is not { } time || WentLog.Unescape(parts[3]) is not { } detail) return null;

        return new DoneAt(actionId, day, time, detail);
    }
}
