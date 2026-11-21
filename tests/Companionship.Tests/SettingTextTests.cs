using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>Every setting is explained in both languages, and the panel can only write values the cfg can hold.</summary>
public sealed class SettingTextTests
{
    public static IEnumerable<object[]> AllSettings => Settings.All.Select(setting => new object[] { setting.Name });

    [Theory]
    [MemberData(nameof(AllSettings))]
    public void EverySettingHasEnglishAndChinese(string name)
    {
        var text = SettingText.Of(Find(name));

        Assert.NotNull(text);
        Assert.False(string.IsNullOrWhiteSpace(text.Value.En), name + " has no English");
        Assert.False(string.IsNullOrWhiteSpace(text.Value.Zh), name + " has no Chinese");
    }

    [Theory]
    [MemberData(nameof(AllSettings))]
    public void TheDescriptionIsEnglishThenOneLineBreakThenChinese(string name)
    {
        var setting = Find(name);
        var text = SettingText.Of(setting)!.Value;

        Assert.Equal(text.En + "\n" + text.Zh, SettingText.Description(setting));
        Assert.DoesNotContain("\n", text.En);
        Assert.DoesNotContain("\n", text.Zh);
        Assert.True(text.En.All(c => c < 128), name + "'s English is not plain ASCII");
    }

    [Theory]
    [MemberData(nameof(AllSettings))]
    public void AChoiceSettingNamesEveryChoice(string name)
    {
        var setting = Find(name);
        var text = SettingText.Of(setting)!.Value;

        if (setting.Kind != SettingKind.Choice) return;

        foreach (var choice in setting.Choices.Where(choice => !choice.StartsWith("Town")))
        {
            Assert.Contains(choice, text.En);
            Assert.Contains(choice, text.Zh);
        }
    }

    [Theory]
    [InlineData("TRUE", "true")]
    [InlineData(" false ", "false")]
    public void OnOffTakesTrueOrFalseInAnyCase(string text, string stored)
    {
        Assert.True(SettingValue.TryNormalize(Settings.WaterEnabled, text, out var value));
        Assert.Equal(stored, value);
    }

    [Theory]
    [InlineData("yes")]
    [InlineData("1")]
    [InlineData("")]
    public void OnOffRefusesAnythingElse(string text) => Assert.False(SettingValue.TryNormalize(Settings.WaterEnabled, text, out _));

    [Fact]
    public void ANumberMustBeInsideItsRange()
    {
        Assert.True(SettingValue.TryNormalize(Settings.EatBelow, "95", out var top));
        Assert.Equal("95", top);
        Assert.True(SettingValue.TryNormalize(Settings.EatBelow, "0", out _));
        Assert.False(SettingValue.TryNormalize(Settings.EatBelow, "96", out _));
        Assert.False(SettingValue.TryNormalize(Settings.EatBelow, "-1", out _));
        Assert.False(SettingValue.TryNormalize(Settings.EatBelow, "4.5", out _));
    }

    [Fact]
    public void AChoiceIsStoredInItsOwnSpelling()
    {
        Assert.True(SettingValue.TryNormalize(Settings.FarmPriority, "high", out var value));
        Assert.Equal("High", value);
        Assert.False(SettingValue.TryNormalize(Settings.FarmPriority, "Urgent", out _));
    }

    [Fact]
    public void AnItemListIsCleanedUpAndMayBeEmpty()
    {
        Assert.True(SettingValue.TryNormalize(Settings.PlantList, " 15026, 15030,15026 ", out var list));
        Assert.Equal("15026,15030", list);
        Assert.True(SettingValue.TryNormalize(Settings.PlantList, "", out var empty));
        Assert.Equal("", empty);
        Assert.False(SettingValue.TryNormalize(Settings.PlantList, "corn", out _));
    }

    [Fact]
    public void ItemCountsAreCleanedUp()
    {
        Assert.True(SettingValue.TryNormalize(Settings.CraftKeepInStock, "20302:4, 2400:0, 2400:5", out var counts));
        Assert.Equal("20302:4,2400:5", counts);
        Assert.False(SettingValue.TryNormalize(Settings.CraftKeepInStock, "lots", out _));
    }

    [Fact]
    public void AKeyMustBeAName()
    {
        Assert.True(SettingValue.TryNormalize(Settings.PanelHotkey, " F7 ", out var key));
        Assert.Equal("F7", key);
        Assert.False(SettingValue.TryNormalize(Settings.PanelHotkey, "", out _));
        Assert.False(SettingValue.TryNormalize(Settings.PanelHotkey, "Shift+F7", out _));
    }

    private static Setting Find(string name) => Settings.All.Single(setting => setting.Name == name);
}
