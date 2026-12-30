using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>
/// What the page sends, as the plugin reads it. A message the plugin can't use parses to null and is dropped, so a
/// bad value never reaches the cfg.
/// </summary>
public class PageCommandTests
{
    private static PageCommand? Parse(string body) => PageCommand.Parse(PageCommand.Prefix + body);

    public static IEnumerable<object[]> Good => new[]
    {
        new object[] { "toggle", new PageCommand.Toggle() },
        new object[] { "close", new PageCommand.Close() },
        new object[] { "ready", new PageCommand.Ready() },
        new object[] { "noscript", new PageCommand.NoScript() },
        new object[] { "open|kitchen", new PageCommand.Open("kitchen") },
        new object[] { "focus|1", new PageCommand.Focus(true) },
        new object[] { "focus|0", new PageCommand.Focus(false) },
        new object[] { "donow|1615:planter:3", new PageCommand.DoNow("1615:planter:3") },
        new object[] { "skip|1615:planter:3", new PageCommand.Skip("1615:planter:3") },
        new object[] { "unskip|9121:window:1", new PageCommand.Unskip("9121:window:1") },
        new object[] { "cook|Morale", new PageCommand.Cook(CookStat.Morale) },
        new object[] { "ask|repair", new PageCommand.Ask(AskKind.Repair) },
        new object[] { "ask|harvest", new PageCommand.Ask(AskKind.Harvest) },
        new object[] { "ask|craft", new PageCommand.Ask(AskKind.Craft) },
        new object[] { "ask|bags", new PageCommand.Ask(AskKind.Bags) },
        new object[] { "pause|TwoHours", new PageCommand.Pause(PauseFor.TwoHours) },
        new object[] { "pause|Tomorrow", new PageCommand.Pause(PauseFor.Tomorrow) },
        new object[] { "resume", new PageCommand.Resume() },
        new object[] { "movein", new PageCommand.AskMoveIn() },
        new object[] { "items|craftable", new PageCommand.Items(ItemPicker.Craftable) },
        new object[] { "diag|show took 3 ms | 2 calls", new PageCommand.Note("show took 3 ms | 2 calls") },
        new object[] { "set|Farm|Plant.What|FromMyList", new PageCommand.Set(Settings.PlantWhat, "FromMyList") },
        new object[] { "set|Eating|Below|95", new PageCommand.Set(Settings.EatBelow, "95") },
        new object[] { "set|Farm|Plant.List|", new PageCommand.Set(Settings.PlantList, "") },
        new object[] { "set|Workshop|Craft.KeepInStock|20302:4,2400:5", new PageCommand.Set(Settings.CraftKeepInStock, "20302:4,2400:5") },
        new object[] { "set|Panel|Hotkey|F5", new PageCommand.Set(Settings.PanelHotkey, "F5") },
        new object[] { "set|Panel|Hotkey|None", new PageCommand.Set(Settings.PanelHotkey, "None") },
    };

    [Theory]
    [MemberData(nameof(Good))]
    public void A_message_the_page_sends_reads_as_its_command(string body, PageCommand expected)
    {
        Assert.Equal(expected, Parse(body));
    }

    [Theory]
    [InlineData("open|garden")]
    [InlineData("focus|2")]
    [InlineData("donow|")]
    [InlineData("cook|Hunger")]
    [InlineData("ask|everything")]
    [InlineData("pause|Forever")]
    [InlineData("items|weapons")]
    [InlineData("toggle|now")]
    [InlineData("set|Eating|Below|97")]
    [InlineData("set|Eating|Below|lots")]
    [InlineData("set|Farm|Plant.What|Anything")]
    [InlineData("set|Farm|Water.Enabled|yes")]
    [InlineData("set|Farm|Plant.List|15026,,15030")]
    [InlineData("set|Workshop|Craft.KeepInStock|20302:0")]
    [InlineData("set|Panel|Hotkey|1J")]
    [InlineData("set|Farm|Nothing|true")]
    [InlineData("set|Farm|Plant.What")]
    [InlineData("wave")]
    public void A_message_with_a_bad_verb_or_value_is_dropped(string body)
    {
        Assert.Null(Parse(body));
    }

    [Fact]
    public void A_message_for_another_mod_is_not_ours()
    {
        Assert.Null(PageCommand.Parse("slmod|packrat|toggle"));
        Assert.Null(PageCommand.Parse(null));
    }

    [Fact]
    public void Every_tab_the_panel_has_opens_by_its_name()
    {
        Assert.Equal(new[] { "today", "farm", "animals", "repairs", "house", "kitchen", "workshop", "her", "settings" }, PageCommand.Tabs);
        Assert.All(PageCommand.Tabs, tab => Assert.Equal(new PageCommand.Open(tab), Parse("open|" + tab)));
    }

    [Fact]
    public void Each_picker_word_reads_back_as_its_picker()
    {
        Assert.All(Enum.GetValues<ItemPicker>(), picker => Assert.Equal(new PageCommand.Items(picker), Parse("items|" + PageCommand.WordOf(picker))));
    }
}
