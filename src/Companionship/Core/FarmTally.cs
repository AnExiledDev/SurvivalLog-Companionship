namespace Companionship.Core;

/// <summary>
/// The count on a farm job's Last line ("Today 06:05, 8 planters"). She does one planter per run, so each run adds
/// one to the day's count, and a new day starts again at 1.
/// </summary>
public sealed class FarmTally
{
    private int _day = -1;
    private int _count;

    /// <summary>Counts one more planter on the game's day and returns the day's count.</summary>
    public int Add(int day)
    {
        if (day != _day)
        {
            _day = day;
            _count = 0;
        }

        _count++;

        return _count;
    }
}
