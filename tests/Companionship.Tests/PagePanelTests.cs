using Companionship.Core;
using ExiledToolkit.Web;
using Xunit;

namespace Companionship.Tests;

/// <summary>Her panel: each tab draws, and each press sends the plugin the exact command it acts on.</summary>
public class PagePanelTests
{
    private static PageScript PanelOn(string tab, PanelView? view = null, bool isChinese = false)
    {
        var page = new PageScript(isChinese: isChinese);

        page.OpenHud();
        page.Poll();
        page.Live(true);
        page.Show(view ?? SampleView.Home());
        page.Open(tab);

        return page;
    }

    // Something only that tab draws, so a tab that fell back to Today fails.
    private static readonly Dictionary<string, string> MarkOf = new()
    {
        ["today"] = ".cmp-today",
        ["farm"] = ".cmp-ctop",
        ["animals"] = ".cmp-ctop",
        ["repairs"] = ".cmp-ctop",
        ["house"] = ".cmp-ctop",
        ["kitchen"] = ".cmp-ctop",
        ["workshop"] = ".cmp-ctop",
        ["her"] = ".cmp-models",
        ["settings"] = ".cmp-cov",
    };

    public static IEnumerable<object[]> Tabs => PageCommand.Tabs.Select(tab => new object[] { tab });

    [Theory]
    [MemberData(nameof(Tabs))]
    public void Every_tab_opens_and_draws_its_own_page(string tab)
    {
        var page = PanelOn(tab);

        Assert.Equal("flex", page.Text("panel().style.display"));
        Assert.Equal(tab, page.Text("panel().querySelector('.cmp-nav.on').getAttribute('data-args')"));
        Assert.True(page.Is($"panel().querySelector({JsText.Literal(MarkOf[tab])})"), $"{tab} drew no {MarkOf[tab]}");
        Assert.Empty(page.Sent);
    }

    /// <summary>Two sentences in a row get a space between them in English and none in Chinese.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Two_sentences_in_a_row_join_the_way_the_game_language_does(bool isChinese)
    {
        var words = PanelTexts.Page.ToDictionary(word => word.Key, word => word.Phrase.Pick(isChinese));
        var gap = isChinese ? "" : " ";

        Assert.Contains(words["mealNone"] + gap + words["mealCookOwn"], PanelOn("her", isChinese: isChinese).Text("panel().textContent"));
    }

    [Fact]
    public void A_tab_click_switches_tabs_and_tells_the_plugin()
    {
        var page = PanelOn("today");

        page.Press("tab", "farm");

        Assert.Equal(new PageCommand[] { new PageCommand.Open("farm") }, page.Sent);
        Assert.Equal("farm", page.Text("panel().querySelector('.cmp-nav.on').getAttribute('data-args')"));
    }

    [Fact]
    public void The_close_button_shuts_the_panel_and_tells_the_plugin()
    {
        var page = PanelOn("today");

        page.Press("close");

        Assert.Equal(new PageCommand[] { new PageCommand.Close() }, page.Sent);
        Assert.Equal("none", page.Text("panel().style.display"));
    }

    [Fact]
    public void A_switch_sends_the_other_value_and_shows_it_at_once()
    {
        var page = PanelOn("farm");

        page.Press("flip", "Farm.Water.Enabled");
        page.Press("flip", "Farm.Water.Enabled");

        Assert.Equal(new PageCommand[]
        {
            new PageCommand.Set(Settings.WaterEnabled, "false"),
            new PageCommand.Set(Settings.WaterEnabled, "true"),
        }, page.Sent);
    }

    [Fact]
    public void A_choice_sends_the_value_picked()
    {
        var page = PanelOn("farm");

        page.Press("job", "1610");
        page.Press("choose", "Farm.Plant.What|FromMyList");
        page.Press("choose", "Farm.Priority|High");

        Assert.Equal(new PageCommand[]
        {
            new PageCommand.Set(Settings.PlantWhat, "FromMyList"),
            new PageCommand.Set(Settings.FarmPriority, "High"),
        }, page.Sent);
        Assert.Equal("Farm.Plant.What|FromMyList", page.Text("panel().querySelectorAll('.ex-btn.on').filter(function (n) { return n.getAttribute('data-args').indexOf('Farm.Plant.What|') === 0; })[0].getAttribute('data-args')"));
    }

    [Fact]
    public void A_number_steps_by_its_step_and_stops_at_its_limit()
    {
        var page = PanelOn("her");

        page.Press("step", "Eating.Below|1");
        page.Press("step", "Eating.Below|-1");

        Assert.Equal(new PageCommand[]
        {
            new PageCommand.Set(Settings.EatBelow, "45"),
            new PageCommand.Set(Settings.EatBelow, "40"),
        }, page.Sent);

        var atTop = PanelOn("her", SampleView.Home(SampleView.With(Settings.EatBelow, "95")));

        atTop.Press("step", "Eating.Below|1");

        Assert.Empty(atTop.Sent);
    }

    /// <summary>A job whose first setting is a number reads as one thing when it is 1.</summary>
    [Theory]
    [InlineData("house", "1", "keeps 1 day of food in the rat cages")]
    [InlineData("house", "3", "keeps 3 days of food in the rat cages")]
    [InlineData("kitchen", "1", "keeps 1 dish best for Satiety ready")]
    [InlineData("kitchen", "4", "keeps 4 dishes best for Satiety ready")]
    public void A_tab_summary_count_reads_as_one_or_many(string tab, string number, string says)
    {
        var changed = tab == "house"
            ? new Dictionary<Setting, string> { [Settings.RatCagesEnabled] = "true", [Settings.RatCagesDays] = number }
            : new Dictionary<Setting, string> { [Settings.CookingEnabled] = "true", [Settings.CookingKeepReady] = number };

        Assert.Contains(says, PanelOn(tab, SampleView.Home(changed)).Text("textOf(panel(), '.cmp-say')"));
    }

    [Fact]
    public void The_tab_summary_says_what_she_does_with_the_settings_filled_in()
    {
        var page = PanelOn("farm");

        Assert.Equal(
            "She waters dry planters, pulls weeds, gets rid of pests, picks ripe crops, replants the same crop, fertilizes new plants and turns spoiled food into fertilizer.",
            page.Text("textOf(panel(), '.cmp-say')"));

        page.Press("job", "1610");
        page.Press("choose", "Farm.Plant.What|FromMyList");

        Assert.Contains(", plants seeds from your list, ", page.Text("textOf(panel(), '.cmp-say')"));

        page.Press("flip", "Farm.Enabled");

        Assert.StartsWith("Off. ", page.Text("textOf(panel(), '.cmp-say')"));
    }

    [Fact]
    public void My_list_shows_only_while_plant_is_set_to_from_my_list()
    {
        var page = PanelOn("farm");

        page.Press("job", "1610");

        Assert.False(page.HasButton("pick", "Farm.Plant.List"));

        page.Press("choose", "Farm.Plant.What|FromMyList");

        Assert.True(page.HasButton("pick", "Farm.Plant.List"));
    }

    [Fact]
    public void Add_asks_for_the_seed_list_and_a_picked_seed_joins_the_list()
    {
        var page = PanelOn("farm", SampleView.Home(SampleView.With(Settings.PlantWhat, "FromMyList")));

        page.Press("job", "1610");
        page.Press("pick", "Farm.Plant.List");

        Assert.Equal(new PageCommand[] { new PageCommand.Items(ItemPicker.Seeds) }, page.Sent);

        var seeds = new[]
        {
            new PickItem(SampleView.CarrotSeeds, "Carrot Seeds", ""),
            new PickItem(SampleView.CornSeeds, "Corn Seeds", ""),
        };

        // A list meant for another + Add button is not this one.
        page.Items("foods", seeds);

        Assert.False(page.HasButton("pickitem"));

        page.Items("seeds", seeds);

        Assert.False(page.HasButton("pickitem", SampleView.CarrotSeeds.ToString()), "a seed already on the list can be picked again");
        Assert.Contains("Carrot Seeds", page.Text("textOf(panel(), '.have')"));

        // The plugin sends a fresh view every few seconds; the list stays one list.
        page.Show(SampleView.Home(SampleView.With(Settings.PlantWhat, "FromMyList")));

        Assert.Equal(1, page.Count("panel().querySelectorAll('.cmp-pick').length"));

        page.Items("seeds", seeds);
        page.Sent.Clear();
        page.Press("pickitem", SampleView.CornSeeds.ToString());

        Assert.Equal(new PageCommand[] { new PageCommand.Set(Settings.PlantList, "15026,15030,15040") }, page.Sent);
        Assert.False(page.HasButton("pickitem"));
        Assert.Contains("Corn Seeds", page.Text("textOf(panel(), '.ex-chips')"));
    }

    [Fact]
    public void The_x_on_a_chip_takes_that_item_off_the_list()
    {
        var page = PanelOn("farm", SampleView.Home(SampleView.With(Settings.PlantWhat, "FromMyList")));

        page.Press("job", "1610");
        page.Press("drop", "Farm.Plant.List|15026");

        Assert.Equal(new PageCommand[] { new PageCommand.Set(Settings.PlantList, "15030") }, page.Sent);
    }

    [Fact]
    public void Keep_in_stock_steps_one_item_and_a_row_stepped_to_zero_goes()
    {
        var page = PanelOn("workshop");

        page.Press("stock", $"Workshop.Craft.KeepInStock|{SampleView.Plank}|1");
        page.Press("stock", $"Workshop.Craft.KeepInStock|{SampleView.Rope}|-1");

        Assert.Equal(new PageCommand[]
        {
            new PageCommand.Set(Settings.CraftKeepInStock, "20302:5,2400:5,20330:1"),
            new PageCommand.Set(Settings.CraftKeepInStock, "20302:5,2400:5"),
        }, page.Sent);
        Assert.False(page.HasButton("stock", $"Workshop.Craft.KeepInStock|{SampleView.Rope}|1"));
    }

    [Fact]
    public void A_food_tag_chip_adds_or_takes_out_that_tag()
    {
        var page = PanelOn("her");

        page.Press("tagflip", SampleView.Dishes.ToString());
        page.Press("tagflip", "1020");

        Assert.Equal(new PageCommand[]
        {
            new PageCommand.Set(Settings.EatTags, "1020,1027"),
            new PageCommand.Set(Settings.EatTags, "1027"),
        }, page.Sent);
    }

    [Fact]
    public void Up_next_rows_send_their_own_job_key()
    {
        var page = PanelOn("today");

        page.Press("donow", "1615:planter:3");
        page.Press("skip", "1615:planter:3");
        page.Press("unskip", "9121:window:1");

        Assert.Equal(new PageCommand[]
        {
            new PageCommand.DoNow("1615:planter:3"),
            new PageCommand.Skip("1615:planter:3"),
            new PageCommand.Unskip("9121:window:1"),
        }, page.Sent);
        Assert.False(page.HasButton("skip", "9121:window:1"));
        Assert.False(page.HasButton("donow", "9121:window:1"));
    }

    [Fact]
    public void Take_a_break_offers_three_lengths_and_a_break_offers_only_back_to_work()
    {
        var page = PanelOn("today");

        page.Press("pause", "TwoHours");

        Assert.Equal(new PageCommand[] { new PageCommand.Pause(PauseFor.TwoHours) }, page.Sent);
        Assert.Equal(3, page.Count("panelButtons('pause').length"));

        var paused = PanelOn("today", SampleView.Home(pausedFor: "2 hours"));

        Assert.False(paused.HasButton("pause"));

        paused.Press("resume");

        Assert.Equal(new PageCommand[] { new PageCommand.Resume() }, paused.Sent);
    }

    [Fact]
    public void The_bags_button_asks_her_to_put_the_bags_away_only_while_there_are_some()
    {
        var page = PanelOn("settings");

        page.Press("ask", "bags");

        Assert.Equal(new PageCommand[] { new PageCommand.Ask(AskKind.Bags) }, page.Sent);

        var empty = SampleView.Home() with { Bags = Array.Empty<BagItem>() };
        var noBags = PanelOn("settings", empty);

        noBags.Press("ask", "bags");

        Assert.Empty(noBags.Sent);
    }

    [Fact]
    public void Set_takes_the_next_key_as_the_hotkey_and_gives_the_keyboard_back()
    {
        var page = PanelOn("settings");

        Assert.False(page.HasButton("choose", "Panel.Hotkey|None"));

        page.Press("keyset");
        page.Run("fire(field('key'), 'focusin')");
        page.Run("fire(field('key'), 'keydown', { code: 'KeyJ' })");

        Assert.Equal(new PageCommand[]
        {
            new PageCommand.Focus(true),
            new PageCommand.Focus(false),
            new PageCommand.Set(Settings.PanelHotkey, "J"),
        }, page.Sent);
        Assert.Equal("J", page.Text("textOf(panel(), '.cmp-kbd')"));

        page.Sent.Clear();
        page.Press("choose", "Panel.Hotkey|None");

        Assert.Equal(new PageCommand[] { new PageCommand.Set(Settings.PanelHotkey, "None") }, page.Sent);
    }

    [Theory]
    [InlineData("Digit1", "Alpha1")]
    [InlineData("Numpad4", "Keypad4")]
    [InlineData("F12", "F12")]
    [InlineData("Equal", "Equals")]
    public void Set_names_a_key_the_way_unity_does(string code, string keyName)
    {
        var page = PanelOn("settings");

        page.Press("keyset");
        page.Run($"fire(field('key'), 'keydown', {{ code: {JsText.Literal(code)} }})");

        Assert.Equal(new PageCommand[] { new PageCommand.Set(Settings.PanelHotkey, keyName) }, page.Sent);
    }

    [Fact]
    public void Set_skips_a_key_with_no_unity_name_and_esc_stops_it()
    {
        var page = PanelOn("settings");

        page.Press("keyset");
        page.Run("fire(field('key'), 'keydown', { code: 'ShiftLeft' })");

        Assert.Empty(page.Sent);
        Assert.True(page.Is("field('key')"));

        page.Run("fire(field('key'), 'keydown', { code: 'Escape' })");

        Assert.Empty(page.Sent);
        Assert.False(page.Is("field('key')"));
    }

    // The panel lagged because every view, every two seconds, threw away the whole tab and drew it again.
    private static void MarkBody(PageScript page) => page.Run("descendantsOf([panel().querySelector('.cmp-body')]).forEach(function (n) { n.kept = true; })");

    private static bool IsBodyKept(PageScript page) => page.Is("descendantsOf([panel().querySelector('.cmp-body')]).every(function (n) { return n.kept; })");

    [Fact]
    public void A_view_that_only_moves_the_clock_keeps_the_tab_and_moves_the_header()
    {
        var page = PanelOn("today");

        MarkBody(page);
        page.Show(SampleView.Home() with { Time = "21:40" });

        Assert.True(IsBodyKept(page), "the tab was drawn again for a clock tick");
        Assert.Contains("21:40", page.Text("panel().textContent"));
    }

    [Fact]
    public void A_view_that_changes_her_bars_moves_them_and_keeps_today()
    {
        var page = PanelOn("today");
        var view = SampleView.Home();

        MarkBody(page);
        page.Show(view with { Her = view.Her with { Satiety = 20 } });

        Assert.True(IsBodyKept(page), "the tab was drawn again for her bars");
        Assert.Equal("20", page.Text("panel().querySelector('.cmp-stats').querySelector('b').textContent"));
    }

    [Fact]
    public void Her_bars_and_the_day_leave_the_settings_tab_alone()
    {
        var page = PanelOn("settings");
        var view = SampleView.Home();

        MarkBody(page);
        page.Show(view with { Her = view.Her with { Satiety = 20, Doing = "Sleeping" }, Day = 4 });

        Assert.True(IsBodyKept(page));
        Assert.Contains("Sleeping", page.Text("panel().textContent"));
    }

    /// <summary>A setting the plugin refused comes back as it was, and the page has to stop showing the new value.</summary>
    [Fact]
    public void A_refused_setting_goes_back_to_what_it_was()
    {
        var page = PanelOn("farm");
        page.Press("job", "1610");
        var opened = page.Text("panel().querySelector('.cmp-body').textContent");
        page.Press("choose", "Farm.Plant.What|FromMyList");
        Assert.NotEqual(opened, page.Text("panel().querySelector('.cmp-body').textContent"));
        page.Show(SampleView.Home());

        Assert.Equal(opened, page.Text("panel().querySelector('.cmp-body').textContent"));
    }

    [Fact]
    public void The_uninstall_box_says_she_left_only_once_the_setting_is_on()
    {
        var left = PanelTexts.Page.First(word => word.Key == "uninstallLeft").Phrase.En;

        Assert.DoesNotContain(left, PanelOn("settings").Text("panel().textContent"));
        Assert.Contains(left, PanelOn("settings", SampleView.Home(SampleView.With(Settings.UninstallPrep, "true"))).Text("panel().textContent"));
    }

    [Fact]
    public void A_changed_setting_draws_its_own_box_and_leaves_the_others()
    {
        var page = PanelOn("settings");

        MarkBody(page);
        page.Show(SampleView.Home(new Dictionary<Setting, string> { [Settings.PanelHotkey] = "F5" }));

        Assert.False(IsBodyKept(page));
        Assert.Equal("F5", page.Text("textOf(panel(), '.cmp-kbd')"));
        Assert.True(page.Is("panel().querySelector('.cmp-cov').kept"), "the storage box was drawn again for a hotkey");
    }

    [Theory]
    [MemberData(nameof(Tabs))]
    public void The_same_view_again_draws_nothing(string tab)
    {
        var page = PanelOn(tab);

        MarkBody(page);
        page.Show(SampleView.Home());

        Assert.True(IsBodyKept(page));
    }

    [Fact]
    public void A_click_on_an_up_next_row_opens_that_job()
    {
        var page = PanelOn("today");

        page.Press("gojob", "1615");

        Assert.Equal("farm", page.Text("panel().querySelector('.cmp-nav.on').getAttribute('data-args')"));
        Assert.Equal("1615", page.Text("panel().querySelector('.ex-row.on').getAttribute('data-args')"));
    }

    [Fact]
    public void Today_counts_what_is_left_in_shopping_bags_and_offers_to_put_it_away()
    {
        var page = PanelOn("today");

        page.Press("ask", "bags");

        Assert.Equal(new PageCommand[] { new PageCommand.Ask(AskKind.Bags) }, page.Sent);
        Assert.False(PanelOn("today", SampleView.Home() with { Bags = Array.Empty<BagItem>() }).HasButton("ask", "bags"));
    }

    [Fact]
    public void A_long_up_next_list_is_all_drawn_where_the_browser_cannot_tell_a_scroll()
    {
        var view = SampleView.Home();
        var row = view.UpNext[0];
        var many = Enumerable.Range(0, 90).Select(i => row with { Check = row.Check with { Key = "1615:planter:" + i } }).ToArray();

        Assert.Equal(90, PanelOn("today", view with { UpNext = many }).Count("panel().querySelectorAll('.cmp-plan').length"));
    }
}
