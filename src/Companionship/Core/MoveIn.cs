namespace Companionship.Core;

/// <summary>What the move-in check says when a home map loads.</summary>
public enum MoveInAnswer
{
    /// <summary>Make her now: she moves in.</summary>
    Now,

    /// <summary>Make her again: she lives here, but the map loaded without her in it.</summary>
    Back,

    /// <summary>She is already in the world (a save loaded with her in it).</summary>
    AlreadyHere,

    /// <summary>She moved out in this run. She never comes twice.</summary>
    MovedOut,

    /// <summary>You're not at home, so she waits until you are.</summary>
    AwayFromHome,

    /// <summary>
    /// This run doesn't get her: AfterEnding in a run that isn't after ending 6 or 12, or a run as the Kitten, where you
    /// play a cat.
    /// </summary>
    NotThisRun,

    /// <summary>Uninstall prep is on, so she stays out of the house until it's turned off.</summary>
    Uninstalling,
}

/// <summary>
/// The run facts the move-in check reads. HasMovedIn and HasMovedOut are the run's marks (tags in the save);
/// IsHere is her NPC being in the world. IsUninstalling is the UninstallPrep setting. IsKittenRun is a run as the
/// Kitten (GameKey.IsCatEpisodeSave).
/// </summary>
public sealed record MoveInState(bool IsAtHome, bool IsCasualEndless, int EndlessOriginEnding, bool HasMovedIn, bool HasMovedOut, bool IsHere, bool IsUninstalling = false, bool IsKittenRun = false);

/// <summary>Decides whether she moves in when a home map loads.</summary>
public static class MoveIn
{
    public const string FromStart = "FromStart";
    public const string AfterEnding = "AfterEnding";

    /// <summary>
    /// FromStart moves her in on any run. AfterEnding (and any word the cfg doesn't know) only in an endless run after
    /// ending 6 or 12. Either way she moves in at home, once per run. Once she lives here the setting no longer
    /// matters: she stays until she moves out, and a map that loads without her brings her back. While uninstall prep
    /// is on, nothing brings her in. A run as the Kitten never gets her: you play a cat there, and the game hides most of
    /// the house's buttons, so she would have almost nothing to do.
    /// </summary>
    public static MoveInAnswer Decide(string when, MoveInState run)
    {
        if (run.IsUninstalling) return MoveInAnswer.Uninstalling;

        if (run.IsHere) return MoveInAnswer.AlreadyHere;

        if (run.HasMovedOut) return MoveInAnswer.MovedOut;

        if (run.IsKittenRun) return MoveInAnswer.NotThisRun;

        if (!run.HasMovedIn && when != FromStart && !IsPartnerRun(run)) return MoveInAnswer.NotThisRun;

        if (!run.IsAtHome) return MoveInAnswer.AwayFromHome;

        return run.HasMovedIn ? MoveInAnswer.Back : MoveInAnswer.Now;
    }

    private static bool IsPartnerRun(MoveInState run) =>
        run.IsCasualEndless && (run.EndlessOriginEnding == ModelPick.GirlEnding || run.EndlessOriginEnding == ModelPick.GuyEnding);
}
