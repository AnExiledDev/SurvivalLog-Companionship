using System.Collections.Generic;
using Companionship.Core;
using ExiledToolkit;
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
    private readonly TaggedStorage _storage;

    public Harvest(TaggedStorage storage) : base(1617, storage) => _storage = storage;

    protected override bool Needs(Pot pot) => pot.Plant.State == PlantState.Mature;

    protected override Phrase Why => FarmTexts.Ripe;

    /// <summary>With StorageNoRoom on WaitForRoom, a ripe plant stays where it is until a tagged storage has room for what it gives.</summary>
    protected override string? Blocked(FarmScene scene, Pot pot, ISettings settings)
    {
        if (StockWent.NoRoom(settings.Choice(Settings.StorageNoRoom)) != TaggedPut.NoRoom.WaitForRoom) return null;

        var crop = GameFarm.CropOf(scene.Config, pot.Plant.PlantConfigId);

        return crop == 0 || GameFarm.HasRoom(_storage, scene, crop) ? null : FarmTexts.NoRoomFor.Say(scene.IsChinese, GameFarm.ItemName(crop));
    }

    protected override IReadOnlyList<WentEntry> Went() => FarmHooks.TakeHarvested();

    protected override string Detail(bool isChinese, int day) => "";
}
