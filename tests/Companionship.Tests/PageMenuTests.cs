using Companionship.Core;
using ExiledToolkit;
using Xunit;

namespace Companionship.Tests;

/// <summary>
/// The menu that opens when the player clicks her: three rows always, and Repair now, Harvest now, Craft what's low
/// and Put the shopping bags away only when the plugin says there is something to do.
/// </summary>
public class PageMenuTests
{
    private const string AlwaysThere = "cookmenu:,pause:UntilISay,open:";

    private static readonly ClickMenuView AllToDo = new(
        "Window in the Kitchen is at 40%",
        "2 planters are ripe",
        new[] { new ItemCount(SampleView.Plank, 4), new ItemCount(SampleView.Rope, 1) },
        3);

    private static PageScript MenuFor(ClickMenuView rows, string pausedFor = "")
    {
        var page = new PageScript();

        page.OpenHud();
        page.Poll();
        page.Live(true);
        page.Show(SampleView.Home(pausedFor: pausedFor));
        page.Menu(rows);

        return page;
    }

    // Each row's action and arguments, top to bottom.
    private static string Rows(PageScript page) =>
        page.Text("menu().querySelectorAll('.cmp-mi').map(function (n) { return n.getAttribute('data-act') + ':' + (n.getAttribute('data-args') || ''); }).join(',')");

    private static string MenuText(PageScript page) => page.Text("menu().textContent");

    [Fact]
    public void With_nothing_to_do_only_the_three_rows_that_are_always_there_show()
    {
        var page = MenuFor(SampleView.NothingToDo);

        Assert.Equal("block", page.Text("menu().style.display"));
        Assert.Equal(AlwaysThere, Rows(page));
        Assert.Contains("Cook a Meal", MenuText(page));
        Assert.Contains("Take a break", MenuText(page));
        Assert.Contains("Open Companionship", MenuText(page));
    }

    [Fact]
    public void Each_row_with_something_to_do_shows_with_what_the_plugin_said()
    {
        var page = MenuFor(AllToDo);

        Assert.Equal("cookmenu:,ask:repair,ask:harvest,ask:craft,ask:bags,pause:UntilISay,open:", Rows(page));
        Assert.Contains("Window in the Kitchen is at 40%", MenuText(page));
        Assert.Contains("2 planters are ripe", MenuText(page));
        Assert.Contains("Short on Plank and Rope", MenuText(page));
        Assert.Contains("3 things in the bags", MenuText(page));
    }

    [Theory]
    [InlineData("repair")]
    [InlineData("harvest")]
    [InlineData("craft")]
    [InlineData("bags")]
    public void One_thing_to_do_adds_only_its_own_row(string kind)
    {
        var rows = kind switch
        {
            "repair" => SampleView.NothingToDo with { RepairNow = AllToDo.RepairNow },
            "harvest" => SampleView.NothingToDo with { HarvestNow = AllToDo.HarvestNow },
            "craft" => SampleView.NothingToDo with { Low = AllToDo.Low },
            _ => SampleView.NothingToDo with { BagCount = 1 },
        };

        var page = MenuFor(rows);

        Assert.Equal($"cookmenu:,ask:{kind},pause:UntilISay,open:", Rows(page));
    }

    [Fact]
    public void One_bag_item_reads_as_one_thing()
    {
        var page = MenuFor(SampleView.NothingToDo with { BagCount = 1 });

        Assert.Contains("1 thing in the bags", MenuText(page));
    }

    [Theory]
    [InlineData("repair", AskKind.Repair)]
    [InlineData("harvest", AskKind.Harvest)]
    [InlineData("craft", AskKind.Craft)]
    [InlineData("bags", AskKind.Bags)]
    public void A_job_row_asks_her_for_that_job_and_shuts_the_menu(string kind, AskKind asked)
    {
        var page = MenuFor(AllToDo);

        page.Press("ask", kind);

        Assert.Equal(new PageCommand[] { new PageCommand.Ask(asked) }, page.Sent);
        Assert.Equal("none", page.Text("menu().style.display"));
    }

    [Fact]
    public void Take_a_break_pauses_her_until_the_player_says()
    {
        var page = MenuFor(SampleView.NothingToDo);

        page.Press("pause", "UntilISay");

        Assert.Equal(new PageCommand[] { new PageCommand.Pause(PauseFor.UntilISay) }, page.Sent);
        Assert.Equal("none", page.Text("menu().style.display"));
    }

    [Fact]
    public void While_she_is_on_a_break_the_row_is_back_to_work()
    {
        var page = MenuFor(SampleView.NothingToDo, pausedFor: "until tomorrow");

        Assert.Equal("cookmenu:,resume:,open:", Rows(page));
        Assert.Contains("Back to work", MenuText(page));

        page.Press("resume");

        Assert.Equal(new PageCommand[] { new PageCommand.Resume() }, page.Sent);
    }

    [Fact]
    public void Open_companionship_asks_for_the_panel_on_today()
    {
        var page = MenuFor(SampleView.NothingToDo);

        page.Press("open");

        Assert.Equal(new PageCommand[] { new PageCommand.Open("today") }, page.Sent);
        Assert.Equal("none", page.Text("menu().style.display"));
    }

    [Fact]
    public void Cook_a_meal_shows_a_card_for_each_stat_and_a_pick_cooks_for_it()
    {
        var page = MenuFor(SampleView.NothingToDo);

        page.Press("cookmenu");

        Assert.Equal(4, page.Count("menu().querySelectorAll('.cmp-opt').length"));
        Assert.Contains("Farm Breakfast", MenuText(page));
        Assert.False(page.HasButton("cook", "Life"), "a stat with no dish to cook can be picked");
        Assert.Empty(page.Sent);

        page.Press("cook", "Satiety");

        Assert.Equal(new PageCommand[] { new PageCommand.Cook(CookStat.Satiety) }, page.Sent);
        Assert.Equal("none", page.Text("menu().style.display"));
    }

    [Fact]
    public void A_click_beside_the_menu_shuts_it()
    {
        var page = MenuFor(AllToDo);

        page.Click("menu()");

        Assert.Equal(new PageCommand[] { new PageCommand.Close() }, page.Sent);
        Assert.Equal("none", page.Text("menu().style.display"));
    }

    [Fact]
    public void The_menu_shuts_the_panel()
    {
        var page = new PageScript();

        page.OpenHud();
        page.Poll();
        page.Live(true);
        page.Show(SampleView.Home());
        page.Open("today");
        page.Menu(SampleView.NothingToDo);

        Assert.Equal("none", page.Text("panel().style.display"));
        Assert.Equal("block", page.Text("menu().style.display"));
    }

    // Placing the menu measures it, so a view that changes nothing it shows leaves it where it is.
    [Fact]
    public void A_view_that_only_moves_the_clock_leaves_the_menu_alone()
    {
        var page = MenuFor(AllToDo);

        page.Run("menu().firstChild.kept = true");
        page.Show(SampleView.Home(menu: AllToDo) with { Time = "21:40" });

        Assert.True(page.Is("menu().firstChild.kept"));
    }

    [Fact]
    public void The_menu_shows_what_she_is_doing_now()
    {
        var page = MenuFor(AllToDo);
        var view = SampleView.Home(menu: AllToDo);

        page.Show(view with { Her = view.Her with { Doing = "Sleeping" } });

        Assert.Contains("Sleeping", MenuText(page));
    }
}
