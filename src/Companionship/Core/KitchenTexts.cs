using ExiledToolkit.Kit;

namespace Companionship.Core;

/// <summary>
/// The words the Kitchen jobs put on screen. Dish, food, stove, storage and tag names come from the game's tables and
/// are filled in where a phrase has a {n}.
/// </summary>
public static class KitchenTexts
{
    // Cooking. In DishesLow {0} is how many dishes she keeps ready, {1} how many there are and {2} the Dishes tag's
    // name. {0} in NoDishStorage is the tag's name too.
    public static readonly Counted DishesLow = new(
        new("{1} of {0} dish is ready or cooking.", "已做好或正在做的菜：{1}/{0} 份。"),
        new("{1} of {0} dishes are ready or cooking.", "已做好或正在做的菜：{1}/{0} 份。"));
    public static readonly Phrase NoDishStorage = new("No storage is tagged {0}.", "没有贴着「{0}」标签的储物家具。");
    public static readonly Phrase NothingToCook = new("She can't make any dish she knows from the food in tagged storage.", "用有标签的储物家具里的食物，她会做的菜一道也做不了。");
    public static readonly Phrase NoStove = new("Every stove is busy.", "灶台都在用。");
    public static readonly Phrase NoHeat = new("The stove has no fuel or power.", "灶台没有燃料，也没有电。");
    public static readonly Phrase Cooks = new("She cooks {0} on {1}.", "她在{1}上做{0}。");
    public static readonly Phrase DishReady = new("{0} is ready on {1}.", "{1}上的{0}做好了。");
    public static readonly Phrase NotCooked = new("The stove didn't start.", "灶台没有开始烹饪。");

    // Hot pot
    public static readonly Phrase PotEmpty = new("The hot pot is empty.", "火锅空了。");
    public static readonly Phrase PotNoFood = new("Tagged food storage has no food for a hot pot.", "有标签的食物储物家具里没有能煮火锅的食材。");
    public static readonly Phrase PotNoPower = new("The hot pot has no power.", "火锅没有电。");
    public static readonly Phrase PotInUse = new("The hot pot has food in it.", "火锅里有食材。");
    public static readonly Phrase PotCooks = new("She fills {0} and starts cooking.", "她往{0}里放好食材，开始煮。");
    public static readonly Phrase PotNotStarted = new("The hot pot didn't start.", "火锅没有开始煮。");

    // Brewing. {0} in BarrelEmpty is the barrel's name.
    public static readonly Phrase BarrelEmpty = new("{0} is empty.", "{0}是空的。");
    public static readonly Phrase BarrelNoFood = new("Tagged food storage has nothing she can brew.", "有标签的食物储物家具里没有能酿造的东西。");
    public static readonly Counted BarrelBrewing = new(new("{0} hour left.", "还剩 {0} 小时。"), new("{0} hours left.", "还剩 {0} 小时。"));
    public static readonly Phrase BarrelDone = new("The brew is done.", "酿好了。");
    public static readonly Phrase NoBottleStorage = new("No storage is tagged for {0}.", "没有标签对应{0}的储物家具。");
    public static readonly Phrase BarrelStarts = new("She fills {0} and starts brewing.", "她往{0}里放好食材，开始酿造。");
    public static readonly Phrase BarrelBottles = new("She bottles what's in {0}.", "她把{0}里酿好的装瓶。");
    public static readonly Phrase BarrelInUse = new("There is already food in it.", "里面已经有食物了。");
    public static readonly Phrase BarrelNotStarted = new("The barrel didn't start.", "酿酒桶没有开始酿造。");
    public static readonly Phrase BarrelNotDone = new("The brew isn't done.", "还没酿好。");

    // Disinfect. {0} in NoSpray is the spray's name.
    public static readonly Phrase Moldy = new("{0} has mold.", "{0}长霉了。");
    public static readonly Phrase NoSpray = new("She needs {0}.", "她需要{0}。");
    public static readonly Phrase MoldyFoodOnly = new("{0} has moldy food. Turn on Clean moldy food too if you want her to clean it.", "{0}里有发霉的食物。想让她清理的话，打开「也清理发霉的食物」。");
    public static readonly Phrase Sprays = new("She sprays {0}.", "她给{0}消毒。");
    public static readonly Phrase NotSprayed = new("She couldn't spray it.", "她没能消毒。");

    // Why something went to a shopping bag
    public static readonly Phrase NoTaggedStorage = new("no storage is tagged for it", "没有对应标签的储物家具");
    public static readonly Phrase TaggedStorageFull = new("the storage tagged for it is full", "对应标签的储物家具满了");
}
