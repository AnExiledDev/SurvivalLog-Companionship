using System.Collections.Generic;
using System.Linq;

namespace Companionship.Core;

/// <summary>One generator as Fuel the Generators reads it: how long its fuel lasts and whether its tray is full.</summary>
public sealed record GeneratorFuel(long Id, float SecondsLeft, bool IsFull);

/// <summary>One stack of fuel in a storage. TradeValue is the price of one; BurnValue is how long one burns.</summary>
public sealed record FuelStack(long ItemId, long OwnerId, int ItemConfigId, int Count, int TradeValue, int BurnValue);

/// <summary>Which generators get fuel, in what order, and which fuel goes in first.</summary>
public static class FuelOrder
{
    public const int SecondsPerHour = 3600;

    /// <summary>A generator is due when its tray has room and its fuel runs out within the hours picked.</summary>
    public static bool IsDue(GeneratorFuel generator, int hoursLeft) => !generator.IsFull && generator.SecondsLeft < (float)hoursLeft * SecondsPerHour;

    /// <summary>The due generators, the one that runs out first at the front.</summary>
    public static IReadOnlyList<GeneratorFuel> Due(IEnumerable<GeneratorFuel> generators, int hoursLeft) =>
        generators.Where(generator => IsDue(generator, hoursLeft)).OrderBy(generator => generator.SecondsLeft).ThenBy(generator => generator.Id).ToList();

    /// <summary>
    /// The fuel in the order it goes in. CheapestFirst burns what sells for least; MostHeatFirst burns what lasts
    /// longest. Ties go the other way, then by stack, so the order never jumps around.
    /// </summary>
    public static IReadOnlyList<FuelStack> Pick(IEnumerable<FuelStack> stacks, string which)
    {
        var usable = stacks.Where(stack => stack.Count > 0 && stack.BurnValue > 0);
        var ordered = which == "MostHeatFirst"
            ? usable.OrderByDescending(stack => stack.BurnValue).ThenBy(stack => stack.TradeValue)
            : usable.OrderBy(stack => stack.TradeValue).ThenByDescending(stack => stack.BurnValue);

        return ordered.ThenBy(stack => stack.ItemId).ToList();
    }
}
