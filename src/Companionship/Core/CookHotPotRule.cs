using System.Collections.Generic;
using System.Linq;

namespace Companionship.Core;

/// <summary>What goes in a hot pot.</summary>
public static class CookHotPotRule
{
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
}
