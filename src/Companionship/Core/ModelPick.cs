using System;

namespace Companionship.Core;

/// <summary>
/// The look she gets: the Model setting's word, the spine the game draws her with, and the Config_Player row whose Name
/// key gives her name in the game's language.
/// </summary>
public sealed record HerModel(string Choice, string Spine, int NameRow);

/// <summary>Picks her model from the Model setting and the run.</summary>
public static class ModelPick
{
    public const string Auto = "Auto";

    /// <summary>The ending where you end up with the girl next door.</summary>
    public const int GirlEnding = 6;

    /// <summary>The ending where you end up with the guy from work.</summary>
    public const int GuyEnding = 12;

    public static readonly HerModel GirlNextDoor = new("GirlNextDoor", "Player/PF_NeighborGirl_AI", 2);
    public static readonly HerModel WageSlave = new("WageSlave", "Player/PF_WorkingBoy_AI", 2002);
    public static readonly HerModel Student = new("Student", "Player/PF_NeighborGirl", 1002);
    public static readonly HerModel WarehouseManager = new("WarehouseManager", "Player/PF_WarehouseManager", 1003);
    public static readonly HerModel Veteran = new("Veteran", "Player/PF_Veteran", 1004);

    /// <summary>The Config_Player rows that name the twelve town NPCs, NPC1 to NPC12, in order.</summary>
    private static readonly int[] TownNameRows = { 26, 12, 14, 15, 29, 17, 18, 19, 20, 21, 22, 33 };

    /// <summary>
    /// The model for the setting's word. Auto, or a word the cfg doesn't know, picks from the run: the partner from
    /// ending 6 or 12 in an endless run after it, otherwise the neighbor of the character you play (PlayerSelectId 1,
    /// the Wage Slave, lives next to the girl; 2, the Student, next to the guy; 3 and 4 next to the girl).
    /// </summary>
    public static HerModel Pick(string choice, int playerSelectId, bool isCasualEndless, int endlessOriginEnding)
    {
        switch (choice)
        {
            case "GirlNextDoor": return GirlNextDoor;
            case "WageSlave": return WageSlave;
            case "Student": return Student;
            case "WarehouseManager": return WarehouseManager;
            case "Veteran": return Veteran;
        }

        if (choice.StartsWith("Town", StringComparison.Ordinal)
            && int.TryParse(choice.AsSpan(4), out var town)
            && town >= 1 && town <= TownNameRows.Length
            && choice == "Town" + town)
        {
            return new HerModel(choice, "Player/NPC" + town, TownNameRows[town - 1]);
        }

        return PickAuto(playerSelectId, isCasualEndless, endlessOriginEnding);
    }

    private static HerModel PickAuto(int playerSelectId, bool isCasualEndless, int endlessOriginEnding)
    {
        if (isCasualEndless && endlessOriginEnding == GirlEnding) return GirlNextDoor;

        if (isCasualEndless && endlessOriginEnding == GuyEnding) return WageSlave;

        return playerSelectId == 2 ? WageSlave : GirlNextDoor;
    }
}
