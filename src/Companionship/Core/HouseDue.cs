using System;
using System.Collections.Generic;
using System.Linq;

namespace Companionship.Core;

/// <summary>
/// One stack of food a rat cage could take. FoodEach is what one of it adds to the cage's food (the game's
/// GetRatCageFoodSatiety), DaysLeft is how long it keeps (float.MaxValue when it never spoils), TradeValue the price of one.
/// </summary>
public sealed record RatFood(long ItemId, long OwnerId, int ItemConfigId, int Count, float FoodEach, float DaysLeft, int TradeValue);

/// <summary>When the housework that isn't a repair is due. Pure, so the jobs and the tests share one rule.</summary>
public static class HouseDue
{
    /// <summary>The game settles a rat cage every 600 seconds, so 144 times a day (Furniture.SettleRatCageTick).</summary>
    public const int CageTicksPerDay = 144;

    /// <summary>When the evening starts for chores set to Every evening.</summary>
    public const int EveningStartsAt = 18 * 3600;

    /// <summary>
    /// How many days a cage's food lasts, the number its panel shows. Each live rat eats rate every
    /// tick. A cage with no live rats eats nothing, so its food lasts for ever.
    /// </summary>
    public static float CageDays(float food, int liveRats, float rate)
    {
        var perDay = liveRats * rate * CageTicksPerDay;

        return perDay > 0 ? Math.Max(0, food) / perDay : float.MaxValue;
    }

    /// <summary>A cage with rats is due when its food lasts fewer days than picked.</summary>
    public static bool IsCageDue(float food, int liveRats, float rate, int days) => liveRats > 0 && CageDays(food, liveRats, rate) < days;

    /// <summary>How much food the cage still needs to last the days picked. 0 when it has enough.</summary>
    public static float FoodShort(float food, int liveRats, float rate, int days) => Math.Max(0, liveRats * rate * CageTicksPerDay * days - Math.Max(0, food));

    /// <summary>
    /// The stacks she moves into a cage, whole, until they cover what it is short. SpoilsSoonestFirst feeds what
    /// spoils first and keeps what never spoils for last; CheapestFirst feeds what sells for least.
    /// </summary>
    public static IReadOnlyList<RatFood> PickFood(IEnumerable<RatFood> stacks, float short_, string order)
    {
        var picked = new List<RatFood>();
        var covered = 0f;

        foreach (var stack in Ordered(stacks.Where(stack => stack.Count > 0 && stack.FoodEach > 0), order))
        {
            if (covered >= short_) break;

            picked.Add(stack);
            covered += stack.FoodEach * stack.Count;
        }

        return picked;
    }

    /// <summary>Stored power as a whole percent of what the batteries hold. 0 with no battery.</summary>
    public static int PowerPercent(float stored, float capacity) => capacity > 0 ? (int)Math.Clamp(Math.Floor(stored * 100 / capacity), 0, 100) : 0;

    /// <summary>Manual Power Generation is due when there is a battery and its charge is under the line.</summary>
    public static bool IsPowerLow(float stored, float capacity, int below) => capacity > 0 && PowerPercent(stored, capacity) < below;

    public static bool IsEvening(long totalSeconds) => (totalSeconds % GameClock.Day + GameClock.Day) % GameClock.Day >= EveningStartsAt;

    /// <summary>For a chore done once every evening: due in the evening of a day it hasn't been done yet.</summary>
    public static bool IsEveningDue(long totalSeconds, int lastDoneDay) => IsEvening(totalSeconds) && GameClock.DayOf(totalSeconds) != lastDoneDay;

    private static IEnumerable<RatFood> Ordered(IEnumerable<RatFood> stacks, string order) => order == "CheapestFirst"
        ? stacks.OrderBy(stack => stack.TradeValue).ThenBy(stack => stack.DaysLeft).ThenBy(stack => stack.ItemId)
        : stacks.OrderBy(stack => stack.DaysLeft).ThenBy(stack => stack.TradeValue).ThenBy(stack => stack.ItemId);
}
