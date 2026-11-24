using Companionship.Core;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using GameCore.HotUpdate;

namespace Companionship.Adapters.Jobs;

/// <summary>Remove Weeds, button 1614. The game shows it on a planter with the Weed anomaly and its action cures it.</summary>
internal sealed class RemoveWeeds : PotButtonJob
{
    public RemoveWeeds(TaggedStorage storage) : base(1614, storage)
    {
    }

    protected override bool Needs(Pot pot) => (pot.Plant.AnomalyFlags & PlantAnomaly.Weed) != 0;

    protected override Phrase Why => FarmTexts.Weeds;

    protected override PlantAnomaly? Cure => PlantAnomaly.Weed;
}
