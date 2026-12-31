using System;
using System.Reflection;

namespace Companionship.Adapters;

/// <summary>
/// Asks Brewing Expanded how many bottles one of its stands makes. Found by name so this runs without that mod; without
/// it, or for any other furniture, the answer is null. The bottles are the first number in its list.
/// </summary>
internal static class BrewingStands
{
    private static readonly Lazy<Func<int, int[]?>?> Reader = new(Find);

    public static int? BottlesOf(int furnitureId) => Reader.Value?.Invoke(furnitureId) is { Length: > 0 } limits ? limits[0] : null;

    private static Func<int, int[]?>? Find()
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            var method = assembly.GetType("BrewingExpanded.StandInfo", false)?.GetMethod("Limits", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(int) }, null);

            if (method != null && method.ReturnType == typeof(int[])) return (Func<int, int[]?>)Delegate.CreateDelegate(typeof(Func<int, int[]?>), method);
        }

        return null;
    }
}
