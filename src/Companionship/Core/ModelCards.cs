using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Kit;

namespace Companionship.Core;

/// <summary>
/// The model cards on the Her tab, one per [Model] Model choice but Auto, in the setting's order. The two models built
/// for an NPC at home are marked tried; the player and town models might lack the animations for chores at home.
/// </summary>
public static class ModelCards
{
    private static readonly Phrase GirlNote = new("Built for an NPC at home. She starts as this after the Girl Next Door ending.", "为在家的 NPC 做的。达成「女孩」结局后她就是这个样子。");
    private static readonly Phrase GuyNote = new("Built for an NPC at home. He starts as this after the Companionship ending.", "为在家的 NPC 做的。达成「陪伴」结局后他就是这个样子。");
    private static readonly Phrase PlayerNote = new("A player model.", "玩家角色的模型。");
    private static readonly Phrase TownNote = new("Used for traders and people outside.", "商人和外面的人用的模型。");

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
            "GirlNextDoor" => new ModelCard(model.Choice, name, GirlNote.Pick(isChinese), "Res/NPC/NPC01.png", true),
            "WageSlave" => new ModelCard(model.Choice, name, GuyNote.Pick(isChinese), "Res/NPC/Play01.png", true),
            _ when model.Choice.StartsWith("Town", StringComparison.Ordinal) => new ModelCard(model.Choice, name, TownNote.Pick(isChinese), "", false),
            _ => new ModelCard(model.Choice, name, PlayerNote.Pick(isChinese), "", false),
        };
    }
}
