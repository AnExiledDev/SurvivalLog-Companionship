using Companionship.Core;
using Xunit;
using ExiledToolkit.Kit;

namespace Companionship.Tests;

/// <summary>The Needs you list and its toasts: what only the player can fix, each told once.</summary>
public sealed class NeedsYouTests
{
    private static readonly StuckInBag Corn = new(15026, "Corn", "corn.png", "Produce");
    private static readonly FullTag Dishes = new(1002, "Dishes", new[] { "Fridge", "Cupboard" }, "fridge.png", 12, 12, new[] { "Cooking", "Cook Hot Pot" });

    [Fact]
    public void OnlyWaitingChecksThatNeedYouAreListed()
    {
        var checks = new[]
        {
            new JobCheck(30, "door", JobState.Waiting, "Fix Door", "Front door", "No planks") { NeedsYou = true },
            new JobCheck(1615, "water", JobState.Waiting, "Water", "Planter 1", "Already watered"),
            new JobCheck(44, "window", JobState.Due, "Repair Window", "Kitchen", "") { NeedsYou = true },
        };

        var needs = NeedsYou.From(checks, Array.Empty<StuckInBag>(), Array.Empty<FullTag>(), _ => "", false);

        Assert.Equal(new[] { "check:door" }, needs.Select(need => need.Key));
    }

    [Fact]
    public void BagItemsComeFirstThenFullTagsThenWaitingJobs()
    {
        var checks = new[] { new JobCheck(30, "door", JobState.Waiting, "Fix Door", "Front door", "No planks") { NeedsYou = true } };

        var needs = NeedsYou.From(checks, new[] { Corn }, new[] { Dishes }, _ => "", false);

        Assert.Equal(new[] { "bag:15026", "full:1002", "check:door" }, needs.Select(need => need.Key));
    }

    [Fact]
    public void AWaitingJobSaysWhereAndWhyAndOpensItsTab()
    {
        var checks = new[] { new JobCheck(30, "door", JobState.Waiting, "Fix Door", "Front door", "No planks") { NeedsYou = true } };

        var item = NeedsYou.From(checks, Array.Empty<StuckInBag>(), Array.Empty<FullTag>(), id => "icon" + id, false)[0].Item;

        Assert.Equal(new NeedItem("Fix Door", "Front door. No planks.", "icon30", "repairs", "Open Repairs"), item);
    }

    [Fact]
    public void ABagItemNamesTheTagToAdd()
    {
        var item = NeedsYou.From(Array.Empty<JobCheck>(), new[] { Corn }, Array.Empty<FullTag>(), _ => "", false)[0].Item;

        Assert.Equal("Corn is in a shopping bag", item.Title);
        Assert.Contains("Produce", item.Text);
        Assert.Equal("settings", item.Tab);
    }

    [Fact]
    public void AFullTagNamesItsStoragesAndWhoFillsThem()
    {
        var item = NeedsYou.From(Array.Empty<JobCheck>(), Array.Empty<StuckInBag>(), new[] { Dishes }, _ => "", false)[0].Item;

        Assert.Equal("Fridge, Cupboard: 12 of 12 full", item.Title);
        Assert.Equal("Cooking and Cook Hot Pot put Dishes here. Once it's full, new Dishes goes in a shopping bag.", item.Text);
    }

    [Fact]
    public void ChineseUsesChineseMarks()
    {
        var item = NeedsYou.From(Array.Empty<JobCheck>(), Array.Empty<StuckInBag>(), new[] { Dishes }, _ => "", true)[0].Item;

        Assert.StartsWith("Fridge、Cupboard：", item.Title);
        Assert.StartsWith("Cooking和Cook Hot Pot", item.Text);
    }

    [Fact]
    public void ACardToastsOnceWhileItLasts()
    {
        var seen = new NeedsSeen();
        var door = Card("check:door");
        var corn = Card("bag:15026");

        Assert.Equal(new[] { door }, seen.New(new[] { door }));
        Assert.Equal(new[] { corn }, seen.New(new[] { door, corn }));
        Assert.Empty(seen.New(new[] { door, corn }));
    }

    [Fact]
    public void ACardThatGoesAwayAndComesBackToastsAgain()
    {
        var seen = new NeedsSeen();
        var door = Card("check:door");

        seen.New(new[] { door });
        seen.New(Array.Empty<Need>());

        Assert.Equal(new[] { door }, seen.New(new[] { door }));
    }

    [Fact]
    public void WhoReadsLikeAList()
    {
        Assert.Equal("", JoinTexts.ListWithAnd(false, Array.Empty<string>()));
        Assert.Equal("a", JoinTexts.ListWithAnd(false, new[] { "a" }));
        Assert.Equal("a and b", JoinTexts.ListWithAnd(false, new[] { "a", "b" }));
        Assert.Equal("a, b and c", JoinTexts.ListWithAnd(false, new[] { "a", "b", "c" }));
        Assert.Equal("a、b和c", JoinTexts.ListWithAnd(true, new[] { "a", "b", "c" }));
    }

    private static Need Card(string key) => new(key, new NeedItem(key, "", "", "today", ""));
}
