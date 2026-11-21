using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using ExiledToolkit;
using ExiledToolkit.Kit;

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

    public override void Load()
    {
        var isLoggingToFile = Config.Bind("Diagnostics", "LogToFile", false, new ConfigDescription(
            "When true, what Companionship does is also written to BepInEx\\companionship.log, which is kept between game starts. Turn it on when reporting a problem.\n" +
            "设为 true 时，Companionship 的操作也会写入 BepInEx\\companionship.log，该文件在重启游戏后保留。报告问题时再打开。", null, "ModManager.Advanced"));
        var log = new ModLog(Log, LogFileName);

        // Before the first line, since the file copy is on until the setting says otherwise.
        LiveSettings.Watch(isLoggingToFile, isOn => log.IsFileOn = isOn);
        log.Write($"===== Companionship {Version} started");
    }
}
