using System.Collections.Generic;
using System.Linq;
using Companionship.Core;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using GameCore.HotUpdate;

namespace Companionship.Adapters.Jobs;

/// <summary>
/// Plant, button 1610, on an empty planter. The game's plant window lists seeds the way this does: Category 10 items
/// with a crop (Config_Item.Plant), not blocked in this build. A crop takes Size room, so a planter takes Capacity over
/// Size seeds. Same crop again needs to know what grew last, and the game forgets that at harvest, so she remembers
/// each planter's crop while it grows.
/// </summary>
internal sealed class Plant : ConfirmPotJob
{
    private readonly Dictionary<long, int> _lastCrop = new();

    public Plant(HomeStock storage) : base(GameFarm.PlantAction, storage)
    {
    }

    public override void OnSaveChanged() => _lastCrop.Clear();

    protected override bool Needs(Pot pot)
    {
        if (pot.Plant.PlantConfigId > 0) _lastCrop[pot.Id] = pot.Plant.PlantConfigId;

        return pot.Plant.State == PlantState.Idle;
    }

    protected override Phrase Why => FarmTexts.Empty;

    protected override string NoPickWhy(FarmScene scene, Pot pot, ISettings settings, bool isChinese) => FarmTexts.NoSeeds.Pick(isChinese);

    protected override PotPick? Pick(FarmScene scene, Pot pot, ISettings settings)
    {
        var seeds = GameFarm.ItemsIn(scene.Config, FarmPicks.SeedCategory).Where(row => row.Plant > 0).ToList();
        var lastSeed = _lastCrop.TryGetValue(pot.Id, out var crop) ? seeds.FirstOrDefault(row => row.Plant == crop)?.ID ?? 0 : 0;
        var order = FarmPicks.SeedOrder(settings.Choice(Settings.PlantWhat), lastSeed, settings.Ids(Settings.PlantList));
        var options = new List<SeedOption>();

        foreach (var seedId in order)
        {
            if (seeds.FirstOrDefault(row => row.ID == seedId) is not { } seed) continue;

            var size = scene.Config.Get_Config_Plant(seed.Plant)?.Size ?? 0;

            options.Add(new SeedOption(seedId, size, GameFarm.Tagged(Storage, scene.Items, seedId)));
        }

        if (FarmPicks.Seed(options, pot.Capacity, settings.Number(Settings.PlantKeepAtLeast)) is not { } pick) return null;

        var plantId = seeds.First(row => row.ID == pick.SeedId).Plant;

        return new PotPick(pick.SeedId, pick.Count, plantId);
    }

    protected override void Pend(Pot pot, PotPick pick) => pot.Plant.SetPendingPlant(pick.PlantId, pick.Count, 0, pick.ItemId);

    protected override bool IsPending(Pot pot, PotPick pick) =>
        pot.Plant.IsPendingPlant && pot.Plant.PendingSeedItemConfigId == pick.ItemId && pot.Plant.PendingSeedCount == pick.Count;

    protected override void Unpend(Pot pot, PotPick pick) => pot.Plant.ClearPending();

    protected override bool Took(Pot pot, PotPick pick) => pot.Plant.State != PlantState.Idle && pot.Plant.PlantConfigId == pick.PlantId;

    protected override string Detail(PotPick pick) => GameFarm.ItemName(pick.ItemId);
}
