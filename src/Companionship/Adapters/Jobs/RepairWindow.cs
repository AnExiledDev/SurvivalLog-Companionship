using Companionship.Core;

namespace Companionship.Adapters.Jobs;

/// <summary>Repair Window, button 44 on a window (action 44). Like Fix Door it costs only stamina.</summary>
internal sealed class RepairWindow : WornRepair
{
    public RepairWindow()
        : base(new WornRule(44, "window", new[] { 44 }, Settings.RepairWindowBelow, RepairPay.Free))
    {
    }
}
