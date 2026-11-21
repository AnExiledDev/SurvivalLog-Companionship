using System;
using System.Collections.Generic;
using Companionship.Core;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;

namespace Companionship.Adapters.Jobs;

/// <summary>
/// Till and Reset Soil, button 1618. The game shows it only on a planter whose soil is worn out (PlantState.Poor).
/// Its action marks the planter for tilling when it starts and tills it at the end, with no window in between.
/// With Only ones I pick, the planters show as not due, because the panel has no way to pick one yet.
/// </summary>
internal sealed class TillSoil : PotButtonJob
{
    private const string OnlyEmptyOnes = "OnlyEmptyOnes";

    public TillSoil(TaggedStorage storage) : base(1618, storage)
    {
    }

    protected override bool Needs(Pot pot) => pot.Plant.State == PlantState.Poor;

    protected override Phrase Why => FarmTexts.WornOut;

    protected override IReadOnlyCollection<string> Due(FarmScene scene, IReadOnlyList<string> needKeys, ISettings settings) =>
        settings.Choice(Settings.TillWhich) == OnlyEmptyOnes ? needKeys : Array.Empty<string>();

    protected override string WaitWhy(FarmScene scene, ISettings settings) => FarmTexts.WornOut.Pick(scene.IsChinese);

    /// <summary>A till that stopped part way leaves the planter marked, and a marked planter is never free again.</summary>
    protected override void LeftOver(Pot pot)
    {
        if (pot.Plant.PendingFertWorkType == PlantFertWorkType.TillSoil) pot.Plant.ClearPendingFertWork();
    }
}
