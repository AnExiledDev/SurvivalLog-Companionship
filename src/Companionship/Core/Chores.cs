using System.Collections.Generic;

namespace Companionship.Core;

/// <summary>How soon a tab's jobs go, against the other tabs.</summary>
public enum Priority
{
    High,
    Normal,
    Low,
}

/// <summary>
/// One chore. ActionId is the game's furniture button (Config_FurnitureFunc), Key names its settings in the cfg
/// ("[Farm] Water.Enabled"), and IsOnAtFirst is its default: jobs that use things up or can't be undone start off.
/// </summary>
public sealed record Job(int ActionId, string Key, string Name, bool IsOnAtFirst);

/// <summary>A chore tab. Section is its cfg section, and the jobs are in the order the panel shows them.</summary>
public sealed record ChoreTab(string Id, string Section, string Name, Priority PriorityAtFirst, IReadOnlyList<Job> Jobs);

/// <summary>
/// Every chore she can do, in the panel's order. The job picker, the settings and the panel all read this list, so
/// adding a job here adds it everywhere. The page names tabs by Id and jobs by ActionId.
/// </summary>
public static class Chores
{
    public static readonly ChoreTab Farm = new("farm", "Farm", "Farm", Priority.Normal, new Job[]
    {
        new(1615, "Water", "Water", true),
        new(1614, "RemoveWeeds", "Remove Weeds", true),
        new(1613, "RemovePests", "Remove Pests", true),
        new(1617, "Harvest", "Harvest", true),
        new(1610, "Plant", "Plant", true),
        new(1611, "Fertilize", "Fertilize", true),
        new(1618, "TillSoil", "Till and Reset Soil", false),
        new(1704, "Compost", "Compost", true),
    });

    /// <summary>
    /// The pens (<see cref="OwnJobs"/>). All of it starts off: food, medicine and feed get used up, and an animal or an
    /// egg taken out of a pen stops breeding there.
    /// </summary>
    public static readonly ChoreTab Animals = new("animals", "Animals", "Animals", Priority.Normal, new Job[]
    {
        new(OwnJobs.CleanPens, "CleanPens", "Clean the Pens", false),
        new(OwnJobs.FeedPens, "FeedPens", "Feed the Animals", false),
        new(OwnJobs.CollectEggs, "CollectEggs", "Collect Eggs and Down", false),
        new(OwnJobs.TreatSick, "TreatSick", "Treat Sick Animals", false),
        new(OwnJobs.DisinfectPens, "DisinfectPens", "Disinfect the Pens", false),
        new(OwnJobs.RemoveDead, "RemoveDead", "Remove Dead Animals", false),
        new(OwnJobs.TakeOutGrown, "TakeOutGrown", "Take Out Grown Animals", false),
        new(OwnJobs.GrindFeed, "GrindFeed", "Grind Animal Feed", false),
    });

    public static readonly ChoreTab Repairs = new("repairs", "Repairs", "Repairs", Priority.High, new Job[]
    {
        new(30, "FixDoor", "Fix Door", true),
        new(44, "RepairWindow", "Repair Window", true),
        new(9121, "Repair", "Repair", true),
        new(221, "AdvancedRepair", "Advanced Repair", true),
        new(220, "RepairFixtures", "Repair Workbench, Stairs and Entrance", true),
        new(218, "ReinforceDoor", "Reinforce Door", false),
        new(2126, "ReinforceWindow", "Reinforce Window", false),
    });

    public static readonly ChoreTab Housework = new("house", "Housework", "Housework", Priority.Low, new Job[]
    {
        new(1654, "OrganizeBags", "Organize Plastic Bags", true),
        new(217, "TidyMagazines", "Tidy Magazines", true),
        new(1776, "LightStove", "Light the Stove", true),
        new(1755, "FuelGenerators", "Fuel the Generators", false),
        new(1703, "ManualPower", "Manual Power Generation", false),
        new(1790, "FeedRatCages", "Feed the Rat Cages", false),
        new(1753, "UnloadDrones", "Unload the Drones", true),
    });

    public static readonly ChoreTab Kitchen = new("kitchen", "Kitchen", "Kitchen", Priority.Normal, new Job[]
    {
        new(1700, "Cooking", "Cooking", true),
        new(2123, "CookHotPot", "Cook Hot Pot", false),
        new(1706, "Brewing", "Brewing", false),
        new(2006, "Disinfect", "Disinfect", false),
    });

    public static readonly ChoreTab Workshop = new("workshop", "Workshop", "Workshop", Priority.Low, new Job[]
    {
        new(37, "Craft", "Craft", true),
    });

    /// <summary>The tabs in the panel's order, which is also the order the picker breaks ties in.</summary>
    public static readonly IReadOnlyList<ChoreTab> Tabs = new[] { Farm, Animals, Repairs, Housework, Kitchen, Workshop };

    /// <summary>The tab a job is on and where it sits, or false for an action id that is not one of ours.</summary>
    public static bool TryFind(int actionId, out ChoreTab tab, out int tabIndex, out int jobIndex)
    {
        for (var t = 0; t < Tabs.Count; t++)
        {
            var jobs = Tabs[t].Jobs;

            for (var j = 0; j < jobs.Count; j++)
            {
                if (jobs[j].ActionId != actionId) continue;

                tab = Tabs[t];
                tabIndex = t;
                jobIndex = j;
                return true;
            }
        }

        tab = Farm;
        tabIndex = -1;
        jobIndex = -1;
        return false;
    }
}
