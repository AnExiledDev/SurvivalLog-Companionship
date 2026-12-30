using ExiledToolkit.Kit;

namespace Companionship.Core;

/// <summary>The words the Animals jobs put on screen. Names of pens, animals and items come from the game's tables.</summary>
public static class PenTexts
{
    // Job names
    public static readonly Phrase CleanPens = new("Clean the Pens", "清理养殖舍");
    public static readonly Phrase FeedPens = new("Feed the Animals", "喂养动物");
    public static readonly Phrase CollectEggs = new("Collect Eggs and Down", "收蛋和羽绒");
    public static readonly Phrase TreatSick = new("Treat Sick Animals", "给动物治病");
    public static readonly Phrase DisinfectPens = new("Disinfect the Pens", "给养殖舍消毒");
    public static readonly Phrase RemoveDead = new("Remove Dead Animals", "清走死掉的动物");
    public static readonly Phrase TakeOutGrown = new("Take Out Grown Animals", "取出成年动物");
    public static readonly Phrase GrindFeed = new("Grind Animal Feed", "研磨饲料");

    /// <summary>Clean the Pens. {0} is how much manure lies in the pen.</summary>
    public static readonly Phrase Manure = new("Manure in the pen: {0}.", "养殖舍里的粪肥：{0}。");

    /// <summary>Clean the Pens when the trough is what needs emptying. {0} is how much it holds, {1} how much fits.</summary>
    public static readonly Phrase Trough = new("The Manure Trough is at {0} of {1}.", "集粪槽 {0}/{1}。");

    public static readonly Phrase Clean = new("The pen is clean.", "养殖舍很干净。");

    /// <summary>Feed the Animals. {0} is the days the food lasts, such as 1.5.</summary>
    public static readonly Counted FoodLow = new(new("Food for only {0} day.", "食物只够 {0} 天。"), new("Food for only {0} days.", "食物只够 {0} 天。"));

    public static readonly Counted FoodFine = new(new("Food for {0} day.", "食物还够 {0} 天。"), new("Food for {0} days.", "食物还够 {0} 天。"));

    public static readonly Phrase NoAnimals = new("There are no animals in it.", "里面没有动物。");

    public static readonly Phrase NoFood = new("No food in tagged storage that these animals can eat.", "贴了标签的储物柜里没有这些动物能吃的食物。");

    public static readonly Phrase NoFeed = new("No animal feed in tagged storage that these animals can eat.", "贴了标签的储物柜里没有这些动物能吃的饲料。");

    /// <summary>The Last line after Feed the Animals. {0} is the pen, {1} and {2} the days of food before and after.</summary>
    public static readonly Phrase Fed = new("{0} {1} to {2} days of food", "{0} 食物 {1} 天到 {2} 天");

    /// <summary>Collect Eggs and Down. {0} is how many she takes.</summary>
    public static readonly Counted EggsReady = new(new("{0} egg to collect.", "有 {0} 个蛋可以收。"), new("{0} eggs to collect.", "有 {0} 个蛋可以收。"));

    /// <summary>{0} is the item's name, {1} how many.</summary>
    public static readonly Phrase DownReady = new("{0} to collect: {1}.", "可以收取{0}：{1}。");

    public static readonly Phrase NothingToCollect = new("Nothing to collect.", "没有东西可以收。");

    public static readonly Counted SickNow = new(new("{0} sick animal.", "{0} 只动物生病了。"), new("{0} sick animals.", "{0} 只动物生病了。"));

    public static readonly Phrase NoneSick = new("No sick animals.", "没有生病的动物。");

    public static readonly Phrase NoMedicine = new("No medicine for it in storage tagged for medicine.", "贴了药品标签的储物柜里没有对症的药。");

    /// <summary>The Last line after Treat Sick Animals. {0} is how many got better, {1} the pen.</summary>
    public static readonly Counted Treated = new(new("{1}: {0} animal treated", "{1}：治好了 {0} 只动物"), new("{1}: {0} animals treated", "{1}：治好了 {0} 只动物"));

    public static readonly Phrase NotDisinfected = new("The pen isn't disinfected.", "养殖舍没有消毒。");

    /// <summary>{0} is the days it still lasts, such as 1.5.</summary>
    public static readonly Counted DisinfectedFor = new(new("Disinfected for {0} more day.", "消毒效果还有 {0} 天。"), new("Disinfected for {0} more days.", "消毒效果还有 {0} 天。"));

    public static readonly Phrase NoRisk = new("The pen is clean and nothing is sick.", "养殖舍很干净，也没有动物生病。");

    /// <summary>{0} is the spray's name.</summary>
    public static readonly Phrase NoSpray = new("No {0} to spare in tagged storage.", "贴了标签的储物柜里没有多余的{0}。");

    /// <summary>The Last line after Disinfect the Pens. {0} is the pen.</summary>
    public static readonly Phrase Disinfected = new("{0} disinfected", "{0}已消毒");

    public static readonly Counted DeadIn = new(new("{0} dead animal.", "有 {0} 只死掉的动物。"), new("{0} dead animals.", "有 {0} 只死掉的动物。"));

    public static readonly Phrase NoDead = new("No dead animals.", "没有死掉的动物。");

    public static readonly Counted GrownReady = new(new("{0} grown animal to take out.", "有 {0} 只成年动物可以取出。"), new("{0} grown animals to take out.", "有 {0} 只成年动物可以取出。"));

    /// <summary>Young the game holds back because the pen had no room for them.</summary>
    public static readonly Counted YoungWaiting = new(new("{0} newborn has no room in the pen.", "有 {0} 只幼崽在养殖舍里放不下。"), new("{0} newborns have no room in the pen.", "有 {0} 只幼崽在养殖舍里放不下。"));

    public static readonly Phrase NoGrown = new("No grown animals to take out.", "没有可以取出的成年动物。");

    public static readonly Phrase FeedReady = new("The feed is ready.", "饲料磨好了。");

    public static readonly Phrase Grinding = new("It's grinding now.", "正在研磨。");

    /// <summary>Grind Animal Feed. {0} is the feed, {1} how many are in storage, {2} how many you want.</summary>
    public static readonly Phrase FeedLow = new("{0} in storage: {1}. You want {2}.", "储物柜里的{0}：{1}，你想要 {2}。");

    public static readonly Phrase FeedFine = new("{0} in storage: {1}.", "储物柜里的{0}：{1}。");

    public static readonly Phrase NoIngredients = new("Not all the ingredients for {0} are in storage tagged for food.", "贴了食物标签的储物柜里，{0}的原料不齐。");

    /// <summary>The same three when she grinds what the animals eat. {0} is the pen.</summary>
    public static readonly Phrase PenFeedLow = new("Feed for {0} in storage: {1}. You want {2}.", "储物柜里给{0}的饲料：{1}，你想要 {2}。");

    public static readonly Phrase PenFeedFine = new("There's enough feed in storage for every pen.", "储物柜里的饲料够每个养殖舍用。");

    public static readonly Phrase NoPenIngredients = new("Not all the ingredients for {0}'s feed are in storage tagged for food.", "贴了食物标签的储物柜里，{0}的饲料原料不齐。");

    public static readonly Phrase NoPower = new("The power is off.", "停电了。");

    /// <summary>FailWhy when the grinder has everything and still didn't start.</summary>
    public static readonly Phrase NotStarted = new("The grinder didn't start.", "研磨机没有启动。");

    /// <summary>The Last line after she starts the grinder. {0} is the feed.</summary>
    public static readonly Phrase Started = new("Grinding {0}", "正在研磨{0}");
}
