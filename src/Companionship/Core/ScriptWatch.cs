namespace Companionship.Core;

/// <summary>
/// Whether the page script still needs the Toolkit's probe. The script is lost only when the game reloads the web UI's
/// root page, and the game says when that happens (WebUILayer.RecordRecoveryReady with "Root"). So the probe runs only
/// until the page answers that the script is ready, as a retry for an install that came too early, and again after
/// each reload until the page answers. When the reload hook could not go in, the probe never stops, as before.
/// </summary>
public sealed class ScriptWatch
{
    private bool _hasAnswered;

    /// <summary>Whether the hook that hears a reload is in.</summary>
    public bool CanHearReloads { get; set; }

    public bool ShouldProbe => !_hasAnswered || !CanHearReloads;

    /// <summary>The page said the script is ready.</summary>
    public void Answered() => _hasAnswered = true;

    /// <summary>The root page reloaded, so the script is gone until the page answers again.</summary>
    public void Reloaded() => _hasAnswered = false;
}
