using Companionship.Core;

namespace Companionship.Adapters.Jobs;

/// <summary>Reinforce Door, button 218 on a door (action 118): one Scrap Metal for 50 more max durability.</summary>
internal sealed class ReinforceDoor : Reinforcement
{
    public ReinforceDoor()
        : base(218, "door", Settings.ReinforceDoorKeepAtLeast)
    {
    }
}
