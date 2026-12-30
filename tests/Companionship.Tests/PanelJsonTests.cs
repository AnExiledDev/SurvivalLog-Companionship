using System.Text.Json;
using Companionship.Core;
using ExiledToolkit;
using Xunit;

namespace Companionship.Tests;

/// <summary>
/// The JSON page.js draws from. The page has no copy of the settings table, so each row's kind, range, choices, list
/// and show rule must be in it, or the page draws the wrong control.
/// </summary>
public class PanelJsonTests
{
    private static JsonElement View() => JsonDocument.Parse(PanelJson.Write(SampleView.Home())).RootElement;

    private static JsonElement Row(string name) => View().GetProperty("rows").GetProperty(name);

    private static List<string> Strings(JsonElement array) => array.EnumerateArray().Select(item => item.GetString() ?? "").ToList();

    private static List<int> Numbers(JsonElement array) => array.EnumerateArray().Select(item => item.GetInt32()).ToList();

    [Fact]
    public void Every_setting_has_a_row_with_its_kind()
    {
        var rows = View().GetProperty("rows");

        Assert.All(Settings.All, setting => Assert.Equal(setting.Kind.ToString(), rows.GetProperty(setting.Name).GetProperty("kind").GetString()));
    }

    [Fact]
    public void A_number_row_carries_its_limits_and_step()
    {
        var row = Row(Settings.EatBelow.Name);

        Assert.Equal(0, row.GetProperty("min").GetInt32());
        Assert.Equal(95, row.GetProperty("max").GetInt32());
        Assert.Equal(5, row.GetProperty("step").GetInt32());
    }

    [Fact]
    public void A_choice_row_carries_its_choices_in_order()
    {
        Assert.Equal(new[] { "Satiety", "Stamina", "Morale", "Life" }, Strings(Row(Settings.CookingBestFor.Name).GetProperty("choices")));
    }

    [Fact]
    public void Each_add_list_row_names_the_list_it_opens()
    {
        Assert.Equal("seeds", Row(Settings.PlantList.Name).GetProperty("picker").GetString());
        Assert.Equal("craftable", Row(Settings.CraftKeepInStock.Name).GetProperty("picker").GetString());
        Assert.Equal("foods", Row(Settings.EatNever.Name).GetProperty("picker").GetString());
        Assert.False(Row(Settings.EatTags.Name).TryGetProperty("picker", out _), "the food tag chips are not a + Add list");
    }

    [Fact]
    public void My_list_shows_only_while_plant_is_from_my_list()
    {
        var showIf = Row(Settings.PlantList.Name).GetProperty("showIf");

        Assert.Equal("FromMyList", showIf.GetProperty(Settings.PlantWhat.Name).GetString());
        Assert.False(Row(Settings.PlantWhat.Name).TryGetProperty("showIf", out _));
    }

    [Fact]
    public void The_chore_tabs_come_in_order_with_their_switches()
    {
        var tabs = View().GetProperty("tabs").EnumerateArray().ToList();

        Assert.Equal(new[] { "farm", "animals", "repairs", "house", "kitchen", "workshop" }, tabs.Select(tab => tab.GetProperty("id").GetString()));
        Assert.Equal("Farm.Enabled", tabs[0].GetProperty("enabled").GetString());
        Assert.Equal("Farm.Priority", tabs[0].GetProperty("priority").GetString());
    }

    [Fact]
    public void A_job_lists_its_rows_without_its_switch_and_where_its_results_go()
    {
        var jobs = View().GetProperty("tabs").EnumerateArray().SelectMany(tab => tab.GetProperty("jobs").EnumerateArray()).ToList();
        var plant = jobs.Single(job => job.GetProperty("id").GetInt32() == 1610);
        var cook = jobs.Single(job => job.GetProperty("id").GetInt32() == 1700);

        Assert.Equal("Farm.Plant.Enabled", plant.GetProperty("enabled").GetString());
        Assert.Equal(new[] { "Farm.Plant.What", "Farm.Plant.List", "Farm.Plant.KeepAtLeast" }, Strings(plant.GetProperty("rows")));
        Assert.Empty(Numbers(plant.GetProperty("to")));
        Assert.Equal(new[] { 1002 }, Numbers(cook.GetProperty("to")));
    }

    [Fact]
    public void Up_next_rows_carry_their_key_and_group_word()
    {
        var rows = View().GetProperty("upNext").EnumerateArray().ToList();

        Assert.Equal("1615:planter:3", rows[0].GetProperty("key").GetString());
        Assert.Equal("due", rows[0].GetProperty("group").GetString());
        Assert.Equal("skip", rows[1].GetProperty("group").GetString());
    }

    [Theory]
    [InlineData(UpNextGroup.Now, "now")]
    [InlineData(UpNextGroup.Due, "due")]
    [InlineData(UpNextGroup.Waiting, "wait")]
    [InlineData(UpNextGroup.Skipped, "skip")]
    public void Each_up_next_group_has_the_word_the_page_sorts_by(UpNextGroup group, string word)
    {
        Assert.Equal(word, PanelJson.GroupWord(group));
    }

    [Fact]
    public void The_click_menu_sends_each_row_the_page_needs()
    {
        var menu = JsonDocument.Parse(PanelJson.WriteMenu(new ClickMenuView(
            "Window is at 40%",
            "",
            new[] { new ItemCount(SampleView.Plank, 4) },
            2))).RootElement;

        Assert.Equal("Window is at 40%", menu.GetProperty("repair").GetString());
        Assert.Equal("", menu.GetProperty("harvest").GetString());
        Assert.Equal(SampleView.Plank, menu.GetProperty("low")[0].GetProperty("id").GetInt32());
        Assert.Equal(4, menu.GetProperty("low")[0].GetProperty("count").GetInt32());
        Assert.Equal(2, menu.GetProperty("bags").GetInt32());
    }

    [Fact]
    public void An_add_list_is_each_item_with_its_name_and_icon()
    {
        var items = JsonDocument.Parse(PanelJson.WriteItems(new[] { new PickItem(SampleView.CornSeeds, "Corn \"Sweet\" Seeds", "corn.png") })).RootElement;

        Assert.Equal(SampleView.CornSeeds, items[0].GetProperty("id").GetInt32());
        Assert.Equal("Corn \"Sweet\" Seeds", items[0].GetProperty("name").GetString());
        Assert.Equal("corn.png", items[0].GetProperty("icon").GetString());
    }

    [Fact]
    public void KeptPartsGiveTheSameJsonAsWritingEverythingAgain()
    {
        var parts = new PanelJsonParts();
        var first = SampleView.Home();

        Assert.Equal(PanelJson.Write(first), PanelJson.Write(first, parts));

        var later = first with { Time = "23:59", Storages = Array.Empty<StorageView>(), Items = new Dictionary<int, ItemLook> { [7] = new("Rope", "") } };

        Assert.Equal(PanelJson.Write(later), PanelJson.Write(later, parts));
        Assert.NotEqual(PanelJson.Write(first), PanelJson.Write(later, parts));
    }
}
