using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Companionship.Core;
using ExiledToolkit.Game;
using GameCore.HotUpdate.Battle.Logic;

namespace Companionship.Adapters.Jobs;

/// <summary>
/// Fuel the Generators (button 1755 on the fuel generators, action 1935, which only opens the generator's panel). A
/// generator whose fuel runs out within the hours picked gets fuel from Fuel tagged storage, one item at a time the
/// way the panel does it (Furniture.OnFuelGeneratorFuelAdd), until its tray is full. The one that runs out first goes
/// first. She never turns a generator on or off; the game starts it on its own when it is set to.
/// </summary>
internal sealed class FuelGenerators : IChoreJob
{
    private const int Job = 1755;
    private const string Kind = "generator";

    /// <summary>The most items she puts in one go. The tray is full long before this.</summary>
    private const int MaxAdds = 60;

    private readonly TaggedStorage _storage;
    private readonly Dictionary<int, int> _added = new();
    private string _name = "";
    private float _secondsBefore;
    private float _secondsAfter;

    public FuelGenerators(TaggedStorage storage) => _storage = storage;

    public int ActionId => Job;

    public IReadOnlyList<JobCheck> Check(ISettings settings)
    {
        if (GameHouse.Scene() is not { } scene) return Array.Empty<JobCheck>();

        var generators = Generators(scene);
        var hoursLeft = settings.Number(Settings.GeneratorsHoursLeft);
        var due = FuelOrder.Due(generators.Select(generator => generator.Fuel), hoursLeft);
        var hasFuel = GameHouse.Fuel(scene, _storage).Count > 0;
        var rows = due.Select(fuel => generators.First(generator => generator.Fuel.Id == fuel.Id)).Select(generator => Row(scene, generator, true, hasFuel)).ToList();

        rows.AddRange(generators.Where(generator => due.All(fuel => fuel.Id != generator.Fuel.Id)).Select(generator => Row(scene, generator, false, hasFuel)));

        return rows;
    }

    public JobPlan? Plan(JobCheck check, ISettings settings)
    {
        if (GameHouse.Scene() is not { } scene || !GameHouse.TryId(check.Key, Job, Kind, out var id)) return null;

        if (GameHouse.Find(scene, id, Job) is not { } generator || GameHouse.Button(scene, generator, Job) is not { IsLocked: false }) return null;

        _added.Clear();
        _name = GameHouse.Name(scene, generator);
        _secondsBefore = Tray(generator)?.GetRemainingGameSeconds() ?? 0;
        _secondsAfter = _secondsBefore;

        return new JobPlan(generator.InstanceId, Job) { OnArrive = () => AddFuel(id, settings) };
    }

    public JobOutcome Finish(JobCheck check, bool ranToEnd, ISettings settings)
    {
        var isChinese = GameLanguage.IsChinese();
        var went = _added.Select(added => Went(added.Key, added.Value)).ToList();

        _added.Clear();

        if (went.Count == 0) return new JobOutcome(false, went, HouseTexts.NoFuel.Say(isChinese, _storage.TagName(GameHouse.FuelTag)));

        return new JobOutcome(true, went, "") { Detail = HouseTexts.Fuelled.Say(isChinese, _name, Hours(_secondsBefore), Hours(_secondsAfter)) };
    }

    private JobCheck Row(HomeScene scene, (Furniture Furniture, GeneratorFuel Fuel, ButtonState Button) generator, bool isDue, bool hasFuel)
    {
        var key = GameHouse.Key(Job, Kind, generator.Furniture.InstanceId);
        var what = GameHouse.ButtonName(scene, Job);
        var where = GameHouse.Name(scene, generator.Furniture);
        var isChinese = scene.IsChinese;
        var hours = Hours(generator.Fuel.SecondsLeft);

        if (generator.Fuel.IsFull) return new JobCheck(Job, key, JobState.NotDue, what, where, HouseTexts.TrayFull.Pick(isChinese));

        if (!isDue) return new JobCheck(Job, key, JobState.NotDue, what, where, HouseTexts.FuelFine.Say(isChinese, hours));

        if (!hasFuel) return new JobCheck(Job, key, JobState.Waiting, what, where, HouseTexts.NoFuel.Say(isChinese, _storage.TagName(GameHouse.FuelTag))) { NeedsYou = true };

        if (generator.Button.IsLocked)
        {
            var why = generator.Button.LockText.Length > 0 ? generator.Button.LockText : RepairTexts.NotNow.Pick(isChinese);

            return new JobCheck(Job, key, JobState.Waiting, what, where, why);
        }

        return new JobCheck(Job, key, JobState.Due, what, where, HouseTexts.FuelLow.Say(isChinese, hours));
    }

    /// <summary>Puts fuel in until the tray is full or the fuel runs out. Returns false so the panel action never runs.</summary>
    private bool AddFuel(long generatorId, ISettings settings)
    {
        if (GameHouse.Scene() is not { } scene || GameHouse.Find(scene, generatorId, Job) is not { } generator || Tray(generator) is not { } tray) return false;

        var queue = new Queue<FuelStack>(FuelOrder.Pick(GameHouse.Fuel(scene, _storage), settings.Choice(Settings.GeneratorsWhich)));
        var adds = 0;

        while (!tray.IsFull() && queue.Count > 0 && adds < MaxAdds)
        {
            var stack = queue.Peek();
            var before = tray.GetTotalRemainingBurnValue();

            generator.OnFuelGeneratorFuelAdd(stack.ItemId);
            adds++;

            if (tray.GetTotalRemainingBurnValue() <= before)
            {
                queue.Dequeue();
                continue;
            }

            _added[stack.ItemConfigId] = _added.GetValueOrDefault(stack.ItemConfigId) + 1;

            if (scene.Items.GetItemData(stack.ItemId) is not { } left || left.OwnerId != stack.OwnerId || left.ItemCount <= 0) queue.Dequeue();
        }

        _secondsAfter = tray.GetRemainingGameSeconds();

        return false;
    }

    /// <summary>Every fuel generator in the home with its fuel and button. The stove shares the fuel component and is left out.</summary>
    private static List<(Furniture Furniture, GeneratorFuel Fuel, ButtonState Button)> Generators(HomeScene scene)
    {
        var found = new List<(Furniture, GeneratorFuel, ButtonState)>();

        foreach (var furniture in GameHouse.WithButton(scene, Job))
        {
            if (Tray(furniture) is not { IsFuelHeater: false } tray || GameHouse.Button(scene, furniture, Job) is not { } button) continue;

            found.Add((furniture, new GeneratorFuel(furniture.InstanceId, tray.GetRemainingGameSeconds(), tray.IsFull()), button));
        }

        return found;
    }

    private static GeneratorFuelComponent? Tray(Furniture furniture) => AgentTools.GetAgentComponent<GeneratorFuelComponent>(furniture);

    private static string Hours(float seconds) => (Math.Max(0, seconds) / FuelOrder.SecondsPerHour).ToString("0.#", CultureInfo.InvariantCulture);

    private WentEntry Went(int itemConfigId, int count)
    {
        var look = GameLooks.Item(itemConfigId);

        return new WentEntry(0, "", 0, itemConfigId, count, look?.Name ?? "", look?.Icon ?? "", _name, "");
    }
}
