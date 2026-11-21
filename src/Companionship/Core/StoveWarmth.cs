using System;

namespace Companionship.Core;

/// <summary>
/// The word the game shows for how warm a room is, worked out the way RoomTemperatureHelper does it for the player's
/// room (GetPlayerComfortLevel), and whether that is colder than the word picked in Light the Stove.
/// </summary>
public static class StoveWarmth
{
    public const int Cold = 0;
    public const int SlightChill = 1;
    public const int Warm = 2;
    public const int Comfortable = 3;

    /// <summary>"Room Temperature", the game's word for a room that is fine but has no powered AC. It counts as warm enough.</summary>
    public const int Neutral = 4;

    /// <summary>
    /// The room's word. temperature is the zone's temperature less the weather's cold, and the three lines are the
    /// game's settings (mild 0, warm 1, comfort 3). resist is the player's cold resistance in whole words.
    /// </summary>
    public static int Tier(int temperature, int mild, int warm, int comfort, bool isColdWave, bool isAcPowered, int resist)
    {
        return isColdWave ? ColdWaveTier(temperature, mild, warm, comfort, resist) : NormalTier(temperature, mild, warm, isAcPowered, resist);
    }

    /// <summary>Whether the room is colder than the word picked. A room at Room Temperature never asks for a fire.</summary>
    public static bool NeedsFire(int tier, string keepAtLeast)
    {
        if (tier == Neutral) return false;

        return tier < Wanted(keepAtLeast);
    }

    /// <summary>The word a Light the Stove choice stands for. An unknown choice reads as Warm, the default.</summary>
    public static int Wanted(string keepAtLeast) => keepAtLeast switch
    {
        "SlightChill" => SlightChill,
        "Comfortable" => Comfortable,
        _ => Warm,
    };

    private static int ColdWaveTier(int temperature, int mild, int warm, int comfort, int resist)
    {
        var tier = temperature >= comfort ? Comfortable
            : temperature >= warm ? Warm
            : temperature >= mild ? SlightChill
            : Cold;

        return tier < Comfortable ? Math.Min(Comfortable, tier + Math.Max(0, resist)) : tier;
    }

    private static int NormalTier(int temperature, int mild, int warm, bool isAcPowered, int resist)
    {
        var whenFine = isAcPowered ? Comfortable : Neutral;
        var tier = temperature < mild ? Cold
            : temperature < warm ? SlightChill
            : whenFine;

        if (tier > SlightChill || resist <= 0) return tier;

        return tier + resist >= Warm ? whenFine : tier + resist;
    }
}
