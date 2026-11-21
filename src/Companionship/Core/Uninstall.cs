using System.Collections.Generic;
using ExiledToolkit.Kit;

namespace Companionship.Core;

/// <summary>What uninstall prep does at a setting change or a home load.</summary>
public enum UninstallStep
{
    /// <summary>Nothing to do.</summary>
    Nothing,

    /// <summary>Empty her bag, take her out of the house and out of the save.</summary>
    Sweep,

    /// <summary>The setting is on but you're away. The sweep runs when a home map loads.</summary>
    WaitForHome,

    /// <summary>The setting went off at home, so the move-in check decides if she comes back.</summary>
    MoveInCheck,
}

/// <summary>One stack in her bag.</summary>
public sealed record BagStack(long Id, int Count);

/// <summary>How many items went each way when her bag was emptied, and how many are still in it.</summary>
public sealed record BagEmptied(int Tagged, int OtherStorage, int Floor, int Left);

/// <summary>
/// Where her bag's items can go, each step tried only for what the step before left. Each returns how many it moved.
/// </summary>
public interface IBagPlaces
{
    int ToTagged(BagStack stack);

    int ToAnyStorage(BagStack stack, int count);

    int ToFloor(BagStack stack, int count);
}

/// <summary>
/// Uninstall prep: while the setting is on she leaves the house and the save. Her bag goes to tagged storage first,
/// then any home storage, then the floor where she stood, so nothing she carried is lost with her.
/// </summary>
public static class Uninstall
{
    /// <summary>The game's InstanceIdType for an NPC made with CreateDynamicNpc.</summary>
    public const int DynamicNpc = 5;

    /// <summary>The Where things went name for items left on the floor.</summary>
    public static readonly Phrase Floor = new("the floor where she stood", "她站的地上");

    public static UninstallStep OnSettingChanged(bool isOn, bool isHomeLoaded) => (isOn, isHomeLoaded) switch
    {
        (true, true) => UninstallStep.Sweep,
        (true, false) => UninstallStep.WaitForHome,
        (false, true) => UninstallStep.MoveInCheck,
        (false, false) => UninstallStep.Nothing,
    };

    public static UninstallStep OnHomeLoaded(bool isOn) => isOn ? UninstallStep.Sweep : UninstallStep.Nothing;

    /// <summary>A saved agent is her when it is a dynamic NPC on her row. A stock NPC or furniture on the same number is not.</summary>
    public static bool IsHers(int instanceIdType, int configId, int herRow) => instanceIdType == DynamicNpc && configId == herRow;

    public static BagEmptied EmptyBag(IEnumerable<BagStack> stacks, IBagPlaces places)
    {
        int tagged = 0, other = 0, floor = 0, left = 0;

        foreach (var stack in stacks)
        {
            var rest = stack.Count;

            if (rest <= 0) continue;

            var moved = Clamp(places.ToTagged(stack), rest);

            tagged += moved;
            rest -= moved;

            if (rest > 0)
            {
                moved = Clamp(places.ToAnyStorage(stack, rest), rest);
                other += moved;
                rest -= moved;
            }

            if (rest > 0)
            {
                moved = Clamp(places.ToFloor(stack, rest), rest);
                floor += moved;
                rest -= moved;
            }

            left += rest;
        }

        return new BagEmptied(tagged, other, floor, left);
    }

    private static int Clamp(int moved, int most) => moved < 0 ? 0 : moved > most ? most : moved;
}
