using ExiledToolkit.Kit;

namespace Companionship.Core;

/// <summary>The words the Housework jobs put on screen. Names of furniture, items, rooms and warmth words come from the game's tables.</summary>
public static class HouseTexts
{
    /// <summary>Organize Plastic Bags when something in the bags has a storage tagged for it. {0} is how many stacks.</summary>
    public static readonly Counted BagsToPutAway = new(
        new("{0} thing in the bags has a storage.", "袋子里有 {0} 样东西有地方放。"),
        new("{0} things in the bags have a storage.", "袋子里有 {0} 样东西有地方放。"));

    /// <summary>Organize Plastic Bags set to Every evening, before the evening.</summary>

    /// <summary>Organize Plastic Bags when nothing in the bags has a storage tagged for it.</summary>
    public static readonly Phrase BagsNoStorage = new("Nothing in the bags has a storage tagged for it.", "袋子里的东西都没有贴了标签的储物柜。");

    /// <summary>Light the Stove when the room is colder than picked. {0} is the room's warmth word, {1} the room.</summary>
    public static readonly Phrase RoomCold = new("{1} is {0}.", "{1}现在是「{0}」。");

    /// <summary>Light the Stove when the room is warm enough. {0} is the room's warmth word, {1} the room.</summary>
    public static readonly Phrase RoomFine = new("{1} is {0}. Warm enough.", "{1}现在是「{0}」，够暖和。");

    public static readonly Phrase StoveBurning = new("The stove is already burning.", "暖炉已经在烧了。");

    /// <summary>Light the Stove or Fuel the Generators with nothing to burn. {0} is the tag's name.</summary>
    public static readonly Phrase NoFuel = new("No fuel in storage tagged {0}.", "贴了「{0}」标签的储物柜里没有燃料。");

    /// <summary>Fuel the Generators when one runs out soon. {0} is the hours it has left, such as 1.5.</summary>
    public static readonly Counted FuelLow = new(new("Only {0} hour of fuel left.", "燃料只够 {0} 小时。"), new("Only {0} hours of fuel left.", "燃料只够 {0} 小时。"));

    /// <summary>Fuel the Generators with a full tray or plenty left. {0} is the hours it has left, such as 1.5.</summary>
    public static readonly Counted FuelFine = new(new("{0} hour of fuel left.", "燃料还够 {0} 小时。"), new("{0} hours of fuel left.", "燃料还够 {0} 小时。"));

    public static readonly Phrase TrayFull = new("The fuel tray is full.", "燃料槽满了。");

    /// <summary>Manual Power Generation when the batteries are low. {0} is how full they are.</summary>
    public static readonly Phrase PowerLow = new("The batteries are at {0}%.", "电池电量 {0}%。");

    /// <summary>Manual Power Generation above the line. {0} is how full, {1} the line.</summary>
    public static readonly Phrase PowerFine = new("The batteries are at {0}%. She charges them below {1}%.", "电池电量 {0}%，低于 {1}% 时她才发电。");

    public static readonly Phrase NoBattery = new("There's no battery to charge.", "没有可以充电的电池。");

    /// <summary>Feed the Rat Cages when a cage runs low. {0} is the days its food lasts, such as 1.5.</summary>
    public static readonly Counted CageLow = new(new("Food for only {0} day.", "食物只够 {0} 天。"), new("Food for only {0} days.", "食物只够 {0} 天。"));

    /// <summary>Feed the Rat Cages when a cage has enough. {0} is the days its food lasts, such as 1.5.</summary>
    public static readonly Counted CageFine = new(new("Food for {0} day.", "食物还够 {0} 天。"), new("Food for {0} days.", "食物还够 {0} 天。"));

    public static readonly Phrase CageEmpty = new("There are no live rats in it.", "笼子里没有活老鼠。");

    /// <summary>Feed the Rat Cages with a cage to fill and no rat food tagged for it.</summary>
    public static readonly Phrase NoRatFood = new("No rat food in storage tagged for food.", "贴了食物标签的储物柜里没有老鼠能吃的。");

    /// <summary>Feed the Rat Cages when it can add rats to a cage. {0} is how many it holds, {1} how many it has.</summary>
    public static readonly Counted CageHasRoom = new(
        new("{1} of {0} rat. She adds more from storage.", "老鼠 {1}/{0} 只，她会从储物柜里补。"),
        new("{1} of {0} rats. She adds more from storage.", "老鼠 {1}/{0} 只，她会从储物柜里补。"));

    /// <summary>Unload the Drones when a drone is back with cargo.</summary>
    public static readonly Phrase DroneBack = new("A drone is back.", "无人机回来了。");

    /// <summary>Unload the Drones when the hub's bay has things in it.</summary>
    public static readonly Phrase BayFull = new("There are things in the drone bay.", "无人机货舱里有东西。");

    /// <summary>Unload the Drones set to Every evening, before the evening.</summary>

    public static readonly Phrase NothingToUnload = new("Nothing to unload.", "没有东西要取。");

    /// <summary>FailWhy when the tray or cage took nothing she brought.</summary>
    public static readonly Phrase TookNothing = new("It wouldn't take anything she had.", "她带的东西都放不进去。");

    /// <summary>FailWhy when the stove has fuel but the game didn't turn it on.</summary>
    public static readonly Phrase StoveNotLit = new("The stove has fuel, but it didn't light.", "炉子里有燃料，但是没点着。");

    /// <summary>FailWhy when nothing could be moved because no storage is tagged for it.</summary>
    public static readonly Phrase NoTaggedStorage = new("No storage is tagged for it.", "没有贴了对应标签的储物柜。");

    /// <summary>FailWhy when every storage tagged for it is full.</summary>
    public static readonly Phrase TaggedStorageFull = new("Its tagged storage is full.", "对应标签的储物柜满了。");

    /// <summary>Why the stove isn't burning, or null when there is no fuel at all.</summary>
    public static Phrase? WhyNotLit(bool stoveHasFuel, bool hadFuelToAdd)
    {
        if (stoveHasFuel) return StoveNotLit;

        return hadFuelToAdd ? TookNothing : null;
    }

    /// <summary>The Last line after Light the Stove. {0} is the stove's name.</summary>
    public static readonly Phrase StoveLit = new("{0} lit", "{0}已点着");

    /// <summary>The Last line after fuel went in. {0} is the furniture, {1} and {2} the hours before and after.</summary>
    public static readonly Phrase Fuelled = new("{0} {1}h to {2}h", "{0} {1} 小时到 {2} 小时");

    /// <summary>The Last line after Manual Power Generation. {0} and {1} are the percent before and after.</summary>
    public static readonly Phrase Charged = new("Power {0}% to {1}%", "电量 {0}% 到 {1}%");

    /// <summary>The Last line after Feed the Rat Cages. {0} is the cage, {1} and {2} the days of food before and after.</summary>
    public static readonly Phrase Fed = new("{0} {1} to {2} days of food", "{0} 食物 {1} 天到 {2} 天");
}
