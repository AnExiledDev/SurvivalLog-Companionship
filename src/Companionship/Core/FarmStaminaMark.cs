namespace Companionship.Core;

/// <summary>
/// The game's farm and craft code charges stamina and takes items from whoever leads, which is the player, even when
/// she does the work. While one of her farm or craft actions runs, the mark is on. Then a stamina loss the game puts on
/// the player goes on her, and items the game takes from the player come out of tagged storage. Marks nest, so an
/// action that runs another inside it stays marked until the outer one ends.
/// </summary>
public sealed class FarmStaminaMark
{
    private int _depth;

    public bool IsMarked => _depth > 0;

    /// <summary>True when the one doing the action is her. Nobody is her while she isn't in the game.</summary>
    public static bool IsHers(long actorId, long herId) => herId != 0 && actorId == herId;

    public void Enter() => _depth++;

    public void Leave()
    {
        if (_depth > 0) _depth--;
    }

    /// <summary>The game is charging the player for her work: the mark is on and the payer is the player.</summary>
    public bool IsPlayersShare(long payerId, long leaderId) => IsMarked && leaderId != 0 && payerId == leaderId;

    /// <summary>A change to the player's stamina that she should pay instead. Other needs stay on the player.</summary>
    public bool ShouldMoveStamina(bool isStamina, long payerId, long leaderId) => isStamina && IsPlayersShare(payerId, leaderId);
}
