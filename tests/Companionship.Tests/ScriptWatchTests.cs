using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>The page probe ran every two seconds for the whole game. These check it runs only while the script may be missing.</summary>
public sealed class ScriptWatchTests
{
    [Fact]
    public void It_probes_until_the_page_answers()
    {
        var watch = new ScriptWatch { CanHearReloads = true };

        Assert.True(watch.ShouldProbe);
    }

    [Fact]
    public void It_stops_once_the_page_answers()
    {
        var watch = new ScriptWatch { CanHearReloads = true };

        watch.Answered();

        Assert.False(watch.ShouldProbe);
    }

    [Fact]
    public void A_reload_starts_the_probe_again_until_the_next_answer()
    {
        var watch = new ScriptWatch { CanHearReloads = true };

        watch.Answered();
        watch.Reloaded();

        Assert.True(watch.ShouldProbe);

        watch.Answered();

        Assert.False(watch.ShouldProbe);
    }

    [Fact]
    public void Without_the_reload_hook_it_never_stops()
    {
        var watch = new ScriptWatch { CanHearReloads = false };

        watch.Answered();

        Assert.True(watch.ShouldProbe);
    }
}
