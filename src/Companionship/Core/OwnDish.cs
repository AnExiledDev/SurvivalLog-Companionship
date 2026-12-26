using System;
using System.Collections.Generic;
using System.Linq;

namespace Companionship.Core;

public enum OwnDishStep
{
    /// <summary>She has no dish of her own coming.</summary>
    None,

    /// <summary>Her stove is still cooking it.</summary>
    Wait,

    /// <summary>She eats Food.</summary>
    Eat,

    /// <summary>Her dish is there but she may not eat it: it spoiled, or it is on the Never list. She doesn't cook again.</summary>
    CantEat,

    /// <summary>Her dish is gone from the home: you ate it, sold it or took it along.</summary>
    Gone,
}

/// <summary>What she does about her own dish. Food is set for Eat, and Why for CantEat.</summary>
public sealed record OwnDishLook(OwnDishStep Step, EatFood? Food = null, string Why = "");

/// <summary>
/// The dish she cooks for herself, from the moment the stove starts until she eats it. The game rolls the quality when
/// the dish is done, so she looks for any of the items the recipe can make. Cooking Hub, or you, may move the dish off
/// the stove, so she looks for it in every storage at home, tagged for her meals or not. It is her own extra dish, so
/// the dishes she leaves for you don't count against it, but she never eats a food on the Never list. She cooks once
/// for a hunger. When that dish goes missing she may cook once more. After that, or when her dish is there but she
/// may not eat it, she cooks again only once she has eaten, is full, or RetryHours have passed, so she can't cook
/// over and over without eating and doesn't go hungry for good either.
/// </summary>
public sealed class OwnDish
{
    public const int CooksPerHunger = 2;

    /// <summary>Game hours after her last cook when she may start over.</summary>
    public const double RetryHours = 12;

    private IReadOnlyCollection<int> _makes = Array.Empty<int>();
    private int _cooks;
    private double _cookedAt;

    /// <summary>The stove cooking her dish, 0 when no dish of hers is in play.</summary>
    public long StoveId { get; private set; }

    /// <summary>How many times she has cooked for herself since she last ate or was full.</summary>
    public int Cooks => _cooks;

    /// <summary>True when she may start cooking for herself: no dish of hers is in play, and she hasn't used up her cooks for this hunger.</summary>
    public bool MayCook => StoveId == 0 && _cooks < CooksPerHunger;

    /// <summary>True when she may cook a recipe that can make these items: none of them is on the Never list.</summary>
    public static bool MayCookDish(IEnumerable<int> makes, ISettings settings)
    {
        var never = settings.Ids(Settings.EatNever);

        return !makes.Any(never.Contains);
    }

    /// <summary>
    /// True when she has cooked, can't cook again yet, and her last cook is RetryHours old. A clock that went back means
    /// another save was loaded, so that counts too. Ask only when her stove isn't cooking.
    /// </summary>
    public bool MayStartOver(double nowHours) => _cooks > 0 && !MayCook && (nowHours - _cookedAt >= RetryHours || nowHours < _cookedAt);

    /// <summary>She started a stove for herself. Makes is every item the recipe can turn out, one per quality.</summary>
    public void Cooked(long stoveId, IReadOnlyCollection<int> makes, double nowHours = 0)
    {
        _cookedAt = nowHours;
        StoveId = stoveId;
        _makes = makes;
        _cooks++;
    }

    /// <summary>She ate, or she isn't hungry any more. Her dish, if one is left, is a dish like any other now.</summary>
    public void Reset()
    {
        StoveId = 0;
        _makes = Array.Empty<int>();
        _cooks = 0;
    }

    /// <summary>
    /// What she does about her dish, from whether her stove still cooks and the food at home: her stove and every
    /// storage, each stack with its owner. A stack on her stove goes first, since that one is surely hers.
    /// </summary>
    public OwnDishLook Next(bool isStoveCooking, IReadOnlyList<EatFood> home, ISettings settings)
    {
        if (StoveId == 0) return new OwnDishLook(OwnDishStep.None);

        var stoveId = StoveId;
        var mine = home
            .Where(stack => stack.Count > 0 && _makes.Contains(stack.ItemId))
            .OrderByDescending(stack => stack.OwnerId == stoveId)
            .ThenBy(stack => stack.DaysLeft)
            .ThenBy(stack => stack.InstanceId)
            .ToList();
        var onStove = mine.FirstOrDefault(stack => stack.OwnerId == stoveId);

        // While the stove still cooks, a stack somewhere else may be one the player made before, so she waits for hers.
        if (isStoveCooking && onStove == null) return new OwnDishLook(OwnDishStep.Wait);

        var never = settings.Ids(Settings.EatNever);

        if (mine.FirstOrDefault(stack => stack.DaysLeft > 0 && !never.Contains(stack.ItemId)) is { } food) return new OwnDishLook(OwnDishStep.Eat, food);

        if (mine.Count > 0)
        {
            var why = mine[0].DaysLeft > 0 ? $"{mine[0].Name} is on her Never list" : $"{mine[0].Name} has spoiled";

            return new OwnDishLook(OwnDishStep.CantEat, Why: why);
        }

        StoveId = 0;
        _makes = Array.Empty<int>();

        return new OwnDishLook(OwnDishStep.Gone);
    }
}
