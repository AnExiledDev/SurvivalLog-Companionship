using Companionship.Core;

namespace Companionship.Adapters.Jobs;

/// <summary>Reinforce Window, button 2126 on a window (action 9071): one Broken Glass for 50 more max durability.</summary>
internal sealed class ReinforceWindow : Reinforcement
{
    public ReinforceWindow()
        : base(2126, "window", Settings.ReinforceWindowKeepAtLeast)
    {
    }
}
