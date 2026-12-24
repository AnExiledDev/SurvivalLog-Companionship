using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

public class SleepRuleTests
{
    private const long Hour = 3600;

    private static long At(int day, int hour) => day * GameClock.Day + hour * Hour;

    [Fact]
    public void Night_runs_from_22_to_6()
    {
        Assert.False(SleepRule.IsNight(At(3, 21)));
        Assert.True(SleepRule.IsNight(At(3, 22)));
        Assert.True(SleepRule.IsNight(At(4, 5)));
        Assert.False(SleepRule.IsNight(At(4, 6)));
    }

    [Fact]
    public void A_night_counts_as_the_day_it_started_on()
    {
        Assert.Equal(3, SleepRule.NightOf(At(3, 23)));
        Assert.Equal(3, SleepRule.NightOf(At(4, 2)));
        Assert.Equal(-1, SleepRule.NightOf(At(0, 2)));
    }

    [Fact]
    public void She_goes_to_bed_once_a_night()
    {
        var settings = new TestSettings();

        Assert.Equal(SleepKind.Sleep, SleepRule.Want(At(3, 22), 100, null, settings));
        Assert.Equal(SleepKind.Sleep, SleepRule.Want(At(3, 22), 100, 2, settings));
        Assert.Equal(SleepKind.None, SleepRule.Want(At(4, 4), 100, 3, settings));
        Assert.Equal(SleepKind.None, SleepRule.Want(At(4, 12), 100, null, settings));
    }

    [Fact]
    public void She_naps_when_her_stamina_drops_under_the_setting()
    {
        var settings = new TestSettings().With(Settings.SleepNapBelow, 30);

        Assert.Equal(SleepKind.Nap, SleepRule.Want(At(4, 12), 29, null, settings));
        Assert.Equal(SleepKind.None, SleepRule.Want(At(4, 12), 30, null, settings));
    }

    [Fact]
    public void Sharing_takes_the_double_bed_even_with_you_in_it()
    {
        var single = new BedSpot(1, false, true, true);
        var shared = new BedSpot(2, true, false, false);

        Assert.Equal(shared, SleepRule.Bed(new[] { single, shared }, new TestSettings().With(Settings.SleepShareBed, true)));
    }

    [Fact]
    public void Without_a_double_bed_she_takes_a_free_bed_on_her_floor()
    {
        var taken = new BedSpot(1, false, false, true);
        var upstairs = new BedSpot(2, false, true, false);
        var free = new BedSpot(3, false, true, true);

        Assert.Equal(free, SleepRule.Bed(new[] { taken, upstairs, free }, new TestSettings()));
    }

    [Fact]
    public void Not_sharing_leaves_the_double_beds_to_you()
    {
        var shared = new BedSpot(2, true, true, true);
        var settings = new TestSettings().With(Settings.SleepShareBed, false);

        Assert.Null(SleepRule.Bed(new[] { shared }, settings));
        Assert.Equal(3, SleepRule.Bed(new[] { shared, new BedSpot(3, false, true, true) }, settings)!.Id);
    }

    [Fact]
    public void A_bed_button_is_known_by_its_sleep_effect()
    {
        Assert.Equal(SleepKind.Sleep, SleepRule.KindOf("Action/Sleep_6Hour"));
        Assert.Equal(SleepKind.Sleep, SleepRule.KindOf("Action/Sleep_6Hour_NoSpeed"));
        Assert.Equal(SleepKind.Nap, SleepRule.KindOf("Action/Sleep_1Hour"));
        Assert.Equal(SleepKind.None, SleepRule.KindOf("Furniture_Bar_Default"));
        Assert.Equal(SleepKind.None, SleepRule.KindOf(null));
    }

    [Fact]
    public void With_no_bed_she_sleeps_where_she_stands()
    {
        Assert.Null(SleepRule.Bed(Array.Empty<BedSpot>(), new TestSettings()));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Sharing_with_two_double_beds_she_takes_the_one_you_are_in(bool isYoursFirst)
    {
        var yours = new BedSpot(1, true, false, true);
        var other = new BedSpot(2, true, true, true);
        var beds = isYoursFirst ? new[] { yours, other } : new[] { other, yours };

        Assert.Equal(yours, SleepRule.Bed(beds, new TestSettings().With(Settings.SleepShareBed, true)));
    }

    /// <summary>Otherwise she stays up on the night you load back to, because she already slept it once.</summary>
    [Fact]
    public void Loading_a_save_from_before_she_went_to_bed_forgets_that_she_slept()
    {
        Assert.Null(SleepRule.BedtimeAfterLoad(At(3, 23), At(3, 20)));
        Assert.Equal(At(3, 23), SleepRule.BedtimeAfterLoad(At(3, 23), At(4, 9)));
        Assert.Null(SleepRule.BedtimeAfterLoad(null, At(4, 9)));
    }
}
