using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>The panel lagged because every view read every storage and the cook book again. These check when it does.</summary>
public sealed class PanelRefreshTests
{
    [Fact]
    public void Nothing_is_built_while_the_panel_is_shut()
    {
        var refresh = new PanelRefresh();

        refresh.Changed();

        Assert.Equal(PanelDue.Nothing, refresh.Due(100, isOpen: false));
    }

    [Fact]
    public void The_first_view_reads_everything()
    {
        Assert.Equal(new PanelDue(true, true), new PanelRefresh().Due(100, isOpen: true));
    }

    [Fact]
    public void Between_live_refreshes_nothing_is_built()
    {
        var refresh = new PanelRefresh();

        refresh.Due(100, true);

        Assert.Equal(PanelDue.Nothing, refresh.Due(100 + PanelRefresh.LiveSeconds - 0.1, true));
    }

    [Fact]
    public void A_live_refresh_does_not_read_the_slow_parts_again()
    {
        var refresh = new PanelRefresh();

        refresh.Due(100, true);

        Assert.Equal(new PanelDue(true, false), refresh.Due(100 + PanelRefresh.LiveSeconds, true));
    }

    [Fact]
    public void The_slow_parts_are_read_again_after_ten_seconds_open()
    {
        var refresh = new PanelRefresh();

        refresh.Due(100, true);

        Assert.True(refresh.Due(100 + PanelRefresh.SlowSeconds, true).Slow);
    }

    [Fact]
    public void A_change_reads_everything_on_the_next_frame()
    {
        var refresh = new PanelRefresh();

        refresh.Due(100, true);
        refresh.Changed();

        Assert.Equal(new PanelDue(true, true), refresh.Due(100.02, true));
    }

    [Fact]
    public void Many_changes_in_one_frame_make_one_build()
    {
        var refresh = new PanelRefresh();

        refresh.Due(100, true);
        refresh.Changed();
        refresh.Changed();
        refresh.Changed();

        Assert.True(refresh.Due(100.02, true).Show);
        Assert.Equal(PanelDue.Nothing, refresh.Due(100.04, true));
    }

    [Fact]
    public void A_change_while_shut_still_reads_everything_once_it_opens()
    {
        var refresh = new PanelRefresh();

        refresh.Due(100, true);
        refresh.Changed();
        refresh.Due(101, isOpen: false);

        Assert.Equal(new PanelDue(true, true), refresh.Due(101.5, true));
    }

    [Fact]
    public void Opening_the_panel_again_reads_everything_at_once()
    {
        var refresh = new PanelRefresh();

        refresh.Due(100, true);
        refresh.Due(100.5, isOpen: false);

        Assert.Equal(new PanelDue(true, true), refresh.Due(101, true));
    }

    [Fact]
    public void A_view_built_outside_due_counts_as_the_latest()
    {
        var refresh = new PanelRefresh();

        refresh.Changed();
        refresh.Built(100, wasSlow: true);

        Assert.Equal(PanelDue.Nothing, refresh.Due(100.02, true));
        Assert.Equal(new PanelDue(true, false), refresh.Due(100 + PanelRefresh.LiveSeconds, true));
    }
}
