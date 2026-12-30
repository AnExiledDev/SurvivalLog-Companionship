using System.Collections.Generic;
using ExiledToolkit.Kit;

namespace Companionship.Core;

/// <summary>A job's name, and the item whose picture stands for it. Icon 0 keeps the game button's picture.</summary>
public sealed record OwnLook(Phrase Name, int Icon);

/// <summary>
/// The pen jobs. The game has one button on a pen, 1795, which opens the panel all of them are done from, so each job
/// has an id, a name and a picture of its own. The Feed Grinder has its own button, but it only says "Grind".
/// </summary>
public static class OwnJobs
{
    public const int CleanPens = 7762001;
    public const int FeedPens = 7762002;
    public const int CollectEggs = 7762003;
    public const int TreatSick = 7762004;
    public const int DisinfectPens = 7762005;
    public const int RemoveDead = 7762006;
    public const int TakeOutGrown = 7762007;
    public const int GrindFeed = 80061;

    public static readonly IReadOnlyDictionary<int, OwnLook> Looks = new Dictionary<int, OwnLook>
    {
        [CleanPens] = new(PenTexts.CleanPens, 15501),
        [FeedPens] = new(PenTexts.FeedPens, 30073),
        [CollectEggs] = new(PenTexts.CollectEggs, 2162),
        [TreatSick] = new(PenTexts.TreatSick, 30051),
        [DisinfectPens] = new(PenTexts.DisinfectPens, 2164),
        [RemoveDead] = new(PenTexts.RemoveDead, 30041),
        [TakeOutGrown] = new(PenTexts.TakeOutGrown, 30014),
        [GrindFeed] = new(PenTexts.GrindFeed, 0),
    };
}
