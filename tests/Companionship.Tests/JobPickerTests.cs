using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>Up next and her next job come from the same order, so these pin the order rule itself.</summary>
public sealed class JobPickerTests
{
    // Default tab priorities: Farm Normal, Repairs High, Housework Low, Kitchen Normal, Workshop Low.
    private const int Water = 1615;
    private const int Harvest = 1617;
    private const int FixDoor = 30;
    private const int TidyMagazines = 217;
    private const int Cooking = 1700;

    [Fact]
    public void AHigherPriorityTabGoesFirst()
    {
        var order = Keys(Input(new[] { Check(Water, "water"), Check(FixDoor, "door") }));

        Assert.Equal(new[] { "door", "water" }, order);
    }

    [Fact]
    public void TabPriorityIsReadFromTheSettings()
    {
        var settings = new TestSettings()
            .With(Settings.FarmPriority, "High")
            .With(Settings.RepairsPriority, "Low");

        var order = Keys(Input(new[] { Check(FixDoor, "door"), Check(Water, "water") }, settings: settings));

        Assert.Equal(new[] { "water", "door" }, order);
    }

    [Fact]
    public void SamePriorityGoesByTabOrderThenJobOrder()
    {
        var order = Keys(Input(new[] { Check(Cooking, "cook"), Check(Harvest, "harvest"), Check(Water, "water") }));

        Assert.Equal(new[] { "water", "harvest", "cook" }, order);
    }

    [Fact]
    public void GroupsGoNowThenDueThenWaitingThenSkipped()
    {
        var input = Input(
            new[]
            {
                Check(Water, "skipped"),
                Check(Water, "waiting", JobState.Waiting),
                Check(Water, "due"),
                Check(TidyMagazines, "now"),
            },
            current: "now",
            skipped: new[] { "skipped" });

        var rows = JobPicker.Order(input);

        Assert.Equal(new[] { "now", "due", "waiting", "skipped" }, rows.Select(row => row.Check.Key));
        Assert.Equal(new[] { UpNextGroup.Now, UpNextGroup.Due, UpNextGroup.Waiting, UpNextGroup.Skipped }, rows.Select(row => row.Group));
    }

    [Fact]
    public void AnAskedJobGoesAheadOfHigherPriorityWorkNewestAskFirst()
    {
        var input = Input(
            new[] { Check(FixDoor, "door"), Check(TidyMagazines, "books"), Check(Water, "water") },
            asked: new Dictionary<string, long> { ["books"] = 1, ["water"] = 2 });

        var rows = JobPicker.Order(input);

        Assert.Equal(new[] { "water", "books", "door" }, rows.Select(row => row.Check.Key));
        Assert.Equal(new[] { true, true, false }, rows.Select(row => row.IsAsked));
    }

    [Fact]
    public void AnAskStaysInsideItsGroup()
    {
        var input = Input(
            new[] { Check(Water, "waiting", JobState.Waiting), Check(TidyMagazines, "books") },
            asked: new Dictionary<string, long> { ["waiting"] = 1 });

        Assert.Equal(new[] { "books", "waiting" }, Keys(input));
    }

    [Fact]
    public void ATurnedOffJobOrTabIsLeftOut()
    {
        var settings = new TestSettings()
            .With(Settings.WaterEnabled, false)
            .With(Settings.RepairsEnabled, false);

        var order = Keys(Input(new[] { Check(Water, "water"), Check(FixDoor, "door"), Check(Harvest, "harvest") }, settings: settings));

        Assert.Equal(new[] { "harvest" }, order);
    }

    [Fact]
    public void ATurnedOffJobStaysWhenAskedOrWhenSheIsOnIt()
    {
        var settings = new TestSettings()
            .With(Settings.WaterEnabled, false)
            .With(Settings.RepairsEnabled, false);
        var input = Input(
            new[] { Check(Water, "water"), Check(FixDoor, "door") },
            current: "door",
            asked: new Dictionary<string, long> { ["water"] = 1 },
            settings: settings);

        Assert.Equal(new[] { "door", "water" }, Keys(input));
    }

    [Fact]
    public void NotDueShowsOnlyWhenAskedAndThenCountsAsDue()
    {
        var checks = new[] { Check(FixDoor, "door", JobState.NotDue), Check(Water, "water") };

        Assert.Equal(new[] { "water" }, Keys(Input(checks)));

        var rows = JobPicker.Order(Input(checks, asked: new Dictionary<string, long> { ["door"] = 1 }));

        Assert.Equal(new[] { "door", "water" }, rows.Select(row => row.Check.Key));
        Assert.Equal(UpNextGroup.Due, rows[0].Group);
    }

    [Fact]
    public void AnUnknownJobIsLeftOutUnlessAsked()
    {
        var checks = new[] { Check(99999, "unknown"), Check(TidyMagazines, "books") };

        Assert.Equal(new[] { "books" }, Keys(Input(checks)));
        Assert.Equal(new[] { "unknown", "books" }, Keys(Input(checks, asked: new Dictionary<string, long> { ["unknown"] = 1 })));
    }

    [Fact]
    public void NextIsTheFirstDueRowAndNeverTheJobSheIsOn()
    {
        var input = Input(new[] { Check(FixDoor, "door"), Check(Water, "water") }, current: "door");

        Assert.Equal("water", JobPicker.Next(input)?.Key);
    }

    [Fact]
    public void NextIsNullWhenNothingIsDue()
    {
        var input = Input(new[] { Check(Water, "waiting", JobState.Waiting), Check(Water, "skipped") }, skipped: new[] { "skipped" });

        Assert.Null(JobPicker.Next(input));
    }

    [Fact]
    public void NextFollowsTheOrder()
    {
        var input = Input(new[] { Check(Water, "water"), Check(FixDoor, "door") });

        Assert.Equal(JobPicker.Order(input)[0].Check, JobPicker.Next(input));
        Assert.Equal("door", JobPicker.Next(input)?.Key);
    }

    private static JobCheck Check(int actionId, string key, JobState state = JobState.Due) => new(actionId, key, state, key, "", "");

    private static PickerInput Input(
        IReadOnlyList<JobCheck> checks,
        string? current = null,
        Dictionary<string, long>? asked = null,
        IEnumerable<string>? skipped = null,
        ISettings? settings = null) =>
        new(checks, current, asked ?? new Dictionary<string, long>(), new HashSet<string>(skipped ?? Array.Empty<string>()), settings ?? new TestSettings());

    private static string[] Keys(PickerInput input) => JobPicker.Order(input).Select(row => row.Check.Key).ToArray();
}
