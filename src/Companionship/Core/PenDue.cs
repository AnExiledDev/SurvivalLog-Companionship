using System;
using System.Collections.Generic;
using System.Linq;

namespace Companionship.Core;

/// <summary>The feed to grind next: which want it is for, the feed (0 when no ingredients) and how many are ready.</summary>
public sealed record GrindNext(int Want, int Feed, int Have);

/// <summary>A grown animal in a pen. Species is its Config_Husbandry row, DaysLeft how long it still lives.</summary>
public sealed record GrownAnimal(int Uid, int Species, float DaysLeft, bool IsKept, bool IsSick);

/// <summary>A stack the Feed Grinder could use. Need is its food kind (Config_Item.SubCategory).</summary>
public sealed record GrindStack(long ItemId, long OwnerId, int ItemConfigId, int Need, float DaysLeft, int TradeValue);

/// <summary>When the pen jobs are due and what they take. Pure, so the jobs and the tests share one rule.</summary>
public static class PenDue
{
    // The game's three states of a pen: clean, slightly dirty, very dirty (HusbandryRules.TidyTier).
    private const int SlightlyDirty = 1;
    private const int VeryDirty = 2;

    /// <summary>Whether the manure in the pen is bad enough for the picked line.</summary>
    public static bool IsDirty(int dung, int tidyTier, string when) => dung > 0 && when switch
    {
        "AnyDung" => true,
        "VeryDirty" => tidyTier >= VeryDirty,
        _ => tidyTier >= SlightlyDirty,
    };

    /// <summary>The Manure Trough is due at this percent of what it holds. A pen without the upgrade has no trough.</summary>
    public static bool IsTroughDue(int held, int cap, int percent) => held > 0 && cap > 0 && (long)held * 100 >= (long)cap * percent;

    /// <summary>How many days a pen's food lasts, the number its panel shows. A pen that eats nothing never runs out.</summary>
    public static float FoodDays(float food, float eatPerDay) => eatPerDay > 0 ? Math.Max(0, food) / eatPerDay : float.MaxValue;

    public static float FoodShort(float food, float eatPerDay, int days) => Math.Max(0, eatPerDay * days - Math.Max(0, food));

    public static bool IsSickEnough(int sick, string which) => which == "PlagueOnly" ? sick == Plague : sick > 0;

    /// <summary>The medicine for a sickness, the one made for it first, then Veterinary Medicine, which cures any.</summary>
    public static IReadOnlyList<int> Cures(int sick) => sick switch
    {
        Cold => new[] { 2406, AnyCure },
        Diarrhea => new[] { 2407, AnyCure },
        Plague => new[] { 2405, AnyCure },
        _ => new[] { AnyCure },
    };

    /// <summary>Disinfectant lasts 3 days and does nothing more while it lasts.</summary>
    public static bool IsDisinfectDue(float daysLeft, bool isAtRisk, string when) => daysLeft <= 0 && (when == "Always" || isAtRisk);

    /// <summary>
    /// The grown animals she takes out: per species, all but the number to keep, oldest first. One marked Keep always
    /// stays and counts as kept. A sick one stays until it is well, and counts too.
    /// </summary>
    public static IReadOnlyList<int> TakeOut(IEnumerable<GrownAnimal> grown, int keepOfEach)
    {
        var out_ = new List<int>();

        foreach (var species in grown.GroupBy(animal => animal.Species))
        {
            var free = species.Where(animal => !animal.IsKept && !animal.IsSick).OrderBy(animal => animal.DaysLeft).ThenBy(animal => animal.Uid).ToList();
            var spare = Math.Clamp(species.Count() - keepOfEach, 0, free.Count);

            out_.AddRange(free.Take(spare).Select(animal => animal.Uid));
        }

        return out_;
    }

    /// <summary>
    /// The stacks for one batch of feed: one of every food kind the recipe needs, then more in turn, spoils soonest first,
    /// up to count. have is what already sits in the grinder, by food kind. Null when a kind the recipe needs is missing.
    /// </summary>
    public static IReadOnlyList<GrindStack>? Ingredients(IEnumerable<GrindStack> stacks, IReadOnlyCollection<int> needs, IReadOnlyDictionary<int, int> have, int count)
    {
        var picked = new List<GrindStack>();
        var left = stacks.Where(stack => needs.Contains(stack.Need)).OrderBy(stack => stack.DaysLeft).ThenBy(stack => stack.TradeValue).ThenBy(stack => stack.ItemId).ToList();
        var inBin = have.Values.Sum();

        foreach (var need in needs.Distinct().Where(need => have.GetValueOrDefault(need) == 0))
        {
            if (left.Find(stack => stack.Need == need) is not { } first) return null;

            picked.Add(first);
            left.Remove(first);
        }

        while (inBin + picked.Count < count && left.Count > 0)
        {
            foreach (var need in needs.Distinct())
            {
                if (inBin + picked.Count >= count) break;

                if (left.Find(stack => stack.Need == need) is not { } next) continue;

                picked.Add(next);
                left.Remove(next);
            }
        }

        return picked;
    }

    /// <summary>
    /// What to grind next. Each want is one pen's feeds, or the one feed picked. The first want that is short and has the
    /// ingredients wins. When none has them, the first short one comes back with feed 0. Null when nothing is short.
    /// </summary>
    public static GrindNext? NextFeed(IReadOnlyList<IReadOnlyList<int>> wants, Func<int, int> count, int keepReady, Func<int, bool> canMake)
    {
        GrindNext? missing = null;

        for (var i = 0; i < wants.Count; i++)
        {
            var have = wants[i].Sum(count);

            if (have >= keepReady) continue;

            foreach (var feed in wants[i])
            {
                if (canMake(feed)) return new GrindNext(i, feed, have);
            }

            missing ??= new GrindNext(i, 0, have);
        }

        return missing;
    }

    /// <summary>The feed a recipe choice makes (Config_Item id). 0 for MyAnimals, which goes by the pens.</summary>
    public static int Feed(string recipe) => recipe switch
    {
        "RodentChowCake" => 30070,
        "OmnivoreBaitBall" => 30071,
        "FruityBait" => 30072,
        "CrackedSeedMix" => 30074,
        "QuailFeed" => 30075,
        "RabbitGrassCake" => 30076,
        "FishFeed" => 30077,
        "PoultryFeed" => 30073,
        _ => 0,
    };

    private const int Cold = 1;
    private const int Diarrhea = 2;
    private const int Plague = 3;
    private const int AnyCure = 30051;
}
