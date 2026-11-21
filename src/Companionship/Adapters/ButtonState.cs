namespace Companionship.Adapters;

/// <summary>A furniture button as its menu would show it: whether it can be pressed now and the game's reason when not.</summary>
internal sealed record ButtonState(bool IsLocked, string LockText);
