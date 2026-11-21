using System;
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
    private const string Version = "0.1.0";

    /// <summary>Exiled's Toolkit: tagged storage, toasts, live settings, the page API and the typing check come from it.</summary>
    private const string ToolkitGuid = "com.dev.survivallog.exiledtoolkit";
    private const string ToolkitVersion = ">=0.31.0";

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

        GameCompanion.Apply(hooks, log, settings);
        HerBrain.Apply(hooks, log);
        Danger.Apply(hooks, log);
        HerClick.Apply(hooks, log);

        var went = new WentLog();
        var home = new HomeStorage(new TaggedStorage(log.Write), settings, went);
        var page = new CompanionPage(log.Write);
        CompanionSession? session = null;
        var ports = new WorkPorts(GameLooks.JobIcon, home.Stuck, home.Full, () => Array.Empty<ItemCount>(), home.BagCount, tab => session?.Open(tab));
        var work = new CompanionWork(
            settings,
            log,
            new CompanionToasts(settings, log.Write),
            new WentLogOnDisk(Path.Combine(Paths.ConfigPath, SaveFolder), log.Write),
            went,
            new IChoreJob[] { new TidyMagazines() },
            ports);

        session = new CompanionSession(page, work, new PanelData(work, home, settings, new PanelParts(), log), settings);
        work.Hook();
        session.Hook();
        page.Install();

        CompanionTicker.Session = session;
        CompanionTicker.Log = log.Write;
        AddComponent<CompanionTicker>();
    }
}
