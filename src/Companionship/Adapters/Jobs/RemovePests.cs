using System.Collections.Generic;
using Companionship.Core;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using GameCore.HotUpdate;

namespace Companionship.Adapters.Jobs;

/// <summary>Remove Pests, button 1613. The game shows it on a planter with the Pest anomaly and its action cures it.</summary>
internal sealed class RemovePests : PotButtonJob
{
    public RemovePests(TaggedStorage storage) : base(1613, storage)
    {
    }

    protected override bool Needs(Pot pot) => (pot.Plant.AnomalyFlags & PlantAnomaly.Pest) != 0;

    protected override Phrase Why => FarmTexts.Pests;

    protected override PlantAnomaly? Cure => PlantAnomaly.Pest;

    protected override IReadOnlyCollection<string> Due(FarmScene scene, IReadOnlyList<string> needKeys, ISettings settings) =>
        OnceADayOr(Settings.PestsWhen, scene, needKeys, settings);
}
