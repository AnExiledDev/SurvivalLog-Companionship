using System.Collections.Generic;
using Companionship.Core;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;

namespace Companionship.Adapters.Jobs;

/// <summary>
/// Fertilize, button 1611, on a growing crop with no fertilizer. AE_AddFertilizer takes Capacity of the waiting
/// fertilizer and feeds the planter, and skips with a popup when there isn't enough. Daily fertilizer
/// (PlantComponent.IsDailyFertItem) goes through its own window and is left to you.
/// </summary>
internal sealed class Fertilize : ConfirmPotJob
{
    public Fertilize(TaggedStorage storage) : base(1611, storage)
    {
    }

    protected override bool Needs(Pot pot) =>
        FarmPicks.WantsFertilizer(pot.Plant.State == PlantState.Growing, pot.Plant.RejectsFertilizer(), pot.Plant.NeedsDailyFertilizer(), pot.Plant.FertItemConfigId);

    protected override Phrase Why => FarmTexts.NoFertilizerYet;

    protected override Phrase NoPickWhy => FarmTexts.NoFertilizer;

    protected override PotPick? Pick(FarmScene scene, Pot pot, ISettings settings)
    {
        var options = new List<FertilizerOption>();

        foreach (var row in GameFarm.ItemsIn(scene.Config, FarmPicks.FertilizerCategory))
        {
            if (PlantComponent.IsDailyFertItem(row)) continue;

            options.Add(new FertilizerOption(row.ID, row.TradeValue, GameFarm.Tagged(Storage, scene.Items, row.ID)));
        }

        var itemId = FarmPicks.Fertilizer(options, settings.Choice(Settings.FertilizeWhich), pot.Capacity, settings.Number(Settings.FertilizeKeepAtLeast));

        return itemId > 0 ? new PotPick(itemId, pot.Capacity, 0) : null;
    }

    protected override void Pend(Pot pot, PotPick pick) => pot.Plant.SetPendingFertWork(PlantFertWorkType.Fertilize, pick.ItemId);

    protected override bool IsPending(Pot pot, PotPick pick) =>
        pot.Plant.PendingFertWorkType == PlantFertWorkType.Fertilize && pot.Plant.PendingFertWorkItemConfigId == pick.ItemId;

    protected override void Unpend(Pot pot, PotPick pick) => pot.Plant.ClearPendingFertWork();

    protected override bool Took(Pot pot, PotPick pick) => pot.Plant.FertItemConfigId == pick.ItemId;

    protected override string Detail(PotPick pick) => "";
}
