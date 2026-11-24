using System;
using System.Collections.Generic;
using System.Linq;
using Companionship.Core;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;

namespace Companionship.Adapters.Jobs;

/// <summary>
/// Cook Hot Pot, button 2123 on a hot pot. She fills an empty pot with food from tagged storage and starts it. The
/// Cook button opens a screen, so the work happens when she gets to the pot.
/// </summary>
internal sealed class CookHotPot : IChoreJob
{
    private const int Button = 2123;
    private const string PotStart = "2123:pot:";

    private readonly GameKitchen _kitchen;
    private readonly HashSet<string> _started = new();

    public CookHotPot(GameKitchen kitchen)
    {
        _kitchen = kitchen;
    }

    public int ActionId => Button;

    public IReadOnlyList<JobCheck> Check(ISettings settings)
    {
        var checks = new List<JobCheck>();

        var isChinese = GameLanguage.IsChinese();
        var what = GameLooks.JobName(Button);

        foreach (var pot in _kitchen.HotPots())
        {
            checks.Add(CheckPot(pot, what, settings, isChinese));
        }

        return checks;
    }

    public JobPlan? Plan(JobCheck check, ISettings settings)
    {
        _started.Remove(check.Key);

        if (!TryPot(check.Key, out var potId) || !_kitchen.HotPots().Any(pot => pot.Id == potId && pot.IsEmpty && pot.HasPower)) return null;

        return new JobPlan(potId, Button) { OnArrive = () => Fill(check.Key, potId, settings) };
    }

    public JobOutcome Finish(JobCheck check, bool ranToEnd, ISettings settings)
    {
        var isChinese = GameLanguage.IsChinese();
        var hasStarted = _started.Remove(check.Key);

        if (!ranToEnd || !hasStarted || !TryPot(check.Key, out var potId)) return new JobOutcome(false, Array.Empty<WentEntry>(), (hasStarted ? HerTexts.Interrupted : KitchenTexts.PotNotStarted).Pick(isChinese));

        return new JobOutcome(true, Array.Empty<WentEntry>(), "") { Detail = KitchenTexts.PotCooks.Say(isChinese, check.Where) };
    }

    /// <summary>A pot with food in it rests. An empty one waits for power and food.</summary>
    private JobCheck CheckPot(HotPot pot, string what, ISettings settings, bool isChinese)
    {
        var key = PotStart + pot.Id;

        if (!pot.IsEmpty) return new JobCheck(Button, key, JobState.NotDue, what, pot.Name, KitchenTexts.PotInUse.Pick(isChinese));

        if (!pot.HasPower) return new JobCheck(Button, key, JobState.Waiting, what, pot.Name, KitchenTexts.PotNoPower.Pick(isChinese)) { NeedsYou = true };

        if (PickFood(pot, settings).Count == 0) return new JobCheck(Button, key, JobState.Waiting, what, pot.Name, KitchenTexts.PotNoFood.Pick(isChinese));

        return new JobCheck(Button, key, JobState.Due, what, pot.Name, KitchenTexts.PotEmpty.Pick(isChinese));
    }

    /// <summary>Fills the pot when she gets there. The food is read again, since it may have moved.</summary>
    private bool Fill(string key, long potId, ISettings settings)
    {
        if (_kitchen.HotPots().FirstOrDefault(pot => pot.Id == potId) is not { IsEmpty: true } pot) return false;

        var food = PickFood(pot, settings);

        if (food.Count == 0 || !_kitchen.StartHotPot(potId, food)) return false;

        _started.Add(key);

        return true;
    }

    private IReadOnlyList<FoodStack> PickFood(HotPot pot, ISettings settings) =>
        CookHotPotRule.PickFood(_kitchen.Food(GameKitchen.IsCookable), pot.MaxFood, settings.IsOn(Settings.CookingSpoilsSoonestFirst));

    private static bool TryPot(string key, out long potId)
    {
        potId = 0;

        return key.StartsWith(PotStart, StringComparison.Ordinal) && long.TryParse(key.Substring(PotStart.Length), out potId);
    }
}
