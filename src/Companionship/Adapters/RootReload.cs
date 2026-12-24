using System;
using ExiledToolkit.Game;
using GameCore.HotUpdate.ReduxUI;

namespace Companionship.Adapters;

/// <summary>
/// Hears the game's web UI reload its root page, which takes the panel's script with it. Root.html posts "root ready"
/// each time it loads, and WebUILayer.OnMessageFromJS answers it by calling RecordRecoveryReady(sender, "Root"). The
/// hook is a prefix so it still hears the reload when the method's own work throws. It runs on the web view's thread,
/// so it only sets a flag the main thread takes. The target passes the Dobby rule.
/// </summary>
internal static class RootReload
{
    /// <summary>The method is private in the game, so it is named here instead of with nameof.</summary>
    private const string RecordRecoveryReady = "RecordRecoveryReady";

    private const string RootPage = "Root";

    private static PatchKit? _hooks;
    private static volatile bool _hasReloaded;

    /// <summary>True when the hook is in.</summary>
    public static bool Apply(PatchKit hooks)
    {
        _hooks = hooks;

        return hooks.Patch(typeof(RootReload), typeof(WebUILayer), RecordRecoveryReady, prefix: nameof(BeforeRecordReady),
            consequence: "her panel checks for its script every two seconds");
    }

    /// <summary>Whether the root page reloaded since the last call. Main thread.</summary>
    public static bool TakeReload()
    {
        if (!_hasReloaded) return false;

        _hasReloaded = false;

        return true;
    }

    private static void BeforeRecordReady(string __1)
    {
        try
        {
            if (__1 == RootPage) _hasReloaded = true;
        }
        catch (Exception ex)
        {
            _hooks?.Fail("hearing the web UI reload", ex);
        }
    }
}
