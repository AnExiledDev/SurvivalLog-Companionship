using System;
using System.Collections.Generic;
using Companionship.Core;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;

namespace Companionship.Adapters.Jobs;

/// <summary>What she puts in one planter: the item, how many, and for a seed the crop it grows.</summary>
internal sealed record PotPick(int ItemId, int Count, int PlantId);

/// <summary>
/// Plant (1610) and Fertilize (1611). Both buttons open a game window where the player picks the item, then the
/// window marks the planter as waiting (SetPendingPlant or SetPendingFertWork) and queues action 1611, whose effects
/// (AE_ConfirmPlantSeed, AE_AddFertilizer) plant or feed whatever is waiting. She skips the window: she picks the item
/// herself, marks the planter, and runs action 1611 through her own copy of button 1611. FarmHooks makes the effects
/// take the item from tagged storage and the stamina from her.
/// </summary>
internal abstract class ConfirmPotJob : IChoreJob
{
    /// <summary>Her copy of button 1611 that runs action 1611 with no window.</summary>
    private const int ConfirmRow = 7761001;
    private const int ConfirmAction = 1611;
    private const string PotWord = "pot";

    private readonly int _button;
    private readonly Dictionary<long, PotPick> _picked = new();

    protected ConfirmPotJob(int button, HomeStock storage)
    {
        _button = button;
        Storage = storage;
    }

    public int ActionId => _button;

    public virtual void OnSaveChanged()
    {
    }

    protected HomeStock Storage { get; }

    /// <summary>The planter needs this job now. Called for every planter on every Check, so it also sees the crops.</summary>
    protected abstract bool Needs(Pot pot);

    /// <summary>Why a planter that needs it is on the list.</summary>
    protected abstract Phrase Why { get; }

    /// <summary>Why she can't, when tagged storage has nothing she may use.</summary>
    protected abstract string NoPickWhy(FarmScene scene, Pot pot, ISettings settings, bool isChinese);

    /// <summary>What she would put in the planter now, null when tagged storage has nothing she may use.</summary>
    protected abstract PotPick? Pick(FarmScene scene, Pot pot, ISettings settings);

    /// <summary>Marks the planter as waiting for the pick, the way the game's window does.</summary>
    protected abstract void Pend(Pot pot, PotPick pick);

    /// <summary>The planter is still waiting for this pick, so nobody changed it while she walked.</summary>
    protected abstract bool IsPending(Pot pot, PotPick pick);

    /// <summary>Takes the mark off when it is still hers. A marked planter is never free again.</summary>
    protected abstract void Unpend(Pot pot, PotPick pick);

    /// <summary>The planter now has the pick in it.</summary>
    protected abstract bool Took(Pot pot, PotPick pick);

    /// <summary>The Last line after it worked.</summary>
    protected abstract string Detail(PotPick pick);

    public IReadOnlyList<JobCheck> Check(ISettings settings)
    {
        var checks = new List<JobCheck>();

        if (GameFarm.Scene() is not { } scene) return checks;

        var what = GameFarm.ButtonName(scene.Config, _button);

        foreach (var pot in GameFarm.Pots(scene))
        {
            if (!Needs(pot) || !GameFarm.IsFree(scene, pot) || GameFarm.Button(scene, pot.Furniture, _button) is not { } button) continue;

            checks.Add(CheckPot(scene, settings, pot, button, what));
        }

        return checks;
    }

    public JobPlan? Plan(JobCheck check, ISettings settings)
    {
        if (!GameFarm.TryId(check.Key, _button, PotWord, out var potId)) return null;

        if (GameFarm.Scene() is not { } scene || Startable(scene, potId) is not { } pot) return null;

        if (Pick(scene, pot, settings) is not { } pick || !GameFarm.EnsureRow(scene.Config, ConfirmRow, ConfirmAction, ConfirmAction)) return null;

        Pend(pot, pick);
        _picked[potId] = pick;

        return new JobPlan(potId, ConfirmRow) { OnArrive = () => IsStillPending(potId, pick) };
    }

    /// <summary>
    /// Done when the planter has what she picked. Any other end takes her mark off the planter, so the player and the
    /// robots can use it again.
    /// </summary>
    public JobOutcome Finish(JobCheck check, bool ranToEnd, ISettings settings)
    {
        var isChinese = GameLanguage.IsChinese();
        var potId = GameFarm.TryId(check.Key, _button, PotWord, out var id) ? id : 0;
        var scene = GameFarm.Scene();
        var pot = scene == null ? null : GameFarm.FindPot(scene, potId);

        if (!_picked.Remove(potId, out var pick)) return new JobOutcome(false, Array.Empty<WentEntry>(), "");

        if (pot != null && Took(pot, pick)) return new JobOutcome(true, Array.Empty<WentEntry>(), "") { Detail = Detail(pick) };

        if (pot != null && IsPending(pot, pick)) Unpend(pot, pick);

        return new JobOutcome(false, Array.Empty<WentEntry>(), ranToEnd ? FailWhy(scene, pick, isChinese) : "");
    }

    private JobCheck CheckPot(FarmScene scene, ISettings settings, Pot pot, ButtonState button, string what)
    {
        var isChinese = scene.IsChinese;
        var key = GameFarm.Key(_button, PotWord, pot.Id);

        if (button.IsLocked)
        {
            var lockWhy = string.IsNullOrWhiteSpace(button.LockText) ? FarmTexts.Locked.Pick(isChinese) : button.LockText;

            return new JobCheck(_button, key, JobState.Waiting, what, pot.Where, lockWhy);
        }

        if (Pick(scene, pot, settings) == null) return new JobCheck(_button, key, JobState.Waiting, what, pot.Where, NoPickWhy(scene, pot, settings, isChinese)) { NeedsYou = true };

        return new JobCheck(_button, key, JobState.Due, what, pot.Where, Why.Pick(isChinese));
    }

    /// <summary>The planter when it still needs the job, nobody else is on it, and its button can be pressed. Null otherwise.</summary>
    private Pot? Startable(FarmScene scene, long potId)
    {
        if (GameFarm.FindPot(scene, potId) is not { } pot || !Needs(pot) || !GameFarm.IsFree(scene, pot)) return null;

        return GameFarm.Button(scene, pot.Furniture, _button) is { IsLocked: false } ? pot : null;
    }

    private bool IsStillPending(long potId, PotPick pick) =>
        GameFarm.Scene() is { } scene && GameFarm.FindPot(scene, potId) is { } pot && IsPending(pot, pick);

    /// <summary>The game's effect says nothing to her when it skips, so the likely reason is read back from storage.</summary>
    private string FailWhy(FarmScene? scene, PotPick pick, bool isChinese)
    {
        if (scene != null && GameFarm.Tagged(Storage, scene.Items, pick.ItemId) < pick.Count) return FarmTexts.ShortOf.Say(isChinese, GameFarm.ItemName(pick.ItemId));

        return FarmTexts.DidNotTake.Pick(isChinese);
    }
}
