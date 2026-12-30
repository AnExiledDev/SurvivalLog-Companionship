using System.Collections.Generic;
using System.Linq;
using Companionship.Core;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;

namespace Companionship.Adapters.Jobs;

/// <summary>
/// A chore she does at a pen. Every pen at home is one row. The pen's only button opens its panel, so she walks to it
/// and the work happens in code when she gets there.
/// </summary>
internal abstract class PenJob : IChoreJob
{
    private const string Kind = "pen";

    protected readonly TaggedStorage Storage;
    protected readonly List<WentEntry> WentWhere = new();

    /// <summary>What the card says after the job. A job that moves nothing sets it when it worked.</summary>
    protected string Detail = "";

    /// <summary>Why something couldn't be done, "" when nothing got in the way.</summary>
    protected string Why = "";

    protected PenJob(TaggedStorage storage) => Storage = storage;

    public abstract int ActionId { get; }

    /// <summary>What a pen looks like to this job now.</summary>
    protected readonly record struct Look(JobState State, string Why, bool NeedsYou = false);

    protected abstract Look LookAt(Pen pen, ISettings settings);

    protected abstract void Work(Pen pen, ISettings settings);

    public IReadOnlyList<JobCheck> Check(ISettings settings)
    {
        var rows = new List<JobCheck>();

        if (GameHouse.Scene() is not { } scene) return rows;

        foreach (var pen in GamePens.Pens(scene))
        {
            if (GameHouse.Button(scene, pen.Furniture, GamePens.PenButton) is not { } button) continue;

            var look = LookAt(pen, settings);

            if (look.State == JobState.Due && button.IsLocked) look = new Look(JobState.Waiting, button.LockText.Length > 0 ? button.LockText : RepairTexts.NotNow.Pick(scene.IsChinese));

            rows.Add(new JobCheck(ActionId, GameHouse.Key(ActionId, Kind, pen.Id), look.State, GameLooks.JobName(ActionId), pen.Name, look.Why) { NeedsYou = look.NeedsYou });
        }

        return rows;
    }

    public JobPlan? Plan(JobCheck check, ISettings settings)
    {
        if (GameHouse.Scene() is not { } scene || !GameHouse.TryId(check.Key, ActionId, Kind, out var id) || GamePens.Find(scene, id) is not { } pen) return null;

        if (GameHouse.Button(scene, pen.Furniture, GamePens.PenButton) is not { IsLocked: false }) return null;

        WentWhere.Clear();
        Detail = "";
        Why = "";

        return new JobPlan(id, GamePens.PenButton) { OnArrive = () => Arrive(id, settings) };
    }

    public JobOutcome Finish(JobCheck check, bool ranToEnd, ISettings settings)
    {
        var went = WentWhere.ToList();

        WentWhere.Clear();

        if (went.Count == 0 && Detail.Length == 0) return new JobOutcome(false, went, Why.Length > 0 ? Why : HerTexts.Error.Pick(GameLanguage.IsChinese()));

        return new JobOutcome(true, went, "") { Detail = Detail };
    }

    /// <summary>Does the work and returns false so the panel never opens. The pen may have changed on her way there.</summary>
    private bool Arrive(long id, ISettings settings)
    {
        if (GameHouse.Scene() is { } scene && GamePens.Find(scene, id) is { } pen) Work(pen, settings);

        return false;
    }

    /// <summary>Makes count of an item in tagged storage and returns how many were made.</summary>
    protected int Make(Pen pen, int itemId, int count, ISettings settings)
    {
        var result = Storage.Add(itemId, count, GameHouse.NoRoom(settings));

        WentWhere.AddRange(GameHouse.Went(result, itemId, pen.Scene.IsChinese));

        if (result.Reason != ExiledToolkit.TaggedPut.Reason.None) Why = GameHouse.Why(result.Reason, pen.Scene.IsChinese);

        return result.Count(ExiledToolkit.TaggedPut.Where.Stored) + result.Count(ExiledToolkit.TaggedPut.Where.ShoppingBag);
    }

    /// <summary>Takes one animal or body out of the pen into storage. False when it stayed.</summary>
    protected bool TakeOut(Pen pen, int uid, int itemId, ISettings settings)
    {
        if (GamePens.Target(pen.Scene, Storage, itemId, settings, out var why) is not { } target)
        {
            Why = why;

            return false;
        }

        pen.Furniture.OnHusbandryTakeOutTo(uid, -1, -1, target.OwnerId);

        if (pen.Animals.FindAnimal(uid) != null || pen.Animals.FindCorpse(uid) != null) return false;

        Record(pen, target, itemId);

        return true;
    }

    /// <summary>Notes one more of an item in a storage, on the same line as the others that went there.</summary>
    protected void Record(Pen pen, PenTarget target, int itemId)
    {
        var at = WentWhere.FindIndex(went => went.ItemId == itemId && went.Storage == target.Name && went.BagWhy == target.BagWhy);

        if (at < 0) WentWhere.Add(GamePens.Went(target, itemId, 1));
        else WentWhere[at] = WentWhere[at] with { Count = WentWhere[at].Count + 1 };

        if (target.BagWhy.Length > 0) GamePens.RefreshBags(pen.Scene);
    }

    /// <summary>A line with a number of days in it, to one decimal.</summary>
    protected static string Days(Counted line, float days, bool isChinese) => line.SayAmount(isChinese, System.Math.Max(0, days), 1);
}
