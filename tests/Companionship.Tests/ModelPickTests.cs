using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>Which model she gets: Auto follows the run, any other choice is that model.</summary>
public sealed class ModelPickTests
{
    [Fact]
    public void AutoAfterTheGirlEndingIsTheGirlNextDoor()
    {
        Assert.Same(ModelPick.GirlNextDoor, ModelPick.Pick("Auto", playerSelectId: 2, isCasualEndless: true, endlessOriginEnding: 6));
    }

    [Fact]
    public void AutoAfterTheGuyEndingIsTheGuyFromWork()
    {
        Assert.Same(ModelPick.WageSlave, ModelPick.Pick("Auto", playerSelectId: 1, isCasualEndless: true, endlessOriginEnding: 12));
    }

    [Theory]
    [InlineData(1, "GirlNextDoor")]
    [InlineData(2, "WageSlave")]
    [InlineData(3, "GirlNextDoor")]
    [InlineData(4, "GirlNextDoor")]
    public void AutoFromTheStartIsYourCharactersNeighbor(int playerSelectId, string expected)
    {
        Assert.Equal(expected, ModelPick.Pick("Auto", playerSelectId, isCasualEndless: false, endlessOriginEnding: 0).Choice);
    }

    [Fact]
    public void AnEndingOnlyCountsInAnEndlessRun()
    {
        // A story run carries no ending; a stray 12 must not turn the Wage Slave's neighbor into the guy.
        Assert.Same(ModelPick.GirlNextDoor, ModelPick.Pick("Auto", playerSelectId: 1, isCasualEndless: false, endlessOriginEnding: 12));
    }

    [Fact]
    public void AnEndlessRunAfterAnotherEndingFallsBackToTheNeighbor()
    {
        Assert.Same(ModelPick.WageSlave, ModelPick.Pick("Auto", playerSelectId: 2, isCasualEndless: true, endlessOriginEnding: 3));
    }

    [Fact]
    public void ANamedChoiceIgnoresTheRun()
    {
        Assert.Same(ModelPick.Veteran, ModelPick.Pick("Veteran", playerSelectId: 2, isCasualEndless: true, endlessOriginEnding: 6));
        Assert.Same(ModelPick.Student, ModelPick.Pick("Student", 1, false, 0));
        Assert.Same(ModelPick.WarehouseManager, ModelPick.Pick("WarehouseManager", 1, false, 0));
        Assert.Same(ModelPick.WageSlave, ModelPick.Pick("WageSlave", 1, true, 6));
        Assert.Same(ModelPick.GirlNextDoor, ModelPick.Pick("GirlNextDoor", 2, true, 12));
    }

    [Theory]
    [InlineData("Town1", "Player/NPC1", 26)]
    [InlineData("Town5", "Player/NPC5", 29)]
    [InlineData("Town12", "Player/NPC12", 33)]
    public void ATownChoiceIsThatTownNpc(string choice, string spine, int nameRow)
    {
        var model = ModelPick.Pick(choice, 1, false, 0);

        Assert.Equal(new HerModel(choice, spine, nameRow), model);
    }

    [Theory]
    [InlineData("Town0")]
    [InlineData("Town13")]
    [InlineData("Town01")]
    [InlineData("Nobody")]
    [InlineData("")]
    public void AWordTheCfgDoesNotKnowActsLikeAuto(string choice)
    {
        Assert.Same(ModelPick.WageSlave, ModelPick.Pick(choice, playerSelectId: 2, isCasualEndless: false, endlessOriginEnding: 0));
    }

    [Fact]
    public void EveryModelChoiceInTheSettingIsPickable()
    {
        foreach (var choice in Settings.Model.Choices)
        {
            if (choice == ModelPick.Auto) continue;

            Assert.Equal(choice, ModelPick.Pick(choice, 1, false, 0).Choice);
        }
    }
}
