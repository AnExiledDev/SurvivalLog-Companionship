using Companionship.Core;

namespace Companionship.Adapters.Jobs;

/// <summary>
/// Fix Door, button 30 on a door (action 30). It costs only stamina and adds 100 durability, so it is due below the
/// line and never waits for items.
/// </summary>
internal sealed class FixDoor : WornRepair
{
    public FixDoor()
        : base(new WornRule(30, "door", new[] { 30 }, Settings.FixDoorBelow, RepairPay.Free))
    {
    }
}
