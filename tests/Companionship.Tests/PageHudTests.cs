using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>The heart button in the HUD's tool column and its count, as the Panel settings say.</summary>
public class PageHudTests
{
    private static PageScript InGame()
    {
        var page = new PageScript();

        page.OpenHud();
        page.Poll();

        return page;
    }

    [Fact]
    public void The_button_shows_only_in_a_game_where_she_lives_and_opens_the_panel()
    {
        var page = InGame();

        Assert.True(page.HasSaidReady);
        Assert.False(page.Is("hudButton()"));

        page.Live(true);

        Assert.True(page.Is("hudPage().querySelector('.vertical-tools').firstChild === hudButton()"));

        page.Click("hudButton()");

        Assert.Equal(new PageCommand[] { new PageCommand.Toggle() }, page.Sent);

        page.Live(false);

        Assert.False(page.Is("hudButton()"));
    }

    [Fact]
    public void Show_the_button_off_hides_it_in_a_game()
    {
        var page = InGame();

        page.Live(true, showButton: false);

        Assert.False(page.Is("hudButton()"));
    }

    [Fact]
    public void The_count_shows_what_needs_you_and_goes_away_at_zero_or_with_show_a_count_off()
    {
        var page = InGame();

        page.Live(true);
        page.Badge(2);

        Assert.Equal("2", page.Text("hudButton().querySelector('.cmp-hud-badge').textContent"));

        page.Badge(0);

        Assert.False(page.Is("hudButton().querySelector('.cmp-hud-badge')"));

        page.Badge(3);
        page.Live(true, showBadge: false);

        Assert.False(page.Is("hudButton().querySelector('.cmp-hud-badge')"));
    }

    [Fact]
    public void The_tip_names_the_hotkey_only_while_one_is_set()
    {
        var page = InGame();

        page.Live(true, key: "K");

        Assert.Equal("K", page.Text("hudButton().querySelector('.entry-tip-key').textContent"));
        Assert.Contains("Companionship", page.Text("hudButton().querySelector('.entry-tip-title').textContent"));

        page.Live(true, key: "None");

        Assert.False(page.Is("hudButton().querySelector('.entry-tip-key')"));
    }

    [Fact]
    public void The_button_comes_when_the_toolkit_loads_after_the_page()
    {
        var page = new PageScript(isToolkitFirst: false);

        page.Live(true);

        Assert.False(page.HasSaidReady);

        page.LoadToolkit();
        page.OpenHud();
        page.Poll();
        page.Live(true, key: "K");

        Assert.True(page.HasSaidReady);
        Assert.True(page.Is("hudButton()"));
    }
}
