using System;
using System.Collections.Generic;
using System.Linq;
using Companionship.Core;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using GameCore.HotUpdate;

namespace Companionship.Adapters.Jobs;

/// <summary>
/// A planter job that is one press of a planter button: Water (1615), Remove Weeds (1614), Remove Pests (1613),
/// Harvest (1617) and Till (1618). The game shows each button only while the planter needs it, and the button's own
/// action does the work, so she walks to the planter and runs it. FarmHooks makes the game charge her instead of the
/// player while it runs.
/// </summary>
internal abstract class PotButtonJob : IChoreJob
{
    private const string PotWord = "pot";

    private readonly int _button;
    private readonly TaggedStorage _storage;
    private readonly FarmTally _tally = new();
    private readonly DailyPass _pass = new();

    protected PotButtonJob(int button, TaggedStorage storage)
    {
        _button = button;
        _storage = storage;
    }

    public int ActionId => _button;

    /// <summary>The planter needs this job now.</summary>
    protected abstract bool Needs(Pot pot);

    /// <summary>Why a planter that needs it is on the list.</summary>
    protected abstract Phrase Why { get; }

    /// <summary>The anomaly the button cures, for the item the game's cure takes. Null when the button cures nothing.</summary>
    protected virtual PlantAnomaly? Cure => null;

    /// <summary>The keys of the planters that are due now, out of the ones that need it. The rest wait.</summary>
    protected virtual IReadOnlyCollection<string> Due(FarmScene scene, IReadOnlyList<string> needKeys, ISettings settings) => needKeys;

    /// <summary>Why a planter that needs it isn't due yet.</summary>
    protected virtual string WaitWhy(FarmScene scene, ISettings settings) => FarmTexts.Tomorrow.Pick(scene.IsChinese);

    /// <summary>Where things went for one run. Most planter buttons move nothing.</summary>
    protected virtual IReadOnlyList<WentEntry> Went() => Array.Empty<WentEntry>();

    /// <summary>The Last line after a run that worked: how many planters today.</summary>
    protected virtual string Detail(bool isChinese, int day) => FarmTexts.Planters.Say(isChinese, _tally.Add(day));

    /// <summary>Puts back what the button's action left on a planter when the run didn't work. Most leave nothing.</summary>
    protected virtual void LeftOver(Pot pot)
    {
    }

    /// <summary>Once a day for every planter at once when the When setting says so, else as soon as they need it.</summary>
    protected IReadOnlyCollection<string> OnceADayOr(Setting when, FarmScene scene, IReadOnlyList<string> needKeys, ISettings settings) =>
        settings.Choice(when) == FarmDue.OnceADay ? _pass.Due(scene.Day, needKeys) : needKeys;

    public IReadOnlyList<JobCheck> Check(ISettings settings)
    {
        var checks = new List<JobCheck>();

        if (GameFarm.Scene() is not { } scene) return checks;

        var what = GameFarm.ButtonName(scene.Config, _button);
        var needy = new List<(Pot Pot, ButtonState Button, string Key)>();

        foreach (var pot in GameFarm.Pots(scene))
        {
            if (!Needs(pot) || !GameFarm.IsFree(scene, pot) || GameFarm.Button(scene, pot.Furniture, _button) is not { } button) continue;

            needy.Add((pot, button, GameFarm.Key(_button, PotWord, pot.Id)));
        }

        if (needy.Count == 0) return checks;

        var due = new HashSet<string>(Due(scene, needy.Select(entry => entry.Key).ToList(), settings), StringComparer.Ordinal);

        foreach (var (pot, button, key) in needy) checks.Add(CheckPot(scene, settings, pot, button, key, what, due.Contains(key)));

        return checks;
    }

    public JobPlan? Plan(JobCheck check, ISettings settings)
    {
        if (!GameFarm.TryId(check.Key, _button, PotWord, out var potId)) return null;

        if (GameFarm.Scene() is not { } scene || !CanStart(scene, potId)) return null;

        return new JobPlan(potId, _button) { OnArrive = () => GameFarm.Scene() is { } now && CanStart(now, potId) };
    }

    public JobOutcome Finish(JobCheck check, bool ranToEnd, ISettings settings)
    {
        var isChinese = GameLanguage.IsChinese();
        var potId = GameFarm.TryId(check.Key, _button, PotWord, out var id) ? id : 0;
        var shortOf = FarmHooks.TakeCureShort(potId);
        var went = Went();

        var scene = GameFarm.Scene();
        var pot = scene == null ? null : GameFarm.FindPot(scene, potId);

        if (ranToEnd && shortOf == 0 && scene != null && pot != null && !Needs(pot))
        {
            return new JobOutcome(true, went, "") { Detail = Detail(isChinese, scene.Day) };
        }

        if (pot != null) LeftOver(pot);

        var why = shortOf > 0 ? FarmTexts.ShortOf.Say(isChinese, GameFarm.ItemName(shortOf)) : ranToEnd ? FarmTexts.DidNotTake.Pick(isChinese) : "";

        return new JobOutcome(false, went, why);
    }

    /// <summary>
    /// One planter's row. A locked button waits with the game's reason. A cure the storage can't pay for waits on you.
    /// A planter that isn't due yet waits for its time.
    /// </summary>
    private JobCheck CheckPot(FarmScene scene, ISettings settings, Pot pot, ButtonState button, string key, string what, bool isDue)
    {
        var isChinese = scene.IsChinese;

        if (button.IsLocked)
        {
            var lockWhy = string.IsNullOrWhiteSpace(button.LockText) ? FarmTexts.Locked.Pick(isChinese) : button.LockText;

            return new JobCheck(_button, key, JobState.Waiting, what, pot.Where, lockWhy);
        }

        var shortItem = ShortCureItem(scene, pot);

        if (shortItem > 0)
        {
            var shortWhy = FarmTexts.ShortOf.Say(isChinese, GameFarm.ItemName(shortItem));

            return new JobCheck(_button, key, JobState.Waiting, what, pot.Where, shortWhy) { NeedsYou = true };
        }

        if (!isDue) return new JobCheck(_button, key, JobState.NotDue, what, pot.Where, WaitWhy(scene, settings));

        return new JobCheck(_button, key, JobState.Due, what, pot.Where, Why.Pick(isChinese));
    }

    /// <summary>
    /// The item the cure takes, when tagged storage holds less than the planter's share. 0 when it holds enough, or
    /// when she hasn't seen what the cure takes yet (the game only says when the cure runs).
    /// </summary>
    private int ShortCureItem(FarmScene scene, Pot pot)
    {
        if (Cure is not { } anomaly || FarmHooks.CureCost(anomaly) is not { } cost) return 0;

        var need = cost.Base * Math.Max(1, pot.Capacity);

        return GameFarm.Tagged(_storage, scene.Items, cost.ItemId) < need ? cost.ItemId : 0;
    }

    private bool CanStart(FarmScene scene, long potId)
    {
        if (GameFarm.FindPot(scene, potId) is not { } pot || !Needs(pot) || !GameFarm.IsFree(scene, pot)) return false;

        return GameFarm.Button(scene, pot.Furniture, _button) is { IsLocked: false };
    }
}
