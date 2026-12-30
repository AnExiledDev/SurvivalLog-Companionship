using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Companionship.Core;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using GameCore.HotUpdate.StrangerTrade;

namespace Companionship.Adapters.Jobs;

/// <summary>
/// Clean the Pens. One manure is one Basic Fertilizer, as when the player cleans (Furniture.OnHusbandryCleanDung), but it
/// goes to tagged storage. What has no room stays in the pen.
/// </summary>
internal sealed class CleanPens : PenJob
{
    public CleanPens(TaggedStorage storage) : base(storage) { }

    public override int ActionId => OwnJobs.CleanPens;

    protected override Look LookAt(Pen pen, ISettings settings)
    {
        var animals = pen.Animals;
        var isChinese = pen.Scene.IsChinese;
        var cap = pen.Furniture.GetHusbandryTroughCap(animals);

        if (PenDue.IsDirty(animals.Dung, pen.Tidy, settings.Choice(Settings.CleanPensWhen))) return new Look(JobState.Due, PenTexts.Manure.Say(isChinese, animals.Dung));

        if (PenDue.IsTroughDue(animals.TroughDung, cap, settings.Number(Settings.CleanPensTroughAt))) return new Look(JobState.Due, PenTexts.Trough.Say(isChinese, animals.TroughDung, cap));

        if (animals.Dung > 0) return new Look(JobState.NotDue, PenTexts.Manure.Say(isChinese, animals.Dung));

        return new Look(JobState.NotDue, animals.TroughDung > 0 ? PenTexts.Trough.Say(isChinese, animals.TroughDung, cap) : PenTexts.Clean.Pick(isChinese));
    }

    protected override void Work(Pen pen, ISettings settings)
    {
        var animals = pen.Animals;
        var made = Make(pen, HusbandryRules.DungItemId, animals.Dung + animals.TroughDung, settings);

        if (made <= 0) return;

        var fromFloor = Math.Min(made, animals.Dung);

        animals.Dung -= fromFloor;
        animals.TroughDung = Math.Max(0, animals.TroughDung - (made - fromFloor));
        PlanCardSuppRules.OnHusbandryDungCleaned();
        pen.Furniture.NotifyHusbandryUpdated();
    }
}

/// <summary>
/// Feed the Animals. A pen whose food lasts fewer days than picked gets food its animals eat, by the rules its trough
/// has for the player (HusbandryRules.IsTroughAccepted and the food value the pen counts).
/// </summary>
internal sealed class FeedPens : PenJob
{
    public FeedPens(TaggedStorage storage) : base(storage) { }

    public override int ActionId => OwnJobs.FeedPens;

    protected override Look LookAt(Pen pen, ISettings settings)
    {
        var isChinese = pen.Scene.IsChinese;
        var need = pen.Furniture.HusbandryFoodNeed(pen.Animals);

        if (need <= 0) return new Look(JobState.NotDue, PenTexts.NoAnimals.Pick(isChinese));

        var days = PenDue.FoodDays(Pool(pen), need);

        if (days >= settings.Number(Settings.FeedPensDays)) return new Look(JobState.NotDue, Days(PenTexts.FoodFine, days, isChinese));

        if (Food(pen, settings).Count == 0) return new Look(JobState.Waiting, None(settings).Pick(isChinese), true);

        return new Look(JobState.Due, Days(PenTexts.FoodLow, days, isChinese));
    }

    protected override void Work(Pen pen, ISettings settings)
    {
        var need = pen.Furniture.HusbandryFoodNeed(pen.Animals);
        var before = PenDue.FoodDays(Pool(pen), need);
        var short_ = PenDue.FoodShort(Pool(pen), need, settings.Number(Settings.FeedPensDays));
        var picked = short_ > 0 ? HouseDue.PickFood(Food(pen, settings), short_, settings.Choice(Settings.FeedPensFood)) : Array.Empty<RatFood>();

        Why = (picked.Count == 0 ? None(settings) : HouseTexts.TookNothing).Pick(pen.Scene.IsChinese);

        foreach (var stack in picked)
        {
            var count = GamePens.MoveInto(pen.Scene, stack.ItemId, stack.OwnerId, pen.Id);

            if (count > 0) WentWhere.Add(GamePens.Went(new PenTarget(pen.Id, pen.Name, ""), stack.ItemConfigId, count));
        }

        if (WentWhere.Count == 0) return;

        pen.Furniture.OnHusbandryFoodChanged();
        Detail = PenTexts.Fed.Say(pen.Scene.IsChinese, pen.Name, Short(before), Short(PenDue.FoodDays(Pool(pen), need)));
    }

    private static ExiledToolkit.Kit.Phrase None(ISettings settings) => settings.IsOn(Settings.FeedPensFeedOnly) ? PenTexts.NoFeed : PenTexts.NoFood;

    private static float Pool(Pen pen) => pen.Furniture.GetHusbandryFoodPool(Furniture.HusbandryActiveKind(pen.Animals));

    private static string Short(float days) => days.ToString("0.#", CultureInfo.InvariantCulture);

    /// <summary>What she may put in this pen's trough. Animal feed counts from any tagged storage, other food only from storage tagged for food.</summary>
    private List<RatFood> Food(Pen pen, ISettings settings)
    {
        var scene = pen.Scene;
        var kind = Furniture.HusbandryActiveKind(pen.Animals);
        var isFeedOnly = settings.IsOn(Settings.FeedPensFeedOnly);
        var food = new List<RatFood>();

        foreach (var (owner, isFood) in GamePens.FoodStorages(scene, Storage))
        {
            foreach (var item in GameHouse.Held(scene.Items, owner))
            {
                if (GameFarm.ItemRow(scene.Config, item.ItemConfigId) is not { } row) continue;

                if (!GamePens.IsFeed(row) && (isFeedOnly || !isFood)) continue;

                if (!HusbandryRules.IsTroughAccepted(pen.Config, row, kind) || !GamePens.IsSpare(scene, item, row)) continue;

                // The game gives the food value of one item, with all the uses it has left.
                var each = Furniture.GetHusbandryEdibleSatiety(item, kind);

                if (each > 0) food.Add(new RatFood(item.InstanceId, owner, row.ID, item.ItemCount, each, GamePens.DaysLeft(scene, item, row), row.TradeValue));
            }
        }

        return food;
    }
}

/// <summary>Collect Eggs and Down. Down is made straight in tagged storage, since the game only gives it to the player.</summary>
internal sealed class CollectEggs : PenJob
{
    public CollectEggs(TaggedStorage storage) : base(storage) { }

    public override int ActionId => OwnJobs.CollectEggs;

    protected override Look LookAt(Pen pen, ISettings settings)
    {
        var isChinese = pen.Scene.IsChinese;
        var eggs = Math.Max(0, Eggs(pen) - settings.Number(Settings.EggsLeave));

        if (eggs > 0) return new Look(JobState.Due, PenTexts.EggsReady.Say(isChinese, eggs));

        if (settings.IsOn(Settings.EggsDown) && Down(pen) > 0) return new Look(JobState.Due, PenTexts.DownReady.Say(isChinese, GameHouse.ItemName(pen.Animals.DownItem), Down(pen)));

        return new Look(JobState.NotDue, PenTexts.NothingToCollect.Pick(isChinese));
    }

    protected override void Work(Pen pen, ISettings settings)
    {
        TakeEggs(pen, settings);

        if (!settings.IsOn(Settings.EggsDown) || Down(pen) <= 0) return;

        var made = Make(pen, pen.Animals.DownItem, Down(pen), settings);

        if (made <= 0) return;

        pen.Animals.DownCount = Math.Max(0, pen.Animals.DownCount - made);
        pen.Furniture.NotifyHusbandryUpdated();
    }

    /// <summary>Newest first, so the ones she leaves are the ones closest to hatching.</summary>
    private void TakeEggs(Pen pen, ISettings settings)
    {
        for (var i = Eggs(pen) - 1; i >= settings.Number(Settings.EggsLeave); i--)
        {
            var itemId = pen.Animals.GetEggs()[i].ItemId;

            if (GamePens.Target(pen.Scene, Storage, itemId, settings, out var why) is not { } target)
            {
                Why = why;

                continue;
            }

            pen.Furniture.OnHusbandryPickEgg(i, target.OwnerId);

            if (Eggs(pen) > i) return;

            Record(pen, target, itemId);
        }
    }

    private static int Eggs(Pen pen) => pen.Animals.GetEggs()?.Count ?? 0;

    private static int Down(Pen pen) => pen.Animals.DownItem > 0 ? pen.Animals.DownCount : 0;
}

/// <summary>Treat Sick Animals, with the medicine for each sickness or Veterinary Medicine, one use for each animal.</summary>
internal sealed class TreatSick : PenJob
{
    public TreatSick(TaggedStorage storage) : base(storage) { }

    public override int ActionId => OwnJobs.TreatSick;

    protected override Look LookAt(Pen pen, ISettings settings)
    {
        var isChinese = pen.Scene.IsChinese;
        var sick = Sick(pen, settings);

        if (sick.Count == 0) return new Look(JobState.NotDue, PenTexts.NoneSick.Pick(isChinese));

        if (!sick.Any(animal => Medicine(pen, animal.Sick) != 0)) return new Look(JobState.Waiting, PenTexts.NoMedicine.Pick(isChinese), true);

        return new Look(JobState.Due, PenTexts.SickNow.Say(isChinese, sick.Count));
    }

    protected override void Work(Pen pen, ISettings settings)
    {
        var isChinese = pen.Scene.IsChinese;
        var treated = 0;

        Why = PenTexts.NoMedicine.Pick(isChinese);

        foreach (var animal in Sick(pen, settings))
        {
            var medicine = Medicine(pen, animal.Sick);

            if (medicine == 0) continue;

            pen.Furniture.OnHusbandryPutItem(medicine, animal.Uid);

            if (animal.Sick == 0) treated++;
        }

        if (treated > 0) Detail = PenTexts.Treated.Say(isChinese, treated, pen.Name);
    }

    private static List<HusbandryAnimal> Sick(Pen pen, ISettings settings) =>
        GamePens.Living(pen).Where(animal => PenDue.IsSickEnough(animal.Sick, settings.Choice(Settings.TreatWhich))).ToList();

    /// <summary>The stack of medicine to use, 0 when there is none. Expired medicine is left alone.</summary>
    private long Medicine(Pen pen, int sick)
    {
        foreach (var itemId in PenDue.Cures(sick))
        {
            if (GameFarm.ItemRow(pen.Scene.Config, itemId) is not { } row) continue;

            foreach (var place in GameFarm.PlacesWith(Storage, itemId))
            {
                var stack = GameHouse.Held(pen.Scene.Items, place.OwnerId).FirstOrDefault(item => item.ItemConfigId == itemId && GamePens.DaysLeft(pen.Scene, item, row) > 0);

                if (stack != null) return stack.InstanceId;
            }
        }

        return 0;
    }
}

/// <summary>Disinfect the Pens. One use of Disinfectant Spray keeps a pen disinfected for 3 days.</summary>
internal sealed class DisinfectPens : PenJob
{
    private const int DirtyTier = 1;

    public DisinfectPens(TaggedStorage storage) : base(storage) { }

    public override int ActionId => OwnJobs.DisinfectPens;

    protected override Look LookAt(Pen pen, ISettings settings)
    {
        var isChinese = pen.Scene.IsChinese;
        var living = GamePens.Living(pen);

        if (living.Count == 0) return new Look(JobState.NotDue, PenTexts.NoAnimals.Pick(isChinese));

        if (pen.Animals.DisinfectDays > 0) return new Look(JobState.NotDue, Days(PenTexts.DisinfectedFor, pen.Animals.DisinfectDays, isChinese));

        var isAtRisk = pen.Tidy >= DirtyTier || living.Any(animal => animal.Sick > 0);

        if (!PenDue.IsDisinfectDue(pen.Animals.DisinfectDays, isAtRisk, settings.Choice(Settings.DisinfectPensWhen))) return new Look(JobState.NotDue, PenTexts.NoRisk.Pick(isChinese));

        return Spray(pen, settings) == 0
            ? new Look(JobState.Waiting, NoSpray(isChinese), true)
            : new Look(JobState.Due, PenTexts.NotDisinfected.Pick(isChinese));
    }

    protected override void Work(Pen pen, ISettings settings)
    {
        var isChinese = pen.Scene.IsChinese;
        var spray = Spray(pen, settings);

        Why = NoSpray(isChinese);

        // Someone may have sprayed it on her way there. A second use would be wasted.
        if (spray == 0 || pen.Animals.DisinfectDays > 0) return;

        pen.Furniture.OnHusbandryPutItem(spray, 0);

        if (pen.Animals.DisinfectDays > 0) Detail = PenTexts.Disinfected.Say(isChinese, pen.Name);
    }

    private static string NoSpray(bool isChinese) => PenTexts.NoSpray.Say(isChinese, GameHouse.ItemName(HusbandryRules.Disinfectant));

    /// <summary>The can to use, the one with the fewest uses left first. 0 when only the ones to keep are left.</summary>
    private long Spray(Pen pen, ISettings settings)
    {
        var cans = GameFarm.PlacesWith(Storage, HusbandryRules.Disinfectant)
            .SelectMany(place => GameHouse.Held(pen.Scene.Items, place.OwnerId))
            .Where(item => item.ItemConfigId == HusbandryRules.Disinfectant)
            .ToList();

        if (cans.Count <= settings.Number(Settings.DisinfectPensKeep) || GameFarm.ItemRow(pen.Scene.Config, HusbandryRules.Disinfectant) is not { } row) return 0;

        // A full can has no use count of its own, so ask the game how many uses are left.
        return cans.OrderBy(item => ItemValueDisplayHelper.GetEffectiveRemainingUses(item, row)).First().InstanceId;
    }
}

/// <summary>Remove Dead Animals. The bodies keep the freshness they have, and go to storage tagged for meat or fish.</summary>
internal sealed class RemoveDead : PenJob
{
    public RemoveDead(TaggedStorage storage) : base(storage) { }

    public override int ActionId => OwnJobs.RemoveDead;

    protected override Look LookAt(Pen pen, ISettings settings)
    {
        var dead = GamePens.Dead(pen).Count;

        return dead > 0 ? new Look(JobState.Due, PenTexts.DeadIn.Say(pen.Scene.IsChinese, dead)) : new Look(JobState.NotDue, PenTexts.NoDead.Pick(pen.Scene.IsChinese));
    }

    protected override void Work(Pen pen, ISettings settings)
    {
        foreach (var (uid, itemId) in GamePens.Dead(pen).Select(corpse => (corpse.Uid, corpse.ItemId)).ToList()) TakeOut(pen, uid, itemId, settings);
    }
}

/// <summary>Take Out Grown Animals, alive, down to the number to leave of each kind. One marked Keep never leaves.</summary>
internal sealed class TakeOutGrown : PenJob
{
    public TakeOutGrown(TaggedStorage storage) : base(storage) { }

    public override int ActionId => OwnJobs.TakeOutGrown;

    protected override Look LookAt(Pen pen, ISettings settings)
    {
        var isChinese = pen.Scene.IsChinese;
        var grown = Ready(pen, settings).Count;

        if (grown > 0) return new Look(JobState.Due, PenTexts.GrownReady.Say(isChinese, grown));

        var young = settings.IsOn(Settings.GrownNewborns) ? Waiting(pen) : 0;

        return young > 0 ? new Look(JobState.Due, PenTexts.YoungWaiting.Say(isChinese, young)) : new Look(JobState.NotDue, PenTexts.NoGrown.Pick(isChinese));
    }

    protected override void Work(Pen pen, ISettings settings)
    {
        foreach (var uid in Ready(pen, settings))
        {
            if (pen.Animals.FindAnimal(uid) is { } animal) TakeOut(pen, uid, animal.ItemId, settings);
        }

        if (settings.IsOn(Settings.GrownNewborns)) TakeYoung(pen, settings);
    }

    private void TakeYoung(Pen pen, ISettings settings)
    {
        for (var left = Waiting(pen); left > 0; left = Waiting(pen))
        {
            var itemId = pen.Animals.GetPending()[0].ItemId;

            if (GamePens.Target(pen.Scene, Storage, itemId, settings, out var why) is not { } target)
            {
                Why = why;

                return;
            }

            pen.Furniture.OnHusbandryClaimPending(target.OwnerId);

            if (Waiting(pen) >= left) return;

            Record(pen, target, itemId);
        }
    }

    private static int Waiting(Pen pen) => pen.Animals.GetPending()?.Count ?? 0;

    private static IReadOnlyList<int> Ready(Pen pen, ISettings settings) => PenDue.TakeOut(
        GamePens.Living(pen).Where(animal => animal.Adult).Select(animal =>
            new GrownAnimal(animal.Uid, pen.Scene.Config.FindHusbandryByLiveItem(animal.ItemId)?.ID ?? 0, animal.LifeDays, animal.Keep, animal.Sick > 0)),
        settings.Number(Settings.GrownLeave));
}
