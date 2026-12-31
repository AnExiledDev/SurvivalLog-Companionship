using System;

namespace Companionship.Core;

/// <summary>How many bottles she fills a brewing stand for.</summary>
public static class StandBottles
{
    private const int BarrelBottles = 9;

    /// <summary>
    /// The most bottles one batch makes. A stand from Brewing Expanded gives its number on the scale where the Brewing
    /// Barrel makes 9, so it moves with whatever the barrel makes now. Null is a plain barrel.
    /// </summary>
    public static int Most(int barrel, int? stand) =>
        stand is { } bottles ? Math.Max(1, (int)Math.Round(barrel * (double)bottles / BarrelBottles, MidpointRounding.AwayFromZero)) : barrel;
}
