using Companionship.Core;

namespace Companionship.Adapters.Jobs;

/// <summary>
/// Advanced Repair: 500 durability for one repair kit. Doors have buttons 221, 2130 and 2136 (Door Repair Kit) and
/// windows 222 and 2128 (Window Repair Kit); each furniture shows one of them, picked by the game's conditions.
/// It keeps at least the number of kits set.
/// </summary>
internal sealed class AdvancedRepair : WornRepair
{
    public AdvancedRepair()
        : base(new WornRule(221, "kit", new[] { 221, 2130, 2136, 222, 2128 }, Settings.AdvancedRepairBelow, RepairPay.RewardSet, Settings.AdvancedRepairKeepAtLeast))
    {
    }
}
