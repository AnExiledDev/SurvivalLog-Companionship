using ExiledToolkit.Kit;

namespace Companionship.Core;

/// <summary>
/// The This save line under When she moves in: what kind of run this is, then whether she lives here. It reads the
/// same check the load hook runs, so the line can't promise a move-in that won't happen.
/// </summary>
public static class SaveNote
{
    private static readonly Phrase AfterGirl = new("casual play after the Girl Next Door ending.", "「女孩」结局后的休闲模式。");
    private static readonly Phrase AfterGuy = new("casual play after the Companionship ending.", "「陪伴」结局后的休闲模式。");
    private static readonly Phrase AfterOther = new("casual play after another ending.", "其他结局后的休闲模式。");
    private static readonly Phrase NormalRun = new("a normal run.", "普通的一局。");

    private static readonly Phrase LivesHere = new("She lives here.", "她住在这里。");
    private static readonly Phrase MovedOut = new("She moved out.", "她已经搬走了。");
    private static readonly Phrase NotThisRun = new("She won't move in on this run.", "这一局她不会搬进来。");
    private static readonly Phrase HasLeft = new("She has left the house.", "她已经离开家了。");
    private static readonly Phrase MovesInNext = new("She moves in next time you come home or load the save.", "下次你回家或读取存档时她会搬进来。");

    public static string For(string when, MoveInState run, bool isChinese) =>
        RunPart(run).Pick(isChinese) + " " + Status(MoveIn.Decide(when, run)).Pick(isChinese);

    private static Phrase RunPart(MoveInState run)
    {
        if (!run.IsCasualEndless) return NormalRun;

        return run.EndlessOriginEnding switch
        {
            ModelPick.GirlEnding => AfterGirl,
            ModelPick.GuyEnding => AfterGuy,
            _ => AfterOther,
        };
    }

    private static Phrase Status(MoveInAnswer answer) => answer switch
    {
        MoveInAnswer.AlreadyHere or MoveInAnswer.Back => LivesHere,
        MoveInAnswer.MovedOut => MovedOut,
        MoveInAnswer.NotThisRun => NotThisRun,
        MoveInAnswer.Uninstalling => HasLeft,
        _ => MovesInNext,
    };
}
