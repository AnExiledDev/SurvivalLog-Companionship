using ExiledToolkit.Kit;

namespace Companionship.Core;

/// <summary>The words her code puts on screen. Game names (actions, furniture, her name) come from the game's tables.</summary>
public static class HerTexts
{
    /// <summary>Her card when she isn't running a chore or anything of the game's.</summary>
    public static readonly Phrase Idle = new("Free", "空闲");

    /// <summary>Her card when she is doing something of the game's (sleeping, eating) and its name can't be read.</summary>
    public static readonly Phrase Busy = new("Busy", "忙碌中");

    public static readonly Phrase NotHere = new("She isn't home.", "她不在家。");
    public static readonly Phrase Gone = new("That's no longer there.", "那个东西已经不在了。");
    public static readonly Phrase CouldNotStart = new("She couldn't start it.", "她没能开始。");
    public static readonly Phrase Stopped = new("Stopped.", "已停止。");
    public static readonly Phrase Interrupted = new("She was interrupted before she finished.", "她还没做完就被打断了。");
    public static readonly Phrase Siege = new("Stopped for the zombie siege.", "因丧尸攻门而停止。");
    public static readonly Phrase NotNeeded = new("It was already done when she got there.", "她到的时候已经做好了。");
    public static readonly Phrase Error = new("Something went wrong. The log has the details.", "出了点问题，详情见日志。");

    /// <summary>Tidy Magazines when a pile can be tidied now.</summary>
    public static readonly Phrase MagazinesMessy = new("The magazines need tidying.", "杂志需要整理。");

    /// <summary>Tidy Magazines when the button can't be pressed and the game gives no reason.</summary>
    public static readonly Phrase MagazinesNotYet = new("Not now.", "现在不行。");
}
