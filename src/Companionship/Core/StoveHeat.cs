namespace Companionship.Core;

/// <summary>Whether a stove can cook now, by the checks the Cook button makes before it starts.</summary>
public static class StoveHeat
{
    public const int BurnsFuel = 1;
    public const int UsesPower = 2;

    /// <param name="cookType">The CookType of the stove's row.</param>
    /// <param name="hasPower">The home's power is on.</param>
    /// <param name="hasFuel">There is fuel in one of the stove's slots.</param>
    /// <param name="cooksOnBackup">The mod the stove comes from says it can cook now, on its fuel backup for example.</param>
    public static bool IsReady(int cookType, bool hasPower, bool hasFuel, bool cooksOnBackup) => cookType switch
    {
        UsesPower => hasPower || cooksOnBackup,
        BurnsFuel => hasFuel,
        _ => true,
    };
}
