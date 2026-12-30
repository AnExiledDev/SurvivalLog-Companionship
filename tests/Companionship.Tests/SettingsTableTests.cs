using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>The chore list and the settings table must stay in step: every tab and job has its switches, once.</summary>
public sealed class SettingsTableTests
{
    [Fact]
    public void EverySettingNameIsUsedOnce()
    {
        var names = Settings.All.Select(setting => setting.Name).ToList();

        Assert.Equal(names.Count, names.Distinct().Count());
    }

    [Fact]
    public void EveryTabAndJobHasItsSwitches()
    {
        foreach (var tab in Chores.Tabs)
        {
            Assert.Equal(tab.Section, Settings.EnabledOf(tab).Section);
            Assert.Equal(tab.PriorityAtFirst.ToString(), Settings.PriorityOf(tab).Default);

            foreach (var job in tab.Jobs)
            {
                var enabled = Settings.EnabledOf(job);

                Assert.Equal(tab.Section + "." + job.Key + ".Enabled", enabled.Name);
                Assert.Equal(job.IsOnAtFirst ? "true" : "false", enabled.Default);
            }
        }
    }

    [Fact]
    public void JobsThatUseThingsUpAndAnimalJobsStartOff()
    {
        int[] offAtFirst = { 1618, 218, 2126, 1755, 1703, 1790, 2123, 1706, 2006, 7762001, 7762002, 7762003, 7762004, 7762005, 7762006, 7762007, 80061 };

        foreach (var tab in Chores.Tabs)
        {
            foreach (var job in tab.Jobs)
            {
                Assert.Equal(!offAtFirst.Contains(job.ActionId), job.IsOnAtFirst);
            }
        }
    }

    [Fact]
    public void EveryDefaultIsOneOfItsChoicesOrInRange()
    {
        foreach (var setting in Settings.All)
        {
            if (setting.Kind == SettingKind.Choice) Assert.Contains(setting.Default, setting.Choices);

            if (setting.Kind != SettingKind.Number) continue;

            var value = int.Parse(setting.Default);

            Assert.InRange(value, setting.Min, setting.Max);
            Assert.Equal(0, (value - setting.Min) % setting.Step);
        }
    }
}
