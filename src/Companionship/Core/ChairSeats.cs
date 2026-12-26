using System;
using System.Collections.Generic;

namespace Companionship.Core;

/// <summary>
/// The plain chairs and stools she sits on. Their models have no SitPoint, the child the sitting pose lines a sitter up
/// with, so the mod adds one at the seat before she sits. Heights and edges are in metres in the model's own space,
/// measured on the meshes: the top of the seat (not the backrest) and how far forward its front edge is. Every model
/// faces -Z, with the back at +Z.
/// </summary>
public static class ChairSeats
{
    /// <summary>The sofa's SitPoint sits this far in front of its cushion's edge (P_Sofa_001: point at -0.55, edge at -0.49).</summary>
    public const float PointBeforeEdge = 0.06f;

    /// <summary>
    /// How far in front of the edge she stands before she sits. The sofa's own stand spot is 0.16 in front of its
    /// cushion (Pos at -0.65).
    /// </summary>
    public const float StandBeforeEdge = 0.16f;

    /// <summary>
    /// The models, by name without the colour part (_S1_M01 and so on). Furniture 228 and 9152 (Chair) use
    /// P_Chair_015, 90426 (Chair) P_Chair_008, 119 (Chair, a stool with no back) P_Chair_004, 80114 and 90336 (Stool)
    /// and the two story stools 48710 and 48718 P_Stool_001, and 90224 (Round Pouf) P_Chair_003. Other models named
    /// like a chair aren't seats: P_CampingChair_003 is a box, P_BeachChair_005 is a coffee table, and P_BeachChair_006
    /// is a lounge chair you lie in.
    /// </summary>
    private static readonly Dictionary<string, Seat> Seats = new(StringComparer.Ordinal)
    {
        // A padded seat from -0.32 to 0.25, the backrest behind it.
        ["P_Chair_015"] = new Seat(0.60f, -0.33f),
        // The seat slopes from 0.62 at the front to 0.52 at the back. 0.58 is where she sits on it.
        ["P_Chair_008"] = new Seat(0.58f, -0.36f),
        ["P_Chair_004"] = new Seat(0.61f, -0.20f),
        ["P_Stool_001"] = new Seat(0.60f, -0.25f),
        ["P_Chair_003"] = new Seat(0.60f, -0.35f),
    };

    /// <summary>The seat of this model, or null when it isn't one of the chairs.</summary>
    public static Seat? Find(string? modelName)
    {
        if (string.IsNullOrEmpty(modelName)) return null;

        foreach (var (name, seat) in Seats)
        {
            if (modelName == name || modelName.StartsWith(name + "_", StringComparison.Ordinal)) return seat;
        }

        return null;
    }

    /// <summary>The top of a seat and its front edge, in the model's space.</summary>
    public sealed record Seat(float Top, float FrontEdge)
    {
        /// <summary>Where the SitPoint goes: at the height of the seat, just past its front edge like the sofa's.</summary>
        public (float X, float Y, float Z) Point => (0f, Top, FrontEdge - PointBeforeEdge);

        /// <summary>Where she stands to sit down, on the floor in front of the seat.</summary>
        public (float X, float Y, float Z) Stand => (0f, 0f, FrontEdge - StandBeforeEdge);
    }
}
