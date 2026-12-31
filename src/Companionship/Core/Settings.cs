using System;
using System.Collections.Generic;
using ExiledToolkit;
using ExiledToolkit.Kit;

namespace Companionship.Core;

/// <summary>What kind of value a setting holds, and so which cfg type and Mod Manager control it gets.</summary>
public enum SettingKind
{
    OnOff,
    Number,
    Choice,
    /// <summary>Item ids, "15026,15030" (the Toolkit's ItemValues list format).</summary>
    Ids,
    /// <summary>Items and amounts, "20302:4,2400:5" (the Toolkit's ItemValues counts format).</summary>
    Counts,
    /// <summary>A Unity KeyCode name, "None" when unbound.</summary>
    Key,
}

/// <summary>
/// One cfg entry. Default is the value as the cfg file writes it. Choices are the words the cfg stores; the panel
/// shows its own English and Chinese for each. The cfg description for each setting is in SettingText.
/// </summary>
public sealed record Setting(string Section, string Key, SettingKind Kind, string Default)
{
    public int Min { get; init; }
    public int Max { get; init; }
    public int Step { get; init; } = 1;
    public IReadOnlyList<string> Choices { get; init; } = Array.Empty<string>();
    public bool IsAdvanced { get; init; }

    /// <summary>"Section.Key", the name the page and the panel's data use for this setting.</summary>
    public string Name => Section + "." + Key;
}

/// <summary>Reads the current value of a setting. The plugin's copy reads the cfg; tests use a fake.</summary>
public interface ISettings
{
    bool IsOn(Setting setting);

    int Number(Setting setting);

    string Choice(Setting setting);

    IReadOnlyList<int> Ids(Setting setting);

    IReadOnlyList<ItemCount> Counts(Setting setting);
}

/// <summary>
/// Every setting the mod has, in the order the cfg lists them. Each chore tab has Enabled and Priority, and each job
/// has "&lt;Job&gt;.Enabled" plus its own settings, all in the tab's section. Field initializers run top to bottom,
/// so All is filled by the time any other class reads it.
/// </summary>
public static class Settings
{
    private static readonly List<Setting> _all = new();
    private static readonly Dictionary<string, Setting> _tabEnabled = new();
    private static readonly Dictionary<string, Setting> _tabPriority = new();
    private static readonly Dictionary<int, Setting> _jobEnabled = new();

    public static IReadOnlyList<Setting> All => _all;

    public static readonly IReadOnlyList<string> Priorities = new[] { "High", "Normal", "Low" };

    // Her
    public static readonly Setting MoveInWhen = Choice("MoveIn", "When", "AfterNeighborQuest", "AfterNeighborQuest", "AfterEnding", "FromStart");
    /// <summary>Auto picks the partner from the ending (companionship.md, Her model).</summary>
    public static readonly Setting Model = Choice("Model", "Model", "Auto",
        "Auto", "GirlNextDoor", "WageSlave", "Student", "WarehouseManager", "Veteran",
        "Town1", "Town2", "Town3", "Town4", "Town5", "Town6", "Town7", "Town8", "Town9", "Town10", "Town11", "Town12");

    // Eating and sleep
    public static readonly Setting EatBelow = Number("Eating", "Below", 40, 0, 95, 5);
    public static readonly Setting EatOrder = Choice("Eating", "Order", "CheapestFirst", "CheapestFirst", "SpoilsSoonestFirst", "MostFillingFirst");
    public static readonly Setting EatTags = Ids("Eating", "Tags", "1020,1027,1002");
    public static readonly Setting EatNever = Ids("Eating", "Never", "2526,2156");
    public static readonly Setting EatLeaveDishes = Number("Eating", "LeaveDishes", 2, 0, 12, 1);
    public static readonly Setting EatHotPot = OnOff("Eating", "HotPot", true);
    public static readonly Setting EatCookForHerself = OnOff("Eating", "CookForHerself", true);
    public static readonly Setting SleepShareBed = OnOff("Sleep", "ShareBed", true);
    public static readonly Setting SleepNapBelow = Number("Sleep", "NapBelow", 30, 5, 80, 5);

    // Pastimes
    public static readonly Setting PastimesOn = OnOff("Pastimes", "Enabled", true);
    public static readonly Setting PastimeChance = Number("Pastimes", "Chance", 70, 10, 100, 10);
    public static readonly Setting PastimeWalk = OnOff("Pastimes", "Walk", true);
    public static readonly Setting PastimeRest = OnOff("Pastimes", "Rest", true);
    public static readonly Setting PastimeWindow = OnOff("Pastimes", "Window", true);
    public static readonly Setting PastimeRead = OnOff("Pastimes", "Read", true);
    public static readonly Setting PastimeSit = OnOff("Pastimes", "Sit", true);
    public static readonly Setting PastimePlants = OnOff("Pastimes", "Plants", true);
    public static readonly Setting PastimeArt = OnOff("Pastimes", "Art", true);
    public static readonly Setting PastimeTidy = OnOff("Pastimes", "Tidy", true);
    public static readonly Setting PastimeStretch = OnOff("Pastimes", "Stretch", true);
    public static readonly Setting PastimeDance = OnOff("Pastimes", "Dance", true);
    public static readonly Setting PastimeSitOnFloor = OnOff("Pastimes", "SitOnFloor", true);

    // Where things go, toasts, the panel
    public static readonly Setting StorageNoRoom = Choice("Storage", "NoRoom", "ShoppingBag", "ShoppingBag", "WaitForRoom");
    public static readonly Setting ToastBag = OnOff("Toasts", "Bag", true);
    public static readonly Setting ToastNeedsYou = OnOff("Toasts", "NeedsYou", true);
    public static readonly Setting ToastJobDone = OnOff("Toasts", "JobDone", false);
    public static readonly Setting PanelHotkey = new Setting("Panel", "Hotkey", SettingKind.Key, Hotkey.DefaultKey).Added();
    public static readonly Setting PanelShowButton = OnOff("Panel", "ShowButton", true);
    public static readonly Setting PanelShowBadge = OnOff("Panel", "ShowBadge", true);

    // Farm
    public static readonly Setting FarmEnabled = TabEnabled(Chores.Farm);
    public static readonly Setting FarmPriority = TabPriority(Chores.Farm);
    public static readonly Setting WaterEnabled = JobEnabled(Chores.Farm, 1615);
    public static readonly Setting WeedsEnabled = JobEnabled(Chores.Farm, 1614);
    public static readonly Setting PestsEnabled = JobEnabled(Chores.Farm, 1613);
    public static readonly Setting HarvestEnabled = JobEnabled(Chores.Farm, 1617);
    public static readonly Setting PlantEnabled = JobEnabled(Chores.Farm, 1610);
    public static readonly Setting PlantWhat = JobChoice(Chores.Farm, 1610, "What", "SameCropAgain", "SameCropAgain", "FromMyList");
    public static readonly Setting PlantList = JobIds(Chores.Farm, 1610, "List", "15026,15030");
    public static readonly Setting PlantKeepAtLeast = JobNumber(Chores.Farm, 1610, "KeepAtLeast", 1, 0, 20, 1);
    public static readonly Setting FertilizeEnabled = JobEnabled(Chores.Farm, 1611);
    public static readonly Setting FertilizeWhich = JobChoice(Chores.Farm, 1611, "Which", "CheapestFirst", "CheapestFirst", "BestFirst");
    public static readonly Setting FertilizeKeepAtLeast = JobNumber(Chores.Farm, 1611, "KeepAtLeast", 2, 0, 20, 1);
    public static readonly Setting TillEnabled = JobEnabled(Chores.Farm, 1618);
    public static readonly Setting TillWhich = JobChoice(Chores.Farm, 1618, "Which", "OnlyEmptyOnes", "OnlyEmptyOnes", "OnlyOnesIPick");
    public static readonly Setting CompostEnabled = JobEnabled(Chores.Farm, 1704);
    public static readonly Setting CompostUseSpoiled = JobOnOff(Chores.Farm, 1704, "UseSpoiled", true);
    public static readonly Setting CompostUseFresh = JobOnOff(Chores.Farm, 1704, "UseFresh", false);

    // Animals
    public static readonly Setting AnimalsEnabled = TabEnabled(Chores.Animals);
    public static readonly Setting AnimalsPriority = TabPriority(Chores.Animals);
    public static readonly Setting CleanPensEnabled = JobEnabled(Chores.Animals, OwnJobs.CleanPens);
    public static readonly Setting CleanPensWhen = JobChoice(Chores.Animals, OwnJobs.CleanPens, "When", "SlightlyDirty", "AnyDung", "SlightlyDirty", "VeryDirty");
    public static readonly Setting CleanPensTroughAt = JobNumber(Chores.Animals, OwnJobs.CleanPens, "TroughAt", 80, 10, 100, 10);
    public static readonly Setting FeedPensEnabled = JobEnabled(Chores.Animals, OwnJobs.FeedPens);
    public static readonly Setting FeedPensDays = JobNumber(Chores.Animals, OwnJobs.FeedPens, "Days", 2, 1, 7, 1);
    public static readonly Setting FeedPensFood = JobChoice(Chores.Animals, OwnJobs.FeedPens, "Food", "SpoilsSoonestFirst", "SpoilsSoonestFirst", "CheapestFirst");
    public static readonly Setting FeedPensFeedOnly = JobOnOff(Chores.Animals, OwnJobs.FeedPens, "FeedOnly", false);
    public static readonly Setting EggsEnabled = JobEnabled(Chores.Animals, OwnJobs.CollectEggs);
    public static readonly Setting EggsLeave = JobNumber(Chores.Animals, OwnJobs.CollectEggs, "Leave", 0, 0, 12, 1);
    public static readonly Setting EggsDown = JobOnOff(Chores.Animals, OwnJobs.CollectEggs, "Down", true);
    public static readonly Setting TreatEnabled = JobEnabled(Chores.Animals, OwnJobs.TreatSick);
    public static readonly Setting TreatWhich = JobChoice(Chores.Animals, OwnJobs.TreatSick, "Which", "AllSickness", "AllSickness", "PlagueOnly");
    public static readonly Setting DisinfectPensEnabled = JobEnabled(Chores.Animals, OwnJobs.DisinfectPens);
    public static readonly Setting DisinfectPensWhen = JobChoice(Chores.Animals, OwnJobs.DisinfectPens, "When", "DirtyOrSick", "DirtyOrSick", "Always");
    public static readonly Setting DisinfectPensKeep = JobNumber(Chores.Animals, OwnJobs.DisinfectPens, "KeepAtLeast", 0, 0, 10, 1);
    public static readonly Setting RemoveDeadEnabled = JobEnabled(Chores.Animals, OwnJobs.RemoveDead);
    public static readonly Setting GrownEnabled = JobEnabled(Chores.Animals, OwnJobs.TakeOutGrown);
    public static readonly Setting GrownLeave = JobNumber(Chores.Animals, OwnJobs.TakeOutGrown, "Leave", 2, 0, 12, 1);
    public static readonly Setting GrownNewborns = JobOnOff(Chores.Animals, OwnJobs.TakeOutGrown, "Newborns", false);
    public static readonly Setting GrindEnabled = JobEnabled(Chores.Animals, OwnJobs.GrindFeed);
    public static readonly Setting GrindFeed = JobChoice(Chores.Animals, OwnJobs.GrindFeed, "Feed", "MyAnimals",
        "MyAnimals", "PoultryFeed", "CrackedSeedMix", "QuailFeed", "RabbitGrassCake", "RodentChowCake", "OmnivoreBaitBall", "FruityBait", "FishFeed");
    public static readonly Setting GrindKeepReady = JobNumber(Chores.Animals, OwnJobs.GrindFeed, "KeepReady", 2, 1, 20, 1);
    public static readonly Setting GrindIngredients = JobNumber(Chores.Animals, OwnJobs.GrindFeed, "Ingredients", 8, 2, 36, 1);

    // Repairs
    public static readonly Setting RepairsEnabled = TabEnabled(Chores.Repairs);
    public static readonly Setting RepairsPriority = TabPriority(Chores.Repairs);
    public static readonly Setting FixDoorEnabled = JobEnabled(Chores.Repairs, 30);
    public static readonly Setting FixDoorBelow = JobNumber(Chores.Repairs, 30, "Below", 60, 10, 95, 5);
    public static readonly Setting RepairWindowEnabled = JobEnabled(Chores.Repairs, 44);
    public static readonly Setting RepairWindowBelow = JobNumber(Chores.Repairs, 44, "Below", 60, 10, 95, 5);
    public static readonly Setting RepairEnabled = JobEnabled(Chores.Repairs, 9121);
    public static readonly Setting RepairBelow = JobNumber(Chores.Repairs, 9121, "Below", 50, 10, 95, 5);
    public static readonly Setting AdvancedRepairEnabled = JobEnabled(Chores.Repairs, 221);
    public static readonly Setting AdvancedRepairBelow = JobNumber(Chores.Repairs, 221, "Below", 30, 5, 90, 5);
    public static readonly Setting AdvancedRepairKeepAtLeast = JobNumber(Chores.Repairs, 221, "KeepAtLeast", 2, 0, 20, 1);
    public static readonly Setting RepairFixturesEnabled = JobEnabled(Chores.Repairs, 220);
    public static readonly Setting ReinforceDoorEnabled = JobEnabled(Chores.Repairs, 218);
    public static readonly Setting ReinforceDoorKeepAtLeast = JobNumber(Chores.Repairs, 218, "KeepAtLeast", 4, 0, 40, 1);
    public static readonly Setting ReinforceWindowEnabled = JobEnabled(Chores.Repairs, 2126);
    public static readonly Setting ReinforceWindowKeepAtLeast = JobNumber(Chores.Repairs, 2126, "KeepAtLeast", 2, 0, 40, 1);

    // Housework
    public static readonly Setting HouseworkEnabled = TabEnabled(Chores.Housework);
    public static readonly Setting HouseworkPriority = TabPriority(Chores.Housework);
    public static readonly Setting BagsEnabled = JobEnabled(Chores.Housework, 1654);
    public static readonly Setting MagazinesEnabled = JobEnabled(Chores.Housework, 217);
    public static readonly Setting StoveEnabled = JobEnabled(Chores.Housework, 1776);
    public static readonly Setting StoveKeepAtLeast = JobChoice(Chores.Housework, 1776, "KeepAtLeast", "Warm", "SlightChill", "Warm", "Comfortable");
    public static readonly Setting GeneratorsEnabled = JobEnabled(Chores.Housework, 1755);
    public static readonly Setting GeneratorsHoursLeft = JobNumber(Chores.Housework, 1755, "HoursLeft", 4, 1, 24, 1);
    public static readonly Setting GeneratorsWhich = JobChoice(Chores.Housework, 1755, "Which", "CheapestFirst", "CheapestFirst", "MostHeatFirst");
    public static readonly Setting ManualPowerEnabled = JobEnabled(Chores.Housework, 1703);
    public static readonly Setting ManualPowerBelow = JobNumber(Chores.Housework, 1703, "Below", 10, 5, 80, 5);
    public static readonly Setting RatCagesEnabled = JobEnabled(Chores.Housework, 1790);
    public static readonly Setting RatCagesDays = JobNumber(Chores.Housework, 1790, "Days", 2, 1, 7, 1);
    public static readonly Setting RatCagesFood = JobChoice(Chores.Housework, 1790, "Food", "SpoilsSoonestFirst", "SpoilsSoonestFirst", "CheapestFirst");
    public static readonly Setting RatCagesAddRats = JobOnOff(Chores.Housework, 1790, "AddRats", true);
    public static readonly Setting DronesEnabled = JobEnabled(Chores.Housework, 1753);

    // Kitchen
    public static readonly Setting KitchenEnabled = TabEnabled(Chores.Kitchen);
    public static readonly Setting KitchenPriority = TabPriority(Chores.Kitchen);
    public static readonly Setting CookingEnabled = JobEnabled(Chores.Kitchen, 1700);
    public static readonly Setting CookingKeepReady = JobNumber(Chores.Kitchen, 1700, "KeepReady", 2, 1, 12, 1);
    public static readonly Setting CookingBestFor = JobChoice(Chores.Kitchen, 1700, "BestFor", "Satiety", "Satiety", "Stamina", "Morale", "Life");
    public static readonly Setting CookingSpoilsSoonestFirst = JobOnOff(Chores.Kitchen, 1700, "SpoilsSoonestFirst", true);
    public static readonly Setting HotPotEnabled = JobEnabled(Chores.Kitchen, 2123);
    public static readonly Setting BrewingEnabled = JobEnabled(Chores.Kitchen, 1706);
    public static readonly Setting BrewingBottleWhenDone = JobOnOff(Chores.Kitchen, 1706, "BottleWhenDone", true);
    public static readonly Setting DisinfectEnabled = JobEnabled(Chores.Kitchen, 2006);
    public static readonly Setting DisinfectCleanFood = JobOnOff(Chores.Kitchen, 2006, "CleanFood", true);

    // Workshop
    public static readonly Setting WorkshopEnabled = TabEnabled(Chores.Workshop);
    public static readonly Setting WorkshopPriority = TabPriority(Chores.Workshop);
    public static readonly Setting CraftEnabled = JobEnabled(Chores.Workshop, 37);
    public static readonly Setting CraftKeepInStock = JobCounts(Chores.Workshop, 37, "KeepInStock", "20302:4,2400:5,20330:1");

    // Last, as in every mod
    public static readonly Setting UninstallPrep = OnOff("Uninstall", "UninstallPrep", false);
    public static readonly Setting LogToFile = new Setting("Diagnostics", "LogToFile", SettingKind.OnOff, "false") { IsAdvanced = true }.Added();

    public static Setting EnabledOf(ChoreTab tab) => _tabEnabled[tab.Id];

    public static Setting PriorityOf(ChoreTab tab) => _tabPriority[tab.Id];

    public static Setting EnabledOf(Job job) => _jobEnabled[job.ActionId];

    public static Priority ParsePriority(string text) => text switch
    {
        "High" => Priority.High,
        "Low" => Priority.Low,
        _ => Priority.Normal,
    };

    private static Setting Added(this Setting setting)
    {
        _all.Add(setting);
        return setting;
    }

    private static Setting OnOff(string section, string key, bool isOn) =>
        new Setting(section, key, SettingKind.OnOff, isOn ? "true" : "false").Added();

    private static Setting Number(string section, string key, int value, int min, int max, int step) =>
        new Setting(section, key, SettingKind.Number, value.ToString()) { Min = min, Max = max, Step = step }.Added();

    private static Setting Choice(string section, string key, string value, params string[] choices) =>
        new Setting(section, key, SettingKind.Choice, value) { Choices = choices }.Added();

    private static Setting Ids(string section, string key, string value) =>
        new Setting(section, key, SettingKind.Ids, value).Added();

    private static Setting TabEnabled(ChoreTab tab)
    {
        var setting = OnOff(tab.Section, "Enabled", true);

        _tabEnabled[tab.Id] = setting;
        return setting;
    }

    private static Setting TabPriority(ChoreTab tab)
    {
        var setting = Choice(tab.Section, "Priority", tab.PriorityAtFirst.ToString(), "High", "Normal", "Low");

        _tabPriority[tab.Id] = setting;
        return setting;
    }

    private static Setting JobEnabled(ChoreTab tab, int actionId)
    {
        var job = JobOf(tab, actionId);
        var setting = OnOff(tab.Section, job.Key + ".Enabled", job.IsOnAtFirst);

        _jobEnabled[actionId] = setting;
        return setting;
    }

    private static Setting JobOnOff(ChoreTab tab, int actionId, string key, bool isOn) =>
        OnOff(tab.Section, JobOf(tab, actionId).Key + "." + key, isOn);

    private static Setting JobNumber(ChoreTab tab, int actionId, string key, int value, int min, int max, int step) =>
        Number(tab.Section, JobOf(tab, actionId).Key + "." + key, value, min, max, step);

    private static Setting JobChoice(ChoreTab tab, int actionId, string key, string value, params string[] choices) =>
        Choice(tab.Section, JobOf(tab, actionId).Key + "." + key, value, choices);

    private static Setting JobIds(ChoreTab tab, int actionId, string key, string value) =>
        Ids(tab.Section, JobOf(tab, actionId).Key + "." + key, value);

    private static Setting JobCounts(ChoreTab tab, int actionId, string key, string value) =>
        new Setting(tab.Section, JobOf(tab, actionId).Key + "." + key, SettingKind.Counts, value).Added();

    private static Job JobOf(ChoreTab tab, int actionId)
    {
        foreach (var job in tab.Jobs)
        {
            if (job.ActionId == actionId) return job;
        }

        throw new ArgumentException($"job {actionId} is not on the {tab.Name} tab");
    }
}
