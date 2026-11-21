using System.Collections.Generic;
using System.Linq;

namespace Companionship.Core;

/// <summary>
/// A job that failed is skipped for a game hour when she picks her next job, so one that can't start doesn't
/// hold up every job behind it. Up next still shows it where it was. Times are GameClock seconds.
/// </summary>
public sealed class FailedJobs
{
    private const long Rest = 3600;

    private readonly Dictionary<string, long> _failedAt = new();

    public void Failed(string key, long now) => _failedAt[key] = now;

    public void Done(string key) => _failedAt.Remove(key);

    public void Clear() => _failedAt.Clear();

    /// <summary>The first Due row whose check hasn't failed in the last game hour, or null.</summary>
    public JobCheck? Next(IReadOnlyList<UpNextRow> rows, long now) =>
        rows.FirstOrDefault(row => row.Group == UpNextGroup.Due && !IsResting(row.Check.Key, now))?.Check;

    private bool IsResting(string key, long now) => _failedAt.TryGetValue(key, out var at) && now >= at && now - at < Rest;
}
