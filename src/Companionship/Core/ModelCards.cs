using System;
using System.Collections.Generic;
using System.Linq;

namespace Companionship.Core;

/// <summary>
/// The model cards on the Her tab, one per [Model] Model choice but Auto, in the setting's order. The two models built
/// for an NPC at home are marked tried; the player and town models might lack the animations for chores at home.
/// </summary>
public static class ModelCards
{

    /// <summary>
    /// nameOf gives a Config_Player row's name in the game's language, null when it has none; the card then shows the
    /// choice word. Pictures are web UI paths, "" where the game has no picture for that model.
    /// </summary>
    public static IReadOnlyList<ModelCard> All(Func<int, string?> nameOf, bool isChinese) =>
        Settings.Model.Choices
            .Where(choice => choice != ModelPick.Auto)
            .Select(choice => Card(ModelPick.Pick(choice, 0, false, 0), nameOf, isChinese))
            .ToList();

    private static ModelCard Card(HerModel model, Func<int, string?> nameOf, bool isChinese)
    {
        var name = nameOf(model.NameRow) is { Length: > 0 } found ? found : model.Choice;

        return model.Choice switch
        {
            "GirlNextDoor" => new ModelCard(model.Choice, name, HerTexts.GirlNote.Pick(isChinese), "Res/NPC/NPC01.png", true),
            "WageSlave" => new ModelCard(model.Choice, name, HerTexts.GuyNote.Pick(isChinese), "Res/NPC/Play01.png", true),
            _ when model.Choice.StartsWith("Town", StringComparison.Ordinal) => new ModelCard(model.Choice, name, HerTexts.TownNote.Pick(isChinese), "", false),
            _ => new ModelCard(model.Choice, name, HerTexts.PlayerNote.Pick(isChinese), "", false),
        };
    }
}
