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
    public static readonly Phrase NotNeeded = new("It was already done when she got there.", "她到的时候已经做好了。");
    public static readonly Phrase Error = new("Something went wrong. The log has the details.", "出了点问题，详情见日志。");

    /// <summary>Tidy Magazines when a pile can be tidied now.</summary>
    public static readonly Phrase MagazinesMessy = new("The magazines need tidying.", "杂志需要整理。");

    /// <summary>Tidy Magazines when the button can't be pressed and the game gives no reason.</summary>
    public static readonly Phrase MagazinesNotYet = new("Not now.", "现在不行。");

    // When a job was last done: "Today 06:05", "Day 3 09:30, Tomato x4".
    public static readonly Phrase Today = new("Today {0}", "今天 {0}");
    public static readonly Phrase Yesterday = new("Yesterday {0}", "昨天 {0}");
    public static readonly Phrase OnDay = new("Day {0} {1}", "第{0}天 {1}");
    public static readonly Phrase WithDetail = new("{0}, {1}", "{0}，{1}");

    // How long her chores are paused. {0} is the time of day.
    public static readonly Phrase Until = new("until {0}", "到 {0}");
    public static readonly Phrase UntilTomorrow = new("until {0} tomorrow", "到明天 {0}");
    public static readonly Phrase UntilYouSay = new("until you say", "直到你说继续");

    // The "This save:" line in the move in settings: what kind of run it is, then whether she lives here.
    public static readonly Phrase AfterGirl = new("casual play after the Girl Next Door ending.", "「女孩」结局后的休闲模式。");
    public static readonly Phrase AfterGuy = new("casual play after the Companionship ending.", "「陪伴」结局后的休闲模式。");
    public static readonly Phrase AfterOther = new("casual play after another ending.", "其他结局后的休闲模式。");
    public static readonly Phrase NormalRun = new("a normal run.", "普通的一局。");
    public static readonly Phrase LivesHere = new("She lives here.", "她住在这里。");
    public static readonly Phrase MovedOut = new("She moved out.", "她已经搬走了。");
    public static readonly Phrase NotThisRun = new("She won't move in on this run.", "这一局她不会搬进来。");
    public static readonly Phrase HasLeft = new("She has left the house.", "她已经离开家了。");
    public static readonly Phrase MovesInNext = new("She moves in next time you come home or load the save.", "下次你回家或读取存档时她会搬进来。");

    public static readonly Phrase CanAsk = new("Your neighbor can move in now.", "你的邻居现在可以搬进来了。");
    public static readonly Phrase StaysNextDoor = new("Your neighbor is staying next door for now.", "你的邻居暂时留在对面。");
    public static readonly Phrase WaitsForQuest = new("Your neighbor can move in once you've helped them get back on their feet.", "等你帮邻居重新站稳脚跟，对方就可以搬进来。");
    public static readonly Phrase AfterBridge = new("You've started the bridge, so your neighbor moves in after that ending.", "你们已经开始搭桥，邻居会在那个结局之后搬进来。");

    // The notes on the model cards.
    public static readonly Phrase GirlNote = new("Built for an NPC at home. She starts as this after the Girl Next Door ending.", "为在家的 NPC 做的。达成「女孩」结局后她就是这个样子。");
    public static readonly Phrase GuyNote = new("Built for an NPC at home. He starts as this after the Companionship ending.", "为在家的 NPC 做的。达成「陪伴」结局后他就是这个样子。");
    public static readonly Phrase PlayerNote = new("A player model.", "玩家角色的模型。");
    public static readonly Phrase TownNote = new("Used for traders and people outside.", "商人和外面的人用的模型。");
}
