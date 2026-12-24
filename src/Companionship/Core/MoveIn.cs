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

    /// <summary>The second part of the neighbor's story is done, so the move in question can come up.</summary>
    Ask,

    /// <summary>You told the neighbor to stay next door. The question doesn't come up again, but you can ask from the panel.</summary>
    SaidStay,

    /// <summary>The neighbor's story isn't that far yet.</summary>
    WaitingForQuest,

    /// <summary>The bridge has started, so the neighbor moves in after that ending instead.</summary>
    BridgeStarted,
}

/// <summary>
/// The run facts the move-in check reads. HasMovedIn and HasMovedOut are the run's marks (tags in the save);
/// IsHere is her NPC being in the world. IsUninstalling is the UninstallPrep setting. IsKittenRun is a run as the
/// Kitten (GameKey.IsCatEpisodeSave). Quest is the neighbor's story, null for a character with no neighbor story.
/// </summary>
public sealed record MoveInState(bool IsAtHome, bool IsCasualEndless, int EndlessOriginEnding, bool HasMovedIn, bool HasMovedOut, bool IsHere, bool IsUninstalling = false, bool IsKittenRun = false, QuestState? Quest = null);

/// <summary>Decides whether she moves in when a home map loads.</summary>
public static class MoveIn
{
    public const string FromStart = "FromStart";
    public const string AfterEnding = "AfterEnding";
    public const string AfterNeighborQuest = "AfterNeighborQuest";

    /// <summary>
    /// FromStart moves her in on any run. AfterEnding (and any word the cfg doesn't know) only in an endless run after
    /// ending 6 or 12. AfterNeighborQuest does that too, and before the ending it has you asked once the second part of
    /// the neighbor's story is done. In every case she moves in at home, once per run. Once she lives here the setting no longer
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

        if (!run.HasMovedIn && when != FromStart && !IsPartnerRun(run)) return when == AfterNeighborQuest ? AfterQuest(run) : MoveInAnswer.NotThisRun;

        if (!run.IsAtHome) return MoveInAnswer.AwayFromHome;

        return run.HasMovedIn ? MoveInAnswer.Back : MoveInAnswer.Now;
    }

    /// <summary>Whether the panel's button may open the question.</summary>
    public static bool CanAsk(string when, MoveInState run) => Decide(when, run) is MoveInAnswer.Ask or MoveInAnswer.SaidStay;

    /// <summary>In casual play the story is over, so a bridge that was started no longer stands in the way.</summary>
    private static MoveInAnswer AfterQuest(MoveInState run)
    {
        if (run.Quest is not { IsDead: false } quest) return MoveInAnswer.NotThisRun;

        if (!quest.IsSettled) return run.IsCasualEndless ? MoveInAnswer.NotThisRun : MoveInAnswer.WaitingForQuest;

        if (quest.IsBridgeStarted && !run.IsCasualEndless) return MoveInAnswer.BridgeStarted;

        if (!run.IsAtHome) return MoveInAnswer.AwayFromHome;

        return quest.SaidStay ? MoveInAnswer.SaidStay : MoveInAnswer.Ask;
    }

    private static bool IsPartnerRun(MoveInState run) =>
        run.IsCasualEndless && (run.EndlessOriginEnding == ModelPick.GirlEnding || run.EndlessOriginEnding == ModelPick.GuyEnding);
}
