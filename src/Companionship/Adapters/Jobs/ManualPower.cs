using System;
using System.Collections.Generic;
using Companionship.Core;
using ExiledToolkit.Game;
using GameCore.HotUpdate.Battle.Logic;

namespace Companionship.Adapters.Jobs;

/// <summary>
/// Manual Power Generation (button 1703 on the treadmill and the hand-cranked generator, action 1902, 600 seconds).
/// The action's effect (AE_MarkManualPowerActive) marks the machine as making power while she runs on it
/// for anyone running the action. She does it when the batteries are under the line picked.
/// </summary>
internal sealed class ManualPower : IChoreJob
{
    private const int Job = 1703;
    private const string Key = "1703:power";

    private int _percentBefore;

    public int ActionId => Job;

    public IReadOnlyList<JobCheck> Check(ISettings settings)
    {
        if (GameHouse.Scene() is not { } scene || Battery(scene) is not { } battery || Machine(scene) is not { } machine) return Array.Empty<JobCheck>();

        var (stored, capacity) = battery;

        if (capacity <= 0) return Array.Empty<JobCheck>();

        var what = GameHouse.ButtonName(scene, Job);
        var where = GameHouse.Name(scene, machine.Furniture);
        var isChinese = scene.IsChinese;
        var below = settings.Number(Settings.ManualPowerBelow);
        var percent = HouseDue.PowerPercent(stored, capacity);

        if (!HouseDue.IsPowerLow(stored, capacity, below)) return new[] { new JobCheck(Job, Key, JobState.NotDue, what, where, HouseTexts.PowerFine.Say(isChinese, percent, below)) };

        if (machine.Button.IsLocked)
        {
            var why = machine.Button.LockText.Length > 0 ? machine.Button.LockText : RepairTexts.NotNow.Pick(isChinese);

            return new[] { new JobCheck(Job, Key, JobState.Waiting, what, where, why) };
        }

        return new[] { new JobCheck(Job, Key, JobState.Due, what, where, HouseTexts.PowerLow.Say(isChinese, percent)) };
    }

    public JobPlan? Plan(JobCheck check, ISettings settings)
    {
        if (GameHouse.Scene() is not { } scene || Machine(scene) is not { } machine || machine.Button.IsLocked) return null;

        _percentBefore = Battery(scene) is { } battery ? HouseDue.PowerPercent(battery.Stored, battery.Capacity) : 0;

        return new JobPlan(machine.Furniture.InstanceId, Job);
    }

    public JobOutcome Finish(JobCheck check, bool ranToEnd, ISettings settings)
    {
        var isChinese = GameLanguage.IsChinese();

        if (!ranToEnd) return new JobOutcome(false, Array.Empty<WentEntry>(), HerTexts.Interrupted.Pick(isChinese));

        var after = GameHouse.Scene() is { } scene && Battery(scene) is { } battery ? HouseDue.PowerPercent(battery.Stored, battery.Capacity) : _percentBefore;

        return new JobOutcome(true, Array.Empty<WentEntry>(), "") { Detail = HouseTexts.Charged.Say(isChinese, _percentBefore, after) };
    }

    /// <summary>The power stored and what the batteries hold, from the power panel's numbers.</summary>
    private static (float Stored, float Capacity)? Battery(HomeScene scene) =>
        scene.World._PowerManager is { } power ? (power.CurrentStoredPower, power.TotalCapacity) : null;

    /// <summary>The first machine in the home with the button showing, unlocked ones first.</summary>
    private static (Furniture Furniture, ButtonState Button)? Machine(HomeScene scene)
    {
        (Furniture Furniture, ButtonState Button)? locked = null;

        foreach (var furniture in GameHouse.WithButton(scene, Job))
        {
            if (GameHouse.Button(scene, furniture, Job) is not { } button) continue;

            if (!button.IsLocked) return (furniture, button);

            locked ??= (furniture, button);
        }

        return locked;
    }
}
