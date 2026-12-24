using ExiledToolkit.Kit;

namespace Companionship.Core;

/// <summary>The move in question, shown in the game's event window after the second part of the neighbor's story.</summary>
public static class OfferTexts
{
    public static readonly Phrase GirlTitle = new(
        "Room for one more?",
        "多一个人一起住？");

    public static readonly Phrase GuyTitle = new(
        "Room for one more?",
        "多一个人一起住？");

    public static readonly Phrase GirlQuestion = new(
        "She's doing fine on her own now, but it's lonely over there. She asks if she can move in with you.\n\nIf she moves in, her storyline ends here. You won't build the bridge, and you can't get the Girl Next Door ending in this run.\n\nIf she stays next door, her storyline goes on. You can still ask her to move in from the Companionship panel until the bridge starts, on day 76 or later.",
        "她现在一个人也过得不错，只是那边太冷清了。她问能不能搬来和你一起住。\n\n如果她搬进来，她的故事线就到此结束。你们不会再搭桥，这一局也无法达成「女孩」结局。\n\n如果她留在对面，故事线会继续。开始搭桥之前（第 76 天或更晚），你还可以在本模组的面板里请她搬进来。");

    public static readonly Phrase GuyQuestion = new(
        "He's doing fine on his own now, but it's lonely over there. He asks if he can move in with you.\n\nIf he moves in, his storyline ends here. You won't build the bridge, and you can't get the Companionship ending in this run.\n\nIf he stays next door, his storyline goes on. You can still ask him to move in from the Companionship panel until the bridge starts, on day 76 or later.",
        "他现在一个人也过得不错，只是那边太冷清了。他问能不能搬来和你一起住。\n\n如果他搬进来，他的故事线就到此结束。你们不会再搭桥，这一局也无法达成「陪伴」结局。\n\n如果他留在对面，故事线会继续。开始搭桥之前（第 76 天或更晚），你还可以在本模组的面板里请他搬进来。");

    public static readonly Phrase MoveIn = new(
        "Move in (ends the storyline)",
        "搬进来（故事线结束）");

    public static readonly Phrase Stay = new(
        "Stay next door (storyline goes on)",
        "留在对面（故事线继续）");
}
