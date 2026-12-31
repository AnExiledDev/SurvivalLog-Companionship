using System;
using System.Collections.Generic;
using System.Linq;
using Companionship.Core;
using ExiledToolkit.Game;
using GameCore.HotUpdate.Battle.Logic;

namespace Companionship.Adapters.Jobs;

/// <summary>
/// Repair Workbench, Stairs and Entrance: the one-time fixes of the home. Each button shows only while its thing is
/// broken (event tags FixWorkDesk, TAG_STAIRS_BROKEN and TAG_CELLAR_BLOCKED), so a shown button is a fix to do and a
/// button that went away after her action is a fix that took. The workbench (220) takes 2 Scrap Metal; the stairs
/// (1730) and the cellar entrance (1731) cost only stamina.
/// </summary>
internal sealed class RepairFixtures : IChoreJob
{
    private const int Workbench = 220;
    private const int Stairs = 1730;
    private const int Entrance = 1731;

    private static readonly (int Button, string Kind)[] Fixtures = { (Workbench, "bench"), (Stairs, "stairs"), (Entrance, "entrance") };

    /// <summary>The fixes she finished this session, by key: the name and the game day. Lost on reload, then shown as plain Done.</summary>
    private readonly Dictionary<string, (string Name, int Day)> _done = new();

    private readonly Dictionary<string, string> _started = new();

    public int ActionId => Workbench;

    public IReadOnlyList<JobCheck> Check(ISettings settings) => GameHouse.Scene() is { } scene ? Rows(scene) : Array.Empty<JobCheck>();

    public JobPlan? Plan(JobCheck check, ISettings settings)
    {
        if (GameHouse.Scene() is not { } scene || Find(scene, check.Key) is not { } found) return null;

        if (GameHouse.Button(scene, found.Furniture, found.Button) is not { IsLocked: false }) return null;

        _started[check.Key] = GameHouse.Name(scene, found.Furniture);

        return new JobPlan(found.Furniture.InstanceId, found.Button);
    }

    public JobOutcome Finish(JobCheck check, bool ranToEnd, ISettings settings)
    {
        var isChinese = GameLanguage.IsChinese();
        var hasStart = _started.Remove(check.Key, out var name);

        if (!ranToEnd) return new JobOutcome(false, Array.Empty<WentEntry>(), HerTexts.Interrupted.Pick(isChinese));

        if (!hasStart || IsStillBroken(check.Key)) return new JobOutcome(false, Array.Empty<WentEntry>(), RepairTexts.DidNotTake.Pick(isChinese));

        _done[check.Key] = (name ?? "", GameTime.Read()?.Day ?? 0);

        return new JobOutcome(true, Array.Empty<WentEntry>(), "") { Detail = RepairTexts.FixedThing.Say(isChinese, name ?? "") };
    }

    /// <summary>
    /// The Repairs tab's list: every fix still to do with what it waits for, then the ones she did with the day. The
    /// panel reads this as PanelParts.Fixes. A fix that broke again shows only as to do.
    /// </summary>
    public IReadOnlyList<FixView> Fixes(bool isChinese)
    {
        if (GameHouse.Scene() is not { } scene) return Array.Empty<FixView>();

        var rows = Rows(scene);
        var fixes = rows.Select(row => RepairDue.Fix(row.Where, true, 0, row.State == JobState.Waiting ? row.Why : "", isChinese)).ToList();
        var done = _done.Where(entry => rows.All(row => row.Key != entry.Key)).Select(entry => entry.Value);

        fixes.AddRange(done.Select(fix => RepairDue.Fix(fix.Name, false, fix.Day, "", isChinese)));

        return fixes;
    }

    public void OnSaveChanged() => _done.Clear();

    private static IReadOnlyList<JobCheck> Rows(HomeScene scene)
    {
        var rows = new List<JobCheck>();

        foreach (var (button, kind) in Fixtures)
        {
            foreach (var furniture in GameHouse.WithButton(scene, button))
            {
                if (Row(scene, furniture, button, kind) is { } row) rows.Add(row);
            }
        }

        return rows;
    }

    private static JobCheck? Row(HomeScene scene, Furniture furniture, int button, string kind)
    {
        if (GameHouse.Button(scene, furniture, button) is not { } state) return null;

        var key = GameHouse.Key(Workbench, kind, furniture.InstanceId);
        var what = GameHouse.ButtonName(scene, button);
        var where = GameHouse.Name(scene, furniture);
        var isChinese = scene.IsChinese;
        var cost = GameRepairs.Cost(scene, button);

        if (!GameRepairs.CanPay(scene, button)) return new JobCheck(Workbench, key, JobState.Waiting, what, where, GameRepairs.NeedsText(cost, isChinese)) { NeedsYou = true };

        if (state.IsLocked)
        {
            var why = state.LockText.Length > 0 ? state.LockText : RepairTexts.NotNow.Pick(isChinese);

            return new JobCheck(Workbench, key, JobState.Waiting, what, where, why);
        }

        return new JobCheck(Workbench, key, JobState.Due, what, where, RepairTexts.Broken.Pick(isChinese));
    }

    private bool IsStillBroken(string key) =>
        GameHouse.Scene() is { } scene && Find(scene, key) is { } found && GameHouse.Button(scene, found.Furniture, found.Button) != null;

    private static (Furniture Furniture, int Button)? Find(HomeScene scene, string key)
    {
        foreach (var (button, kind) in Fixtures)
        {
            if (!GameHouse.TryId(key, Workbench, kind, out var id)) continue;

            return GameHouse.Find(scene, id, button) is { } furniture ? (furniture, button) : null;
        }

        return null;
    }
}
