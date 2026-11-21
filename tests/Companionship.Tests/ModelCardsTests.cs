using System.Linq;
using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>
/// The Her tab's model cards. A card that sets the wrong choice gives her a look the player didn't pick, and an untried
/// model marked safe sends her into chores she may have no animation for.
/// </summary>
public sealed class ModelCardsTests
{
    [Fact]
    public void ThereIsOneCardPerChoiceButAutoInTheSettingsOrder()
    {
        var cards = ModelCards.All(_ => null, isChinese: false);

        Assert.Equal(Settings.Model.Choices.Where(choice => choice != ModelPick.Auto), cards.Select(card => card.Choice));
    }

    [Fact]
    public void OnlyTheTwoHomeNpcModelsAreMarkedTried()
    {
        var tried = ModelCards.All(_ => null, isChinese: false).Where(card => card.IsTried).Select(card => card.Choice);

        Assert.Equal(new[] { "GirlNextDoor", "WageSlave" }, tried);
    }

    [Fact]
    public void ACardIsNamedFromItsPlayerRowAndFallsBackToTheChoice()
    {
        var cards = ModelCards.All(row => row switch { 2 => "Girl Next Door", 26 => "Old Joe", _ => null }, isChinese: false);

        Assert.Equal("Girl Next Door", Card(cards, "GirlNextDoor").Name);
        Assert.Equal("Old Joe", Card(cards, "Town1").Name);
        Assert.Equal("Veteran", Card(cards, "Veteran").Name);
    }

    [Fact]
    public void TownModelsSayWhoUsesThemAndThePageGetsChineseWhenTheGameIsInChinese()
    {
        var english = ModelCards.All(_ => null, isChinese: false);
        var chinese = ModelCards.All(_ => null, isChinese: true);

        Assert.Equal("Used for traders and people outside.", Card(english, "Town12").Note);
        Assert.NotEqual(Card(english, "Town12").Note, Card(chinese, "Town12").Note);
        Assert.Equal("A player model.", Card(english, "Student").Note);
    }

    [Fact]
    public void TheHomeNpcModelsHaveAPicture()
    {
        var cards = ModelCards.All(_ => null, isChinese: false);

        Assert.Equal("Res/NPC/NPC01.png", Card(cards, "GirlNextDoor").Pic);
        Assert.Equal("Res/NPC/Play01.png", Card(cards, "WageSlave").Pic);
    }

    private static ModelCard Card(System.Collections.Generic.IReadOnlyList<ModelCard> cards, string choice) =>
        Assert.Single(cards, card => card.Choice == choice);
}
