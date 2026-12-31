using System.IO;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using Companionship.Adapters;
using Companionship.Adapters.Jobs;
using Companionship.Core;
using ExiledToolkit;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using HarmonyLib;

namespace Companionship;

[BepInPlugin(Guid, "Companionship", Version)]
[BepInDependency(ToolkitGuid, ToolkitVersion)]
public sealed class Plugin : BasePlugin
{
    private const string Guid = "com.dev.survivallog.companionship";
    private const string Version = "0.3.3";

    /// <summary>Exiled's Toolkit: tagged storage, toasts, live settings, the page API and the typing check come from it.</summary>
    private const string ToolkitGuid = "com.dev.survivallog.exiledtoolkit";
    private const string ToolkitVersion = ">=0.51.0";

    private const string LogFileName = "companionship.log";

    /// <summary>Where things went and when each chore was last done, one file pair per save.</summary>
    private const string SaveFolder = "companionship";

    public override void Load()
    {
        var log = new ModLog(Log, LogFileName);
        var settings = SettingsBinding.Bind(Config, log);

        // Before the first line, since the file copy is on until the setting says otherwise.
        LiveSettings.Watch(settings.LogToFile, isOn => log.IsFileOn = isOn);
        log.Write($"===== Companionship {Version} started");

        var hooks = new PatchKit(new Harmony(Guid), log.Write);
        var storage = new TaggedStorage(log.Write);

        GameCompanion.Apply(hooks, log, settings);
        NeighborOffer.Apply(hooks, log);
        HerBrain.Apply(hooks, log);
        Danger.Apply(hooks, log);
        HerClick.Apply(hooks, log);
        FarmHooks.Use(storage);
        FarmHooks.Apply(hooks, log);
        SharedBed.Apply(hooks, log);
        YouMove.Apply(hooks);

        var kitchen = new GameKitchen(storage, settings, log.Write);
        var eating = new Eating(kitchen, settings, log.Write);
        var stepAway = new StepAway(log.Write);
        var sleep = new Sleep(settings, stepAway, log.Write);
        var pastime = new HerPastime(settings, stepAway, log.Write);

        HerBrain.StepAway = stepAway.TryStart;
        HerBrain.Eat = eating.TryStart;
        HerBrain.Sleep = sleep.TryStart;
        HerBrain.Pastime = pastime.TryStart;
        SharedBed.YouTakeBed = sleep.LeaveBed;
        SharedBed.YouUse = pastime.YouUse;
        YouMove.YouUse = pastime.YouUse;
        settings.Changed += pastime.OnSettingChanged;

        var went = new WentLog();
        var home = new HomeStorage(storage, settings, went);
        var fixtures = new RepairFixtures();
        var craft = new Craft(storage, settings, log.Write);
        var page = new CompanionPage(log.Write, canHearReloads: RootReload.Apply(hooks));
        CompanionSession? session = null;
        var ports = new WorkPorts(GameLooks.JobIcon, home.Stuck, home.Full, craft.Low, home.BagCount, tab => session?.Open(tab));
        var disk = new WentLogOnDisk(Path.Combine(Paths.ConfigPath, SaveFolder), log.Write);
        var work = new CompanionWork(
            settings,
            log,
            new CompanionToasts(settings, log.Write),
            disk,
            went,
            Jobs(storage, kitchen, fixtures, craft, log),
            ports);
        var parts = new PanelParts
        {
            Cook = kitchen.Options,
            CookLevel = kitchen.Level,
            DishesTo = kitchen.DishesTo,
            NextMeal = eating.NextMeal,
            Fixes = fixtures.Fixes,
            Places = new ItemPlaces(storage).For,
        };

        // Before the work's own home load, so its first look at the chores knows her benches.
        GameCompanion.HomeLoaded += craft.OnHomeLoaded;
        GameCompanion.HomeLoaded += sleep.OnHomeLoaded;
        GameCompanion.HomeLoaded += stepAway.Forget;

        session = new CompanionSession(page, work, new PanelData(work, home, settings, parts, log), settings);
        work.Hook();
        UninstallPrep.Apply(log, settings, storage, work, disk);
        session.Hook();
        page.Install();

        CompanionTicker.Session = session;
        CompanionTicker.Log = log.Write;
        AddComponent<CompanionTicker>();
    }

    /// <summary>Every chore, tab by tab. Jobs that move things share the one tagged storage the panel reads.</summary>
    private static IChoreJob[] Jobs(TaggedStorage storage, GameKitchen kitchen, RepairFixtures fixtures, Craft craft, ModLog log) =>
        new IChoreJob[]
        {
            new Water(storage), new RemoveWeeds(storage), new RemovePests(storage), new Harvest(storage),
            new Plant(storage), new Fertilize(storage), new TillSoil(storage), new Compost(storage), craft,
            new Cooking(kitchen), new CookHotPot(kitchen), new Brewing(storage, kitchen, log.Write), new Disinfect(storage, kitchen, log.Write),
            new FixDoor(), new RepairWindow(), new Repair(), new AdvancedRepair(), fixtures,
            new ReinforceDoor(), new ReinforceWindow(),
            new OrganizeBags(storage), new TidyMagazines(), new LightStove(storage), new FuelGenerators(storage),
            new ManualPower(), new FeedRatCages(storage), new UnloadDrones(storage, log.Write),
            new CleanPens(storage), new FeedPens(storage), new CollectEggs(storage), new TreatSick(storage),
            new DisinfectPens(storage), new RemoveDead(storage), new TakeOutGrown(storage), new GrindFeed(storage),
        };
}
