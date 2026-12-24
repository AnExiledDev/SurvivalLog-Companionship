using System;
using ExiledToolkit.Kit;

namespace Companionship.Core;

/// <summary>What the save's marks say about the neighbor's story in this run.</summary>
public sealed record QuestState(bool IsSettled, bool IsBridgeStarted, bool IsDead, bool SaidStay);

/// <summary>
/// The neighbor a character has across the street, by the names the game keeps their story under. SettledTag is set when
/// the second part of the story ends, BridgeTag when the third (the bridge) starts. BridgeGate is the condition row that
/// opens the third part; VisitGates are the ones behind the small things the neighbor sends or asks after that.
/// EventId is the move in question's row, copied from the game's event CopyFrom.
/// </summary>
public sealed record Neighbor(int PlayerSelectId, string SettledTag, string BridgeTag, string DeadTag, int BridgeGate, int[] VisitGates, int EventId, int CopyFrom, Phrase Title, Phrase Question);

/// <summary>What you picked in the move in question.</summary>
public enum OfferChoice
{
    MoveIn,
    Stay,
}

/// <summary>The two neighbors with a story, and the question that ends it.</summary>
public static class NeighborQuest
{
    public static readonly Neighbor Girl = new(1, "TAG_NEIGHBOR_RESCUE2_COMPLETE", "TAG_NEIGHBOR_RESCUE3", "TAG_NEIGHBOR_DEAD",
        10102, new[] { 9221, 9222, 9223 }, 77000, 30096, OfferTexts.GirlTitle, OfferTexts.GirlQuestion);

    public static readonly Neighbor Guy = new(2, "TAG_COMPANION_RESCUE2_COMPLETE", "TAG_COMPANION_RESCUE3", "TAG_COMPANION_MAN_DEAD",
        10103, new[] { 11040, 11041, 11042 }, 77010, 51348, OfferTexts.GuyTitle, OfferTexts.GuyQuestion);

    public static readonly Neighbor[] All = { Girl, Guy };

    /// <summary>The neighbor of the character you play, null for a character with no neighbor story.</summary>
    public static Neighbor? For(int playerSelectId) => Array.Find(All, neighbor => neighbor.PlayerSelectId == playerSelectId);

    /// <summary>The event window hands back the id of the button you pressed.</summary>
    public static int ChoiceId(Neighbor neighbor, OfferChoice choice) => neighbor.EventId + (choice == OfferChoice.MoveIn ? 1 : 2);

    /// <summary>What a press in the event window means, null when it isn't our question. A button we don't know counts as Stay, since Move in can't be undone.</summary>
    public static OfferChoice? Answer(int eventId, int pressed)
    {
        if (Array.Find(All, neighbor => neighbor.EventId == eventId) is not { } neighbor) return null;

        return pressed == ChoiceId(neighbor, OfferChoice.MoveIn) ? OfferChoice.MoveIn : OfferChoice.Stay;
    }
}
