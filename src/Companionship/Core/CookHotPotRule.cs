using System.Collections.Generic;
using System.Linq;

namespace Companionship.Core;

/// <summary>When she cooks a hot pot, from the HotPotWhen setting, and what goes in. LastDay is the day she last cooked one, or null.</summary>
public static class CookHotPotRule
{
    public const string AsSoonAsItsEmpty = "AsSoonAsItsEmpty";
    public const string Every3Days = "Every3Days";
    public const string OnceAWeek = "OnceAWeek";

    /// <summary>The first day she may cook the next one. Only an empty pot is ever filled.</summary>
    public static int NextDay(string when, int? lastDay) => lastDay is { } last ? last + Gap(when) : 0;

    public static bool IsDue(string when, bool isEmpty, int? lastDay, int today) => isEmpty && today >= NextDay(when, lastDay);

    /// <summary>
    /// The food that goes in, one entry per unit, up to what the pot takes. She takes whole stacks in storage order,
    /// or with SpoilsSoonestFirst the food that spoils first.
    /// </summary>
    public static IReadOnlyList<FoodStack> PickFood(IReadOnlyList<FoodStack> food, int maxFood, bool spoilsSoonestFirst)
    {
        var picked = new List<FoodStack>();
        var order = spoilsSoonestFirst ? food.OrderBy(stack => stack.DaysLeft).ThenBy(stack => stack.InstanceId) : food.AsEnumerable();

        foreach (var stack in order)
        {
            for (var i = 0; i < stack.Count && picked.Count < maxFood; i++) picked.Add(stack);

            if (picked.Count >= maxFood) break;
        }

        return picked;
    }

    private static int Gap(string when) => when switch
    {
        Every3Days => 3,
        OnceAWeek => 7,
        _ => 0,
    };
}
