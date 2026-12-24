using ExiledToolkit.Kit;

namespace Companionship.Core;

/// <summary>
/// The This save line under When she moves in: what kind of run this is, then whether she lives here. It reads the
/// same check the load hook runs, so the line can't promise a move-in that won't happen.
/// </summary>
public static class SaveNote
{

    public static string For(string when, MoveInState run, bool isChinese) =>
        JoinTexts.Sentences(isChinese, new[] { RunPart(run).Pick(isChinese), Status(MoveIn.Decide(when, run)).Pick(isChinese) });

    private static Phrase RunPart(MoveInState run)
    {
        if (!run.IsCasualEndless) return HerTexts.NormalRun;

        return run.EndlessOriginEnding switch
        {
            ModelPick.GirlEnding => HerTexts.AfterGirl,
            ModelPick.GuyEnding => HerTexts.AfterGuy,
            _ => HerTexts.AfterOther,
        };
    }

    private static Phrase Status(MoveInAnswer answer) => answer switch
    {
        MoveInAnswer.AlreadyHere or MoveInAnswer.Back => HerTexts.LivesHere,
        MoveInAnswer.MovedOut => HerTexts.MovedOut,
        MoveInAnswer.NotThisRun => HerTexts.NotThisRun,
        MoveInAnswer.Uninstalling => HerTexts.HasLeft,
        MoveInAnswer.Ask => HerTexts.CanAsk,
        MoveInAnswer.SaidStay => HerTexts.StaysNextDoor,
        MoveInAnswer.WaitingForQuest => HerTexts.WaitsForQuest,
        MoveInAnswer.BridgeStarted => HerTexts.AfterBridge,
        _ => HerTexts.MovesInNext,
    };
}
