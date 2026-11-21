using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Kit;

namespace Companionship.Core;

/// <summary>The words for Needs you, Where things went and the toasts, in English and Simplified Chinese.</summary>
public static class PickerTexts
{
    public static readonly Phrase Source = new("Companionship", "陪伴");

    // Needs you
    public static readonly Phrase InBagTitle = new("{0} is in a shopping bag", "{0} 在购物袋里");
    public static readonly Phrase InBagText = new(
        "No storage is tagged {0}, so she can't put it away. Tag a storage {0} and she will.",
        "没有储物家具贴着「{0}」标签，所以她没法收起来。给一个储物家具贴上「{0}」标签，她就会放过去。");
    public static readonly Phrase FullTitle = new("{0}: {1} of {2} full", "{0}：已放 {1}/{2}");
    public static readonly Phrase FullText = new(
        "{0} put {1} here. Once it's full, new {1} goes in a shopping bag.",
        "{0} 用来放「{1}」。放满后，新的「{1}」会放进购物袋。");
    public static readonly Phrase SeeStorageTags = new("See storage tags", "查看储物标签");
    public static readonly Phrase OpenTab = new("Open {0}", "打开「{0}」");
    public static readonly Phrase WhereAndWhy = new("{0}. {1}.", "{0}。{1}。");

    // Where things went
    public static readonly Phrase WentTo = new("{0}: {1} to {2}", "{0}：{1} 放进了 {2}");
    public static readonly Phrase WentToBag = new("{0}: {1} to a shopping bag ({2})", "{0}：{1} 放进了购物袋（{2}）");
    public static readonly Phrase ItemCount = new("{0} x{1}", "{0} x{1}");

    // Toasts
    public static readonly Phrase BagToast = new("{0} went in a shopping bag", "{0} 放进了购物袋");
    public static readonly Phrase JobDoneToast = new("She finished {0}", "她做完了{0}");
    public static readonly Phrase AskedNextToast = new("She'll do {0} next.", "她接下来会做{0}。");

    /// <summary>The panel's tab names by ChoreTab.Id, for the Needs you button.</summary>
    public static readonly IReadOnlyDictionary<string, Phrase> TabNames = new Dictionary<string, Phrase>
    {
        ["farm"] = new("Farm", "种田"),
        ["repairs"] = new("Repairs", "维修"),
        ["house"] = new("Housework", "家务"),
        ["kitchen"] = new("Kitchen", "厨房"),
        ["workshop"] = new("Workshop", "工坊"),
    };

    /// <summary>"a, b and c" in English, and the same with Chinese marks in Chinese.</summary>
    public static string JoinAnd(IReadOnlyList<string> names, bool isChinese)
    {
        if (names.Count < 2) return string.Concat(names);

        var head = string.Join(isChinese ? "、" : ", ", names.Take(names.Count - 1));

        return head + (isChinese ? "和" : " and ") + names[names.Count - 1];
    }
}
