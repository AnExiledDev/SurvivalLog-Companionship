using System;
using System.Collections.Generic;
using System.Linq;

namespace Companionship.Core;

/// <summary>
/// The two action rows the mod adds to Config_Action so she can read and sit, and which furniture each one is for.
/// Each row copies a stock action for its pose and sound, and swaps the effect for 8011, which gives and takes nothing.
/// She runs them on furniture whose buttons don't hold them, so the game finds no button to count a use, a daily limit
/// or a cooldown against. The rows only live in memory: no save holds an action, so removing the mod leaves nothing.
/// </summary>
public static class PastimeRows
{
    /// <summary>Her reading action: a copy of 260, the bookshelf's Read.</summary>
    public const int ReadId = 6980;
    public const int ReadFrom = 260;

    /// <summary>Her sitting action: a copy of 1910, the sofa's Rest.</summary>
    public const int SitId = 6981;
    public const int SitFrom = 1910;

    /// <summary>Effect 8011 (Action/Furniture_Bar_Default): every number is 0, so it gives and takes nothing.</summary>
    public const int NothingEffect = 8011;

    /// <summary>
    /// The poses (Config_Show). 21 holds a book where she stands. 26 sits her down, lined up with the furniture's
    /// SitPoint, and the game skips the pose when the model has none.
    /// </summary>
    public const int ReadingShow = 21;
    public const int SittingShow = 26;

    /// <summary>The child of a furniture model that a sitter is lined up with.</summary>
    public const string SeatPoint = "SitPoint";

    /// <summary>How long she reads: the bookshelf's own length, an hour of game time.</summary>
    public const int ReadFor = 3600;

    /// <summary>How long she sits: 40 game minutes. The sofa's Rest is a 30 second try out.</summary>
    public const int SitFor = 2400;

    /// <summary>What the panel says she is doing while she sits: the sofa's "Rest".</summary>
    public const string SittingName = "Action_Name_1910";

    /// <summary>A bookshelf: furniture with a button that plays the reading pose.</summary>
    public static bool IsShelf(IEnumerable<int> buttonShows) => buttonShows.Contains(ReadingShow);

    /// <summary>
    /// A seat she can sit on: a sofa, or furniture with a button that sits you down, whose model has a SitPoint. The
    /// first half keeps her off toilets, computers, the treadmill and the massage chair, which have a SitPoint too.
    /// Plain chairs and stools have none; those are IsChair. The model is only looked at when the first half passes.
    /// </summary>
    public static bool IsSeat(string? modelName, IEnumerable<int> buttonShows, Func<bool> hasSeatPoint) =>
        ((modelName ?? "").Contains("Sofa", StringComparison.Ordinal) || buttonShows.Contains(SittingShow)) && hasSeatPoint();

    /// <summary>A plain chair or stool from ChairSeats. The mod gives its model a SitPoint before she sits on it.</summary>
    public static bool IsChair(string? modelName) => ChairSeats.Find(modelName) != null;
}
