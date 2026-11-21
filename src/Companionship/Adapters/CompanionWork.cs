using System;
using System.Collections.Generic;
using System.Linq;
using Companionship.Core;
using ExiledToolkit;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;

namespace Companionship.Adapters;

/// <summary>
/// What the work side reads from the rest of the mod: each job's icon, the shopping bag and full storage reads for
/// Needs you, what Craft would make, how many shopping bags wait, and opening a panel tab.
/// </summary>
internal sealed record WorkPorts(
    Func<int, string> JobIcon,
    Func<IReadOnlyList<StuckInBag>> Stuck,
    Func<IReadOnlyList<FullTag>> Full,
    Func<IReadOnlyList<ItemCount>> Low,
    Func<int> BagCount,
    Action<string> OpenTab);

/// <summary>
/// Her chores: what is due, what she does next, and what happens when a chore ends. Up next is checked again on each
/// of her thinks (once a game hour, or right after a chore ends or you ask for one), when a home loads and when a
/// setting changes, never on a timer. The panel reads Rows, Needs and the logs, and its buttons call the commands.
/// </summary>
internal sealed class CompanionWork
{
    private const int Cooking = 1700;

    private readonly SettingsBinding _settings;
    private readonly ModLog _log;
    private readonly CompanionToasts _toasts;
    private readonly WentLogOnDisk _disk;
    private readonly IReadOnlyDictionary<int, IChoreJob> _jobs;
    private readonly WorkPorts _ports;
    private readonly Pause _pause = new();
    private readonly FailedJobs _failed = new();
    private AskBook _asks = new();
    private string? _saveKey;

    public CompanionWork(SettingsBinding settings, ModLog log, CompanionToasts toasts, WentLogOnDisk disk, WentLog went, IEnumerable<IChoreJob> jobs, WorkPorts ports)
    {
        _settings = settings;
        _log = log;
        _toasts = toasts;
        _disk = disk;
        Went = went;
        _jobs = jobs.ToDictionary(job => job.ActionId);
        _ports = ports;
    }

    /// <summary>Raised after Up next, Needs you or the logs change, for the panel.</summary>
    public event Action? Changed;

    public WentLog Went { get; }

    public LastDone Last { get; } = new();

    /// <summary>Up next in the order she'll do it, as of the last check.</summary>
    public IReadOnlyList<UpNextRow> Rows { get; private set; } = Array.Empty<UpNextRow>();

    public IReadOnlyList<Need> Needs { get; private set; } = Array.Empty<Need>();

    public void Hook()
    {
        HerBrain.NextJob = Next;
        HerBrain.Thought += Refresh;
        JobRunner.Ended += OnEnded;
        GameCompanion.HomeLoaded += OnHomeLoaded;
        _settings.Changed += OnSettingChanged;
    }

    /// <summary>Checks every job that can show in Up next, sorts them, and rebuilds Needs you.</summary>
    public void Refresh()
    {
        if (GameTime.Read() is not { } clock) return;

        try
        {
            Check(clock.Day);
        }
        catch (Exception ex)
        {
            _log.WriteError($"checking her chores failed: {ex}");
        }

        Changed?.Invoke();
    }

    /// <summary>"until 16:20" while her chores are paused, else "".</summary>
    public string PausedFor(bool isChinese) => GameTime.Read() is { } clock ? _pause.Text(clock.Now, isChinese) : "";

    /// <summary>The "Last:" line of every job done at least once.</summary>
    public IReadOnlyDictionary<int, string> LastLines(bool isChinese) =>
        Last.Lines(GameTime.Read()?.Day ?? 0, isChinese);

    /// <summary>The click menu's rows that show only when there is something to do.</summary>
    public ClickMenuView Menu() => ClickMenu.From(Rows, Read("what Craft would make", _ports.Low, Array.Empty<ItemCount>()), Read("the shopping bags", _ports.BagCount, 0));

    /// <summary>Do it next on an Up next row. She finishes the job she is on first.</summary>
    public void DoNow(string key)
    {
        if (Rows.FirstOrDefault(row => row.Check.Key == key) is not { } row) return;

        _asks.Ask(key);
        _toasts.AskedNext(row.Check.What);
        AfterAsk();
    }

    /// <summary>Skip today. Skipping the job she is on stops it.</summary>
    public void Skip(string key)
    {
        _asks.Skip(key);

        if (JobRunner.Current?.Check.Key == key) JobRunner.Cancel();

        Refresh();
    }

    public void Unskip(string key)
    {
        _asks.Unskip(key);
        AfterAsk();
    }

    /// <summary>One of Cook a Meal's cards. The Cooking job reads the stat from the key and picks the dish.</summary>
    public void Cook(CookStat stat)
    {
        var isChinese = GameLanguage.IsChinese();
        var what = Word("cookMeal").Pick(isChinese);
        var where = PickerTexts.TabNames[Chores.Kitchen.Id].Pick(isChinese);
        var why = Word("kind." + stat).Pick(isChinese);

        _asks.AskExtra(new JobCheck(Cooking, CookKey(stat), JobState.Due, what, where, why));
        _toasts.AskedNext(what);
        AfterAsk();
    }

    /// <summary>Repair now, Harvest now, Craft what's low or Put the shopping bags away: every due row of that kind, in Up next order.</summary>
    public void Ask(AskKind kind)
    {
        var keys = ClickMenu.KeysFor(kind, Rows);

        if (keys.Count == 0) return;

        // The newest ask goes first, so asking from the back keeps them in Up next's order.
        foreach (var key in keys.Reverse()) _asks.Ask(key);

        _toasts.AskedNext(Rows.First(row => row.Check.Key == keys[0]).Check.What);
        AfterAsk();
    }

    /// <summary>Take a break or the Today tab's pause. The chore she is on stops now.</summary>
    public void Pause(PauseFor kind)
    {
        if (GameTime.Read() is not { } clock) return;

        _pause.Start(kind, clock.Now);
        JobRunner.Cancel();
        Refresh();
    }

    public void Resume()
    {
        _pause.Resume();
        AfterAsk();
    }

    /// <summary>The key of Cook a Meal's ask, which the Cooking job reads the stat back from ("1700:ask:Satiety").</summary>
    public static string CookKey(CookStat stat) => Cooking + ":ask:" + stat;

    private void AfterAsk()
    {
        Refresh();
        HerBrain.ThinkSoon();
    }

    private void Check(int day)
    {
        _asks.NewDay(day);

        if (GameCompanion.HerId == 0)
        {
            Rows = Array.Empty<UpNextRow>();
            Needs = Array.Empty<Need>();

            return;
        }

        var isChinese = GameLanguage.IsChinese();
        var shown = new List<JobCheck>();

        Rows = JobPicker.Order(_asks.Input(JobChecks(), JobRunner.Current?.Check.Key, _settings));
        shown.AddRange(Rows.Where(row => row.Group != UpNextGroup.Skipped).Select(row => row.Check));
        Needs = NeedsYou.From(shown, Read("the shopping bags", _ports.Stuck, Array.Empty<StuckInBag>()),
            Read("full storage", _ports.Full, Array.Empty<FullTag>()), _ports.JobIcon, isChinese);
        _toasts.NeedsYou(Needs, _ports.OpenTab);
    }

    /// <summary>The checks of every job that can show in Up next, plus the job she is on even when its own check no longer lists it.</summary>
    private List<JobCheck> JobChecks()
    {
        var current = JobRunner.Current;
        var checks = new List<JobCheck>();

        foreach (var job in _jobs.Values.Where(job => CanShow(job.ActionId, current)))
        {
            checks.AddRange(Read($"what job {job.ActionId} can do", () => job.Check(_settings), Array.Empty<JobCheck>()));
        }

        if (current is { } on && checks.All(check => check.Key != on.Check.Key)) checks.Add(on.Check);

        return checks;
    }

    /// <summary>A job can show in Up next when its tab and the job are on, it is the one she is on, or you asked for one of its rows.</summary>
    private bool CanShow(int actionId, (IChoreJob Job, JobCheck Check)? current)
    {
        var prefix = actionId + ":";

        if (current?.Job.ActionId == actionId) return true;
        if (_asks.AskedAt.Keys.Any(key => key.StartsWith(prefix, StringComparison.Ordinal))) return true;

        return IsOn(actionId);
    }

    private bool IsOn(int actionId) =>
        Chores.TryFind(actionId, out var tab, out _, out var jobIndex)
        && _settings.IsOn(Settings.EnabledOf(tab))
        && _settings.IsOn(Settings.EnabledOf(tab.Jobs[jobIndex]));

    /// <summary>Her brain asks this when she is free. Rows were just checked, since Thought comes first.</summary>
    private (IChoreJob Job, JobCheck Check)? Next()
    {
        if (GameTime.Read() is not { } clock || _pause.IsPausedAt(clock.Now)) return null;

        var runnable = Rows.Where(row => _jobs.ContainsKey(row.Check.ActionId)).ToList();

        return _failed.Next(runnable, clock.Now) is { } check ? (_jobs[check.ActionId], check) : null;
    }

    private void OnEnded(IChoreJob job, JobCheck check, JobOutcome outcome)
    {
        try
        {
            Record(job, check, outcome);
        }
        catch (Exception ex)
        {
            _log.WriteError($"noting how {check.Key} ended failed: {ex}");
        }

        Changed?.Invoke();
        HerBrain.ThinkSoon();
    }

    /// <summary>
    /// Uses up the ask, notes what went where and when it was last done, and tells you. A chore that failed is skipped
    /// for a game hour, unless it was stopped on purpose (you, a pause, a setting) or for a siege.
    /// </summary>
    private void Record(IChoreJob job, JobCheck check, JobOutcome outcome)
    {
        var clock = GameTime.Read() ?? (0, 0);
        var time = GameClock.Time(clock.Now);
        var isChinese = GameLanguage.IsChinese();

        _asks.Ended(check.Key);

        if (outcome.IsDone) _failed.Done(check.Key);
        else if (!IsOnPurpose(outcome.FailWhy)) _failed.Failed(check.Key, clock.Now);

        foreach (var entry in outcome.Went.Select(entry => entry with { Day = clock.Day, Time = time, ActionId = job.ActionId }))
        {
            Went.Add(entry);

            if (entry.Storage.Length == 0) _toasts.Bag(ItemText(entry, isChinese), entry.BagWhy, entry.Icon);
        }

        if (outcome.IsDone)
        {
            Last.Add(new DoneAt(job.ActionId, clock.Day, time, LastDone.DetailOf(outcome.Detail, outcome.Went, isChinese)));
            _toasts.JobDone(check.What, _ports.JobIcon(job.ActionId));
        }

        _disk.Save(Went, Last);
    }

    private void OnHomeLoaded()
    {
        var key = SaveSlot.CurrentKey();

        // Asks and the pause belong to the save being played; a trip away and back keeps them.
        if (key != _saveKey)
        {
            _saveKey = key;
            _asks = new AskBook();
            _pause.Resume();
        }

        _failed.Clear();
        _disk.Load(key, Went, Last);
        Refresh();
    }

    /// <summary>Turning off the chore she is on stops it, unless you asked for it. Every change can change what's due.</summary>
    private void OnSettingChanged(Setting setting)
    {
        if (JobRunner.Current is { } on && !_asks.AskedAt.ContainsKey(on.Check.Key) && !IsOn(on.Job.ActionId)) JobRunner.Cancel();

        Refresh();

        if (Chores.Tabs.Any(tab => tab.Section == setting.Section)) HerBrain.ThinkSoon();
    }

    private T Read<T>(string what, Func<T> read, T fallback)
    {
        try
        {
            return read();
        }
        catch (Exception ex)
        {
            _log.WriteError($"reading {what} failed: {ex}");

            return fallback;
        }
    }

    private static bool IsOnPurpose(string why) => Is(why, HerTexts.Stopped) || Is(why, HerTexts.Siege);

    private static bool Is(string why, Phrase phrase) => why == phrase.En || why == phrase.Zh;

    private static string ItemText(WentEntry entry, bool isChinese) =>
        entry.ItemId == 0 ? entry.What : PickerTexts.ItemCount.Say(isChinese, entry.What, entry.Count);

    private static Phrase Word(string key) => PanelTexts.Page.First(word => word.Key == key).Phrase;
}
