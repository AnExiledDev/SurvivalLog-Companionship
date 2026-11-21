using Companionship.Core;
using ExiledToolkit;

namespace Companionship.Tests;

/// <summary>
/// A home for the page tests: her at the stove, one planter to water, a skipped repair, a full fridge and a shopping
/// bag by the door. Every setting starts at its default; a test passes the ones it changes.
/// </summary>
internal static class SampleView
{
    public const int Carrot = 2117;
    public const int CarrotSeeds = 15026;
    public const int PotatoSeeds = 15030;
    public const int CornSeeds = 15040;
    public const int Plank = 20302;
    public const int Nails = 2400;
    public const int Rope = 20330;
    public const int Dishes = 1002;

    public static readonly ClickMenuView NothingToDo = new("", "", Array.Empty<ItemCount>(), 0);

    public static PanelView Home(Dictionary<Setting, string>? changed = null, ClickMenuView? menu = null, string pausedFor = "") =>
        new(
            new HerView("Ann", "GirlNextDoor", "Cooking", "Kitchen", 62, 80, 55) { PausedFor = pausedFor, IsHome = true },
            new[]
            {
                new UpNextRow(new JobCheck(1615, "1615:planter:3", JobState.Due, "Water the Planter", "Garden", "It is dry"), UpNextGroup.Due, false),
                new UpNextRow(new JobCheck(9121, "9121:window:1", JobState.Due, "Repair the Window", "Kitchen", "It is at 50%"), UpNextGroup.Skipped, false),
            },
            new[] { new WentEntry(3, "08:40", 1617, Carrot, 4, "", "", "Fridge", "") },
            new[] { new NeedItem("No seeds", "Plant has nothing to plant.", "", "farm", "Open Farm") },
            new[] { new StorageView(1, "Fridge", "", new[] { Dishes, 1004 }, 19, 20) },
            new[] { new BagItem(1, Carrot, 2, "The fridge is full") },
            Settings.All.ToDictionary(setting => setting.Name, setting => changed != null && changed.TryGetValue(setting, out var value) ? value : setting.Default),
            new Dictionary<int, string> { [1617] = "Today 08:40" },
            menu ?? NothingToDo,
            3,
            "09:15")
        {
            Jobs = Chores.Tabs.SelectMany(tab => tab.Jobs).ToDictionary(job => job.ActionId, job => new JobLook(job.Name, $"res/icon/{job.ActionId}.png", "")),
            Items = new Dictionary<int, ItemLook>
            {
                [Carrot] = new("Carrot", ""),
                [CarrotSeeds] = new("Carrot Seeds", ""),
                [PotatoSeeds] = new("Potato Seeds", ""),
                [Plank] = new("Plank", ""),
                [Nails] = new("Nails", ""),
                [Rope] = new("Rope", ""),
            },
            Tags = new Dictionary<int, TagLook> { [Dishes] = new("Dishes", "#C97B4A"), [1004] = new("Produce", "#5FBF6A") },
            Models = new[] { new ModelCard("GirlNextDoor", "Girl Next Door", "Her own look.", "", true), new ModelCard("Student", "Student", "A player model.", "", false) },
            Cook = new[]
            {
                new CookOption("Satiety", "Farm Breakfast", "", 30, "Large Stove", 40) { Others = new Dictionary<string, int> { ["Morale"] = 5 } },
                new CookOption("Stamina", "Tea", "", 10, "Large Stove", 20),
                new CookOption("Morale", "Pie", "", 45, "Large Stove", 15),
                new CookOption("Life", "", "", 0, "", 0),
            },
            CookLevel = 3,
            DishesTo = "Fridge",
        };

    public static Dictionary<Setting, string> With(Setting setting, string value) => new() { [setting] = value };
}
