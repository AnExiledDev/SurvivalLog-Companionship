using System;
using System.Collections.Generic;
using System.Linq;

namespace Companionship.Core;

/// <summary>
/// One of her own action rows: a copy of a stock one under a new id. During is how long it runs, in game seconds.
/// Doing is the text key the panel shows while she is on it, or null for the stock row's.
/// </summary>
public sealed record PastimeRow(int Id, int CopyFrom, int During, string? Doing = null);

/// <summary>
/// The action rows the mod adds to Config_Action for her pastimes, and which furniture each one is for. Each row copies
/// a stock action for its pose, and swaps the effect for 8011, which gives and takes nothing. The 94xx ones are the
/// poses the game has its own neighbors idle in. She runs them on furniture whose buttons don't hold them, so the game
/// finds no button to count a use, a daily limit or a cooldown against. The rows only live in memory: no save holds an
/// action, so removing the mod leaves nothing.
/// </summary>
public static class PastimeRows
{
    /// <summary>The bookshelf's Read, for as long as it runs there, an hour of game time.</summary>
    public static readonly PastimeRow Read = new(6980, 260, 3600);

    /// <summary>The sofa's Rest, which is a 30 second try out. She sits for 40 game minutes.</summary>
    public static readonly PastimeRow Sit = new(6981, 1910, 2400, "Action_Name_1910");

    public static readonly PastimeRow Window = new(6982, 9439, 1800);

    public static readonly PastimeRow Water = new(6983, 9452, 1200);

    /// <summary>The harvest pose, shown as the plant's Clean button.</summary>
    public static readonly PastimeRow Tend = new(6984, 9453, 1200, "Action_NameDoing_1616");

    /// <summary>The look out of a window, shown as the picture's Admire button. The button's own pose is a sigh.</summary>
    public static readonly PastimeRow Art = new(6985, 9439, 1200, "Action_NameDoing_1911");

    public static readonly PastimeRow Tidy = new(6986, 9436, 1800);

    public static readonly PastimeRow Yoga = new(6987, 9438, 2400);

    public static readonly PastimeRow Stretch = new(6988, 9454, 1200);

    public static readonly PastimeRow Dance = new(6989, 9455, 1800);

    public static readonly PastimeRow SitOnFloor = new(6990, 9447, 3600);

    public static readonly IReadOnlyList<PastimeRow> All =
        new[] { Read, Sit, Window, Water, Tend, Art, Tidy, Yoga, Stretch, Dance, SitOnFloor };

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

    /// <summary>The cleaning pose (toilets, sinks and baths) and the one for opening a storage.</summary>
    public const int CleaningShow = 177;
    public const int OpeningShow = 37;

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

    /// <summary>A plant she can fuss over: a potted plant, or a planter with something growing in it.</summary>
    public static bool IsPlant(string? modelName, Func<bool> isGrowing) =>
        (modelName ?? "").StartsWith("P_Plant_", StringComparison.Ordinal) || isGrowing();

    /// <summary>
    /// A picture or drawing board she can look at. It needs a spot to stand at (HasSpot) or to stand on the floor itself,
    /// since the game can't find a side to stand at for one that hangs on a wall.
    /// </summary>
    public static bool IsArt(string? modelName, bool hasSpot, bool isOnFloor)
    {
        var name = modelName ?? "";
        var isArt = name.StartsWith("P_WallPictures_", StringComparison.Ordinal)
            || name.StartsWith("P_HangingPictures_", StringComparison.Ordinal)
            || name.StartsWith("P_DrawingBoard_", StringComparison.Ordinal);

        return isArt && (hasSpot || isOnFloor);
    }

    /// <summary>
    /// Something she can clean around: a sink, bath or toilet, or a cabinet, cupboard or shelf that opens. Doors,
    /// windows and boxes open with the same pose, so storage goes by the model's name.
    /// </summary>
    public static bool IsTidied(string? modelName, IEnumerable<int> buttonShows)
    {
        var shows = buttonShows as ICollection<int> ?? buttonShows.ToList();

        if (shows.Contains(CleaningShow)) return true;

        return shows.Contains(OpeningShow) && StorageModels.Any(start => (modelName ?? "").StartsWith(start, StringComparison.Ordinal));
    }

    public static bool IsYogaMat(string? modelName) => (modelName ?? "").StartsWith("P_YogaMat_", StringComparison.Ordinal);

    private static readonly string[] StorageModels = { "P_Cabinet_", "P_Cupboard_", "P_Shelf_", "P_Bookshelves_", "P_Showcase_", "P_Refrigerator_" };
}
