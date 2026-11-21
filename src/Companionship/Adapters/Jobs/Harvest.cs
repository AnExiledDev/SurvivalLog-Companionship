using System.Collections.Generic;
using Companionship.Core;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using GameCore.HotUpdate;

namespace Companionship.Adapters.Jobs;

/// <summary>
/// Harvest, button 1617, on a ripe planter (PlantState.Mature). The game hands the crop to whoever leads, so
/// FarmHooks puts hers into tagged storage, and the Last line lists what went where.
/// </summary>
internal sealed class Harvest : PotButtonJob
{
    public Harvest(TaggedStorage storage) : base(1617, storage)
    {
    }

    protected override bool Needs(Pot pot) => pot.Plant.State == PlantState.Mature;

    protected override Phrase Why => FarmTexts.Ripe;

    protected override IReadOnlyCollection<string> Due(FarmScene scene, IReadOnlyList<string> needKeys, ISettings settings) =>
        OnceADayOr(Settings.HarvestWhen, scene, needKeys, settings);

    protected override IReadOnlyList<WentEntry> Went() => FarmHooks.TakeHarvested();

    protected override string Detail(bool isChinese, int day) => "";
}
