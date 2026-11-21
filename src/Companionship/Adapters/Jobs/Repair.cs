using Companionship.Core;

namespace Companionship.Adapters.Jobs;

/// <summary>
/// Repair, button 9121 on a defense such as sandbags, spikes or the electric fence (action 9121). It repairs to full
/// and charges by the durability missing (TowerRepairMaterial.BuildCost), so it waits when the home is short of that.
/// </summary>
internal sealed class Repair : WornRepair
{
    public Repair()
        : base(new WornRule(9121, "defense", new[] { 9121 }, Settings.RepairBelow, RepairPay.Tower))
    {
    }
}
