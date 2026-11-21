using System;
using System.Collections.Generic;
using Companionship.Core;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using GameCore.HotUpdate;

namespace Companionship.Adapters.Jobs;

/// <summary>
/// Water, button 1615. The game shows it on a dry planter (the Drought anomaly) and its action cures it. A dry planter
/// waits for the hour you picked.
/// </summary>
internal sealed class Water : PotButtonJob
{
    public Water(TaggedStorage storage) : base(1615, storage)
    {
    }

    protected override bool Needs(Pot pot) => (pot.Plant.AnomalyFlags & PlantAnomaly.Drought) != 0;

    protected override Phrase Why => FarmTexts.Dry;

    protected override PlantAnomaly? Cure => PlantAnomaly.Drought;

    protected override IReadOnlyCollection<string> Due(FarmScene scene, IReadOnlyList<string> needKeys, ISettings settings) =>
        FarmDue.IsWaterTime(settings.Choice(Settings.WaterWhen), FarmDue.HourOf(scene.Now)) ? needKeys : Array.Empty<string>();

    protected override string WaitWhy(FarmScene scene, ISettings settings) =>
        FarmTexts.WaterAt.Say(scene.IsChinese, FarmDue.WaterHour(settings.Choice(Settings.WaterWhen)));
}
