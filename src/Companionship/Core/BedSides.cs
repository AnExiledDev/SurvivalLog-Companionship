namespace Companionship.Core;

/// <summary>Where you and she lie across a double bed. The bed's sleep point is in the middle, with x running across it.</summary>
public static class BedSides
{
    /// <summary>
    /// How far each of you lies from the middle, in metres. The double beds are 2 m wide, so this is the middle of each half.
    /// </summary>
    public const float FromMiddle = 0.5f;

    /// <summary>
    /// How far across the bed this sleeper lies: her on one side, you on the other. 0 is the bed's own spot, for anyone
    /// else and for a bed the two of you don't share.
    /// </summary>
    public static float Across(long sleeper, long you, long her, bool isShared)
    {
        if (!isShared || her == 0) return 0f;
        if (sleeper == her) return FromMiddle;

        return sleeper == you ? -FromMiddle : 0f;
    }
}
