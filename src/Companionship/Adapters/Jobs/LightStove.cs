using System;
using System.Collections.Generic;
using System.Linq;
using Companionship.Core;
using ExiledToolkit.Game;
using GameCore.HotUpdate.Battle.Logic;

namespace Companionship.Adapters.Jobs;

/// <summary>
/// Light the Stove (button 1776 on the stove, action 1944, which only opens the stove's panel). When the stove's room
/// reads colder than the word picked, she walks to the stove, puts fuel from Fuel tagged storage in its tray one item
/// at a time the way the panel does (Furniture.OnHeaterFuelAdd) and turns it on (Furniture.OnHeaterToggle). The room's
/// word is the one the game shows the player for that room.
/// </summary>
internal sealed class LightStove : IChoreJob
{
    private const int Job = 1776;

    /// <summary>The most items she puts in one go. The tray is full long before this.</summary>
    private const int MaxAdds = 60;

    private readonly TaggedStorage _storage;
    private readonly Dictionary<int, int> _added = new();
    private string _stoveName = "";
    private bool _isLit;
    private bool _hasFuel;
    private bool _hadFuelToAdd;

    public LightStove(TaggedStorage storage) => _storage = storage;

    public int ActionId => Job;

    public IReadOnlyList<JobCheck> Check(ISettings settings)
    {
        if (GameHouse.Scene() is not { } scene) return Array.Empty<JobCheck>();

        var rows = new List<JobCheck>();

        foreach (var stove in GameHouse.WithButton(scene, Job))
        {
            if (Row(scene, stove, settings) is { } row) rows.Add(row);
        }

        return rows;
    }

    public JobPlan? Plan(JobCheck check, ISettings settings)
    {
        if (GameHouse.Scene() is not { } scene || !GameHouse.TryId(check.Key, Job, "stove", out var id)) return null;

        if (GameHouse.Find(scene, id, Job) is not { } stove || GameHouse.Button(scene, stove, Job) is not { IsLocked: false }) return null;

        _added.Clear();
        _isLit = false;
        _hasFuel = false;
        _hadFuelToAdd = false;
        _stoveName = GameHouse.Name(scene, stove);

        return new JobPlan(stove.InstanceId, Job) { OnArrive = () => Light(id) };
    }

    public JobOutcome Finish(JobCheck check, bool ranToEnd, ISettings settings)
    {
        var isChinese = GameLanguage.IsChinese();
        var went = _added.Select(added => Went(added.Key, added.Value)).ToList();

        _added.Clear();

        if (!_isLit) return new JobOutcome(false, went, HouseTexts.WhyNotLit(_hasFuel, _hadFuelToAdd)?.Pick(isChinese) ?? NoFuelText(isChinese));

        return new JobOutcome(true, went, "") { Detail = HouseTexts.StoveLit.Say(isChinese, _stoveName) };
    }

    private JobCheck? Row(HomeScene scene, Furniture stove, ISettings settings)
    {
        if (GameHouse.Button(scene, stove, Job) is not { } button || Tray(stove) is not { IsFuelHeater: true } tray) return null;

        var key = GameHouse.Key(Job, "stove", stove.InstanceId);
        var what = GameHouse.ButtonName(scene, Job);
        var where = GameHouse.Name(scene, stove);
        var isChinese = scene.IsChinese;

        if (IsBurning(scene, stove, tray)) return new JobCheck(Job, key, JobState.NotDue, what, where, HouseTexts.StoveBurning.Pick(isChinese));

        var area = EnvAreaHelper.GetFurnitureAreaId(stove);

        if (area <= 0) return null;

        var tier = Tier(area);
        var word = RoomTemperatureHelper.GetTierLabel(tier) ?? "";
        var room = EnvAreaHelper.GetAreaDisplayName(area) ?? where;

        if (!StoveWarmth.NeedsFire(tier, settings.Choice(Settings.StoveKeepAtLeast))) return new JobCheck(Job, key, JobState.NotDue, what, where, HouseTexts.RoomFine.Say(isChinese, word, room));

        if (!tray.HasFuel() && GameHouse.Fuel(scene, _storage).Count == 0)
        {
            return new JobCheck(Job, key, JobState.Waiting, what, where, NoFuelText(isChinese)) { NeedsYou = true };
        }

        if (button.IsLocked) return new JobCheck(Job, key, JobState.Waiting, what, where, button.LockText.Length > 0 ? button.LockText : RepairTexts.NotNow.Pick(isChinese));

        return new JobCheck(Job, key, JobState.Due, what, where, HouseTexts.RoomCold.Say(isChinese, word, room));
    }

    /// <summary>
    /// Fills the tray from Fuel tagged storage, cheapest fuel first, and turns the stove on. Returns false so the panel
    /// action never runs.
    /// </summary>
    private bool Light(long stoveId)
    {
        if (GameHouse.Scene() is not { } scene || GameHouse.Find(scene, stoveId, Job) is not { } stove || Tray(stove) is not { } tray) return false;

        var queue = new Queue<FuelStack>(FuelOrder.Pick(GameHouse.Fuel(scene, _storage), "CheapestFirst"));
        var adds = 0;

        _hadFuelToAdd = queue.Count > 0;

        while (!tray.IsFull() && queue.Count > 0 && adds < MaxAdds)
        {
            var stack = queue.Peek();
            var before = tray.GetTotalRemainingBurnValue();

            stove.OnHeaterFuelAdd(stack.ItemId);
            adds++;

            if (tray.GetTotalRemainingBurnValue() <= before)
            {
                queue.Dequeue();
                continue;
            }

            _added[stack.ItemConfigId] = _added.GetValueOrDefault(stack.ItemConfigId) + 1;

            if (scene.Items.GetItemData(stack.ItemId) is not { } left || left.OwnerId != stack.OwnerId || left.ItemCount <= 0) queue.Dequeue();
        }

        if (tray.HasFuel() && scene.World._PowerManager is { } power && !power.GetGeneratorState(stoveId)) stove.OnHeaterToggle();

        _hasFuel = tray.HasFuel();
        _isLit = IsBurning(scene, stove, tray);

        return false;
    }

    /// <summary>The word the game shows for the room, worked out the way it does for the player's own room.</summary>
    private static int Tier(int area)
    {
        var temperature = EnvAreaHelper.GetAreaTemperature(area) - RoomTemperatureHelper.GetWeatherCold();
        var mild = RoomTemperatureHelper.GetThreshold("RoomTemp_MildColdThreshold");
        var warm = RoomTemperatureHelper.GetThreshold("RoomTemp_WarmThreshold");
        var comfort = RoomTemperatureHelper.GetThreshold("RoomTemp_ComfortThreshold");

        return StoveWarmth.Tier(temperature, mild, warm, comfort, RoomTemperatureHelper.IsColdwaveActive(), EnvAreaHelper.IsAreaAcPowered(area), RoomTemperatureHelper.GetPersonalColdResistTiers());
    }

    private static bool IsBurning(HomeScene scene, Furniture stove, GeneratorFuelComponent tray) =>
        tray.HasFuel() && scene.World._PowerManager is { } power && power.GetGeneratorState(stove.InstanceId);

    private static GeneratorFuelComponent? Tray(Furniture stove) => AgentTools.GetAgentComponent<GeneratorFuelComponent>(stove);

    private WentEntry Went(int itemConfigId, int count)
    {
        var look = GameLooks.Item(itemConfigId);

        return new WentEntry(0, "", 0, itemConfigId, count, look?.Name ?? "", look?.Icon ?? "", _stoveName, "");
    }

    private string NoFuelText(bool isChinese) => HouseTexts.NoFuel.Say(isChinese, _storage.TagName(GameHouse.FuelTag));
}
