using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ExiledToolkit;
using ExiledToolkit.Kit;

namespace Companionship.Core;

/// <summary>
/// The cfg description of every setting, in English and Simplified Chinese. Bound as "English\nChinese", the way every
/// mod's descriptions are, and CONFIG.md is written from these.
/// </summary>
public static class SettingText
{
    private static readonly Dictionary<string, Phrase> _texts = Build();

    /// <summary>The description of a setting, or null for one that has none (a test keeps that from shipping).</summary>
    public static Phrase? Of(Setting setting) => _texts.TryGetValue(setting.Name, out var text) ? text : null;

    /// <summary>English, a line break, then Chinese: what the cfg file and Mod Manager show.</summary>
    public static string Description(Setting setting) => Of(setting) is { } text ? text.En + "\n" + text.Zh : setting.Name;

    private static Dictionary<string, Phrase> Build()
    {
        var texts = new Dictionary<string, Phrase>();

        void Add(Setting setting, string en, string zh) => texts.Add(setting.Name, new Phrase(en, zh));

        // Her
        Add(Settings.MoveInWhen,
            "When she moves in. AfterNeighborQuest: once you've helped your neighbor get back on their feet (day 35 or later), a popup asks if they can move in. If you say yes, their storyline ends in that run. If you say no, they still move in after the ending, as with AfterEnding. AfterEnding: she moves in when you pick casual play after the Girl Next Door or Companionship ending, and later runs don't get her. FromStart: she moves in on day 1 of every new run, as your character's neighbor.",
            "她什么时候搬进来。AfterNeighborQuest：帮邻居重新站稳脚跟后（第 35 天或更晚），会弹出窗口问你要不要让对方搬进来。同意的话，这一局的邻居故事线就此结束。不同意的话，会像 AfterEnding 那样在结局后搬进来。AfterEnding：在邻居女孩或陪伴结局后选择休闲模式时搬进来，之后的新周目不会有她。FromStart：每个新周目的第 1 天就搬进来，作为你角色的邻居。");
        Add(Settings.Model,
            "Which model she uses. Auto: the partner from the ending she moved in after, or your character's neighbor when she moves in before that. GirlNextDoor and WageSlave are made for people who live at home. Student, WarehouseManager and Veteran are the player models. Town1 to Town12 are people you meet outside, and they might be missing some animations at home.",
            "她用哪个模型。Auto：她搬进来时那个结局里的伴侣；如果在那之前就搬进来，就是你角色的邻居。GirlNextDoor 和 WageSlave 是给住在家里的人物做的模型。Student、WarehouseManager 和 Veteran 是玩家角色的模型。Town1 到 Town12 是在外面遇到的人，在家里可能缺少一些动作。");

        // Eating and sleep
        Add(Settings.EatBelow,
            "She eats when her Satiety drops below this number.",
            "她的饱腹低于这个数值时去吃东西。");
        Add(Settings.EatOrder,
            "Which food she eats first. CheapestFirst: the food with the lowest trade value. SpoilsSoonestFirst: the food that will spoil first. MostFillingFirst: the food that gives the most Satiety.",
            "她先吃哪种食物。CheapestFirst：交易价值最低的。SpoilsSoonestFirst：最快腐败的。MostFillingFirst：饱腹最多的。");
        Add(Settings.EatTags,
            "The storage tags she may take food from, as tag ids split by commas. She only eats food from storage with one of these tags. 1020 is Ready-to-Eat, 1027 is Snacks and 1002 is Dishes. She eats a cooked dish before anything else.",
            "她可以从哪些储物标签里拿食物，填标签编号，用逗号隔开。她只吃贴着这些标签的储物家具里的食物。1020 是「即食」，1027 是「零食」，1002 是「菜品」。她会先吃做好的菜，再吃别的。");
        Add(Settings.EatNever,
            "Foods she never eats, even when they are in storage she may eat from.",
            "她绝不吃的食物，就算放在她可以拿食物的储物家具里也不吃。");
        Add(Settings.EatLeaveDishes,
            "How many dishes she leaves for you. She won't eat a dish from storage when it would leave fewer than this.",
            "给你留几份菜。如果吃掉一份会让储物里的菜少于这个数，她就不吃。");
        Add(Settings.EatHotPot,
            "When true, she eats from the hot pot first when it has food in it.",
            "设为 true 时，火锅里有吃的，她会先吃火锅。");
        Add(Settings.EatCookForHerself,
            "When true, she cooks something for herself when there is nothing she may eat. When false, she waits until there is.",
            "设为 true 时，没有她能吃的东西时，她会给自己做点吃的。设为 false 时，她会等到有吃的再吃。");
        Add(Settings.SleepShareBed,
            "When true, she sleeps on the other side of the double bed you use. With no double bed, she sleeps in any free bed, or wherever she can.",
            "设为 true 时，她睡在你用的双人床的另一边。没有双人床时，她会睡任何空着的床，实在没有就找地方睡。");
        Add(Settings.SleepNapBelow,
            "She takes a nap when her Stamina drops below this number.",
            "她的精力低于这个数值时去小睡一会儿。");

        // Pastimes
        Add(Settings.PastimesOn,
            "When true, she finds something to do when no meal, sleep or chore is due, instead of standing still.",
            "设为 true 时，没有饭要吃、没有觉要睡、也没有活要干时，她会找点事做，不会一直站着不动。");
        Add(Settings.PastimeChance,
            "How often she walks somewhere to do something when she's free, in percent. The rest of the time she stretches, dances or sits on the floor right where she is, if those are on.",
            "她闲下来时走到别处找事做的几率，按百分比算。其余时候，她会在原地伸懒腰、跳舞或坐在地上（前提是这些选项开着）。");
        Add(Settings.PastimeWalk,
            "When true, she walks around the house. She keeps away from doors, beds and stairs.",
            "设为 true 时，她会在屋里走走。她不会停在门、床和楼梯旁边。");
        Add(Settings.PastimeRest,
            "When true, she takes a short nap on a free sofa or lounge chair. She never takes one you are using, and gets up when you want it.",
            "设为 true 时，她会在空着的沙发或躺椅上小睡一会儿。她不会占你在用的，你要用时她会起来让给你。");
        Add(Settings.PastimeWindow,
            "When true, she goes and looks out a window.",
            "设为 true 时，她会走到窗边往外看看。");
        Add(Settings.PastimeRead,
            "When true, she reads a book at a bookshelf. It gives her nothing and doesn't use up your reads for the day. She steps aside when you want the shelf.",
            "设为 true 时，她会到书架前看会儿书。她不会因此得到任何东西，也不占你每天看书的次数。你要用书架时她会让开。");
        Add(Settings.PastimeSit,
            "When true, she sits on a free sofa, chair or stool on her floor. She never takes one you are using, and gets up when you want it.",
            "设为 true 时，她会坐到同一层空着的沙发、椅子或凳子上。她不会占你在用的，你要用时她会起来让给你。");
        Add(Settings.PastimePlants,
            "When true, she waters or picks at a plant or planter. It's only for show: your crops don't get watered or harvested.",
            "设为 true 时，她会给花草或种植箱浇浇水、摘一摘。这只是做做样子，不会真的给你的作物浇水或收获。");
        Add(Settings.PastimeArt,
            "When true, she looks at a picture or a drawing board.",
            "设为 true 时，她会去看看画或画板。");
        Add(Settings.PastimeTidy,
            "When true, she cleans around cabinets, shelves, sinks and baths. It's only for show: nothing is moved or cleaned.",
            "设为 true 时，她会在柜子、架子、水槽和浴缸旁边打扫。这只是做做样子，不会移动或清洁任何东西。");
        Add(Settings.PastimeStretch,
            "When true, she stretches, or does yoga when there's a free yoga mat.",
            "设为 true 时，她会伸伸懒腰。有空着的瑜伽垫时，她也会做瑜伽。");
        Add(Settings.PastimeDance,
            "When true, she dances for a bit.",
            "设为 true 时，她会跳一会儿舞。");
        Add(Settings.PastimeSitOnFloor,
            "When true, she sits down on the floor for a while.",
            "设为 true 时，她会在地上坐一会儿。");

        // Where things go, toasts, the panel
        Add(Settings.StorageNoRoom,
            "What happens to something she makes or picks when no storage tagged for it has room. She only puts things in storage tagged for them. ShoppingBag: it goes in a shopping bag by the front door. WaitForRoom: she leaves that job until a tagged storage has room.",
            "当贴着对应标签的储物家具都放不下她做出或收获的东西时怎么办。她只把东西放进贴着对应标签的储物家具。ShoppingBag：放进门口的购物袋。WaitForRoom：这项工作先放着，等有对应标签的储物家具有空位再做。");
        Add(Settings.ToastBag,
            "When true, a toast tells you when something she made or picked goes in a shopping bag, and why.",
            "设为 true 时，她做出或收获的东西放进购物袋时会弹出提示，并说明原因。");
        Add(Settings.ToastNeedsYou,
            "When true, a toast tells you when she needs something from you, once for each thing.",
            "设为 true 时，她需要你帮忙时会弹出提示，每件事只提示一次。");
        Add(Settings.ToastJobDone,
            "When true, a toast tells you each time she finishes a job.",
            "设为 true 时，她每做完一项工作都会弹出提示。");
        Add(Settings.PanelHotkey,
            "Key that opens and closes the Companionship panel. Unbound by default: the heart button in the HUD's tool column opens it. Set a key here to open it from the keyboard too. The key does nothing while you type.",
            "打开和关闭陪伴面板的按键。默认不绑定：HUD 工具栏中的爱心按钮可以打开面板。在这里设置按键后，也可以用键盘打开。打字时按键不起作用。");
        Add(Settings.PanelShowButton,
            "When true, the heart button that opens the panel is in the HUD's tool column. Turn it off and set a hotkey to open the panel with a key only.",
            "设为 true 时，HUD 工具栏中有打开面板的爱心按钮。关掉它并设置按键，就只用按键打开面板。");
        Add(Settings.PanelShowBadge,
            "When true, the heart button shows a count when she needs something from you.",
            "设为 true 时，她需要你帮忙时，爱心按钮上会显示数量。");

        AddTab(Add, Chores.Farm, "种田");

        // Farm
        Add(Settings.WaterEnabled,
            "When true, she waters every planter that hasn't been watered today. The game allows one watering a day for each planter.",
            "设为 true 时，她会给今天还没浇水的种植盆浇水。游戏里每个种植盆每天只能浇一次水。");
        Add(Settings.WeedsEnabled,
            "When true, she pulls the weeds out of a planter.",
            "设为 true 时，她会给种植盆除草。");
        Add(Settings.PestsEnabled,
            "When true, she gets rid of the pests on a plant.",
            "设为 true 时，她会给作物除虫。");
        Add(Settings.HarvestEnabled,
            "When true, she picks ripe crops. What she picks goes to storage tagged for it.",
            "设为 true 时，她会收获成熟的作物。收获的东西放进贴着对应标签的储物家具。");
        Add(Settings.PlantEnabled,
            "When true, she plants a seed in an empty planter. She takes seeds from storage tagged for them.",
            "设为 true 时，她会在空的种植盆里种下种子。种子从贴着对应标签的储物家具里拿。");
        Add(Settings.PlantWhat,
            "What she plants. SameCropAgain: the crop the planter had last. FromMyList: the first seed from Plant.List that she has.",
            "她种什么。SameCropAgain：种植盆上次种的作物。FromMyList：从 Plant.List 里按顺序种她有的第一种种子。");
        Add(Settings.PlantList,
            "The seeds she plants when Plant.What is FromMyList, in order.",
            "Plant.What 设为 FromMyList 时她种的种子，按顺序来。");
        Add(Settings.PlantKeepAtLeast,
            "She doesn't plant a seed when it would leave fewer than this many of it in storage.",
            "如果种下会让储物里的这种种子少于这个数，她就不种。");
        Add(Settings.FertilizeEnabled,
            "When true, she puts fertilizer on a planter. She takes fertilizer from storage tagged for it.",
            "设为 true 时，她会给种植盆追肥。肥料从贴着对应标签的储物家具里拿。");
        Add(Settings.FertilizeWhich,
            "Which fertilizer she uses. CheapestFirst: the one with the lowest trade value. BestFirst: the best one she has.",
            "她用哪种肥料。CheapestFirst：交易价值最低的。BestFirst：她有的最好的。");
        Add(Settings.FertilizeKeepAtLeast,
            "She doesn't use a fertilizer when it would leave fewer than this many of it in storage.",
            "如果用掉会让储物里的这种肥料少于这个数，她就不用。");
        Add(Settings.TillEnabled,
            "When true, she resets a planter's soil. Off by default because it can't be undone.",
            "设为 true 时，她会给种植盆翻土重置。默认关闭，因为翻土后不能撤销。");
        Add(Settings.TillWhich,
            "Which planters she resets. OnlyEmptyOnes: planters with nothing growing. OnlyOnesIPick: only the planters you pick in her panel.",
            "她给哪些种植盆翻土。OnlyEmptyOnes：没有种东西的种植盆。OnlyOnesIPick：只翻你在她的面板上选的种植盆。");
        Add(Settings.CompostEnabled,
            "When true, she fills the Compost Bin and takes out the fertilizer. The fertilizer goes to storage tagged for it.",
            "设为 true 时，她会往堆肥箱里放东西，再把肥料取出来。肥料放进贴着对应标签的储物家具。");
        Add(Settings.CompostUseSpoiled,
            "When true, she puts spoiled food in the Compost Bin.",
            "设为 true 时，她会把已腐败的食物放进堆肥箱。");
        Add(Settings.CompostUseFresh,
            "When true, she puts fresh produce in the Compost Bin too.",
            "设为 true 时，她也会把新鲜的农作物放进堆肥箱。");

        AddTab(Add, Chores.Animals, "动物");

        // Animals
        Add(Settings.CleanPensEnabled,
            "When true, she cleans the manure out of the animal pens and empties the Manure Trough. Each pile of manure becomes one Basic Fertilizer in storage tagged for it. Off by default.",
            "设为 true 时，她会清理养殖舍里的粪肥，并清空集粪槽。每份粪肥变成一份基础肥料，放进贴着对应标签的储物家具。默认关闭。");
        Add(Settings.CleanPensWhen,
            "When she cleans a pen. AnyDung: as soon as there is any manure. SlightlyDirty: when the pen's panel says Slightly Dirty. VeryDirty: when it says Very Dirty.",
            "她什么时候清理养殖舍。AnyDung：有粪肥就清。SlightlyDirty：养殖面板显示「偏脏」时。VeryDirty：显示「很脏」时。");
        Add(Settings.CleanPensTroughAt,
            "She also empties a pen's Manure Trough when it is this percent full.",
            "集粪槽满到这个百分比时，她也会去清空。");
        Add(Settings.FeedPensEnabled,
            "When true, she puts food in the Feeding Trough of the animal pens. She takes it from tagged storage and never uses spoiled food, polluted food or dishes. Off by default because it uses up food.",
            "设为 true 时，她会给养殖舍的食槽添食物。食物从贴着标签的储物家具里拿，不会用腐败的、被污染的食物和菜品。默认关闭，因为会用掉食物。");
        Add(Settings.FeedPensDays,
            "She adds food when a pen has food for fewer days than this.",
            "养殖舍里的食物不够这么多天时，她去添食物。");
        Add(Settings.FeedPensFood,
            "Which food she gives the animals. SpoilsSoonestFirst: the food that will spoil first. CheapestFirst: the food with the lowest trade value.",
            "她给动物喂哪种食物。SpoilsSoonestFirst：最快腐败的。CheapestFirst：交易价值最低的。");
        Add(Settings.FeedPensFeedOnly,
            "When true, she only gives the animals feed made in the Feed Grinder, never other food.",
            "设为 true 时，她只喂饲料研磨机磨出来的饲料，不喂别的食物。");
        Add(Settings.EggsEnabled,
            "When true, she collects the eggs from the animal pens and puts them in tagged storage. Off by default because eggs you want to hatch would be taken too.",
            "设为 true 时，她会把养殖舍里的蛋收进贴着标签的储物家具。默认关闭，因为想孵化的蛋也会被收走。");
        Add(Settings.EggsDown,
            "When true, she collects down from the pens too.",
            "设为 true 时，她也会收养殖舍里的羽绒。");
        Add(Settings.EggsLeave,
            "How many eggs she leaves in each pen, so they can hatch.",
            "她在每个养殖舍里留几个蛋，好让它们孵化。");
        Add(Settings.TreatEnabled,
            "When true, she gives sick animals medicine from tagged storage. Off by default because it uses up medicine.",
            "设为 true 时，她会用贴着标签的储物家具里的药给生病的动物治病。默认关闭，因为会用掉药品。");
        Add(Settings.TreatWhich,
            "Which sickness she treats. AllSickness: Cold, Diarrhea and Plague. PlagueOnly: only Plague.",
            "她治哪些病。AllSickness：感冒、腹泻和瘟病。PlagueOnly：只治瘟病。");
        Add(Settings.DisinfectPensEnabled,
            "When true, she disinfects the animal pens with Disinfectant Spray. One use lasts 3 days. Off by default because it uses up disinfectant.",
            "设为 true 时，她会用消毒喷雾给养殖舍消毒。用一次保持 3 天。默认关闭，因为会用掉消毒剂。");
        Add(Settings.DisinfectPensWhen,
            "When she disinfects a pen. DirtyOrSick: when the pen is dirty or an animal in it is sick. Always: every time the last spray wears off.",
            "她什么时候给养殖舍消毒。DirtyOrSick：养殖舍脏了，或里面有动物生病时。Always：上次的消毒效果一过就再消毒。");
        Add(Settings.DisinfectPensKeep,
            "She doesn't spray a pen when storage has this many cans of Disinfectant Spray or fewer.",
            "储物里的消毒喷雾只剩这么多瓶或更少时，她不会给养殖舍消毒。");
        Add(Settings.RemoveDeadEnabled,
            "When true, she takes dead animals out of the pens and puts them in storage tagged for them. Off by default.",
            "设为 true 时，她会把死掉的动物从养殖舍里取出来，放进贴着对应标签的储物家具。默认关闭。");
        Add(Settings.GrownEnabled,
            "When true, she takes grown animals out of the pens alive and puts them in storage tagged for them. She never takes a sick animal or one you marked Keep. Off by default because it takes animals out of your pens.",
            "设为 true 时，她会把成年动物活着从养殖舍里取出来，放进贴着对应标签的储物家具。她不会取生病的和你标了「留种」的动物。默认关闭，因为会把动物从养殖舍里取走。");
        Add(Settings.GrownLeave,
            "How many grown animals of each kind she leaves in a pen. Animals you marked Keep count too.",
            "她在每个养殖舍里每种成年动物留几只。标了「留种」的也算在内。");
        Add(Settings.GrownNewborns,
            "When true, she also takes out newborns the pen has no room for. They don't live long in storage, so put them in another pen soon.",
            "设为 true 时，养殖舍放不下的幼崽她也会取出来。幼崽在储物里活不久，要尽快放进别的养殖舍。");
        Add(Settings.GrindEnabled,
            "When true, she grinds animal feed in the Feed Grinder and puts it in tagged storage. The ingredients come from storage tagged for food. Off by default because it uses up food.",
            "设为 true 时，她会用饲料研磨机磨饲料，放进贴着标签的储物家具。原料从贴着食物标签的储物家具里拿。默认关闭，因为会用掉食物。");
        Add(Settings.GrindFeed,
            "Which feed she makes in the Feed Grinder: MyAnimals (what the animals in your pens eat), PoultryFeed (Poultry Feed), CrackedSeedMix (Cracked Seed Mix), QuailFeed (Quail Feed), RabbitGrassCake (Rabbit Grass Cake), RodentChowCake (Rodent Chow Cake), OmnivoreBaitBall (Omnivore Bait Ball), FruityBait (Fruity Bait), FishFeed (Fish Feed).",
            "她用饲料研磨机做哪种饲料：MyAnimals（养殖舍里的动物吃的饲料）、PoultryFeed（禽粮）、CrackedSeedMix（碎籽鸟食）、QuailFeed（鹑粮）、RabbitGrassCake（兔草饼）、RodentChowCake（鼠粮饼）、OmnivoreBaitBall（杂食饵团）、FruityBait（果香饵）、FishFeed（鱼饲料）。");
        Add(Settings.GrindKeepReady,
            "She grinds more when tagged storage has less feed than this. With MyAnimals, she counts the feed for each pen.",
            "贴着标签的储物家具里，饲料少于这个数时，她就再磨。选 MyAnimals 时，每个养殖舍的饲料分开算。");
        Add(Settings.GrindIngredients,
            "The most ingredients she puts in the Feed Grinder at a time. With more ingredients the feed is more filling, but it takes longer to grind.",
            "她一次最多往饲料研磨机里放几份原料。原料越多，饲料越顶饱，研磨也越久。");

        AddTab(Add, Chores.Repairs, "维修");

        // Repairs
        Add(Settings.FixDoorEnabled,
            "When true, she fixes doors, using her Stamina.",
            "设为 true 时，她会消耗精力修补房门。");
        Add(Settings.FixDoorBelow,
            "She fixes a door when its durability drops below this percent.",
            "房门耐久低于这个百分比时，她去修补。");
        Add(Settings.RepairWindowEnabled,
            "When true, she repairs windows. It costs her Stamina.",
            "设为 true 时，她会修复窗户。会消耗她的精力。");
        Add(Settings.RepairWindowBelow,
            "She repairs a window when its durability drops below this percent.",
            "窗户耐久低于这个百分比时，她去修复。");
        Add(Settings.RepairEnabled,
            "When true, she repairs traps and barriers, like the Electric Trap, Mechanical Chainsaw, Sandbags and Spike Barrier. The game takes the materials from your home, the same as when you repair it.",
            "设为 true 时，她会修理陷阱和路障，比如电击陷阱、机械电锯、沙袋和尖刺路障。游戏会从家里拿材料，和你自己修的时候一样。");
        Add(Settings.RepairBelow,
            "She repairs a trap or barrier when its durability drops below this percent.",
            "陷阱或路障耐久低于这个百分比时，她去修理。");
        Add(Settings.AdvancedRepairEnabled,
            "When true, she uses Advanced Repair on badly damaged doors and windows. It uses a Door Repair Kit or a Window Repair Kit from your home.",
            "设为 true 时，她会对损坏严重的门窗进行高级修理。会用掉家里的门板修补材料或窗户修补材料。");
        Add(Settings.AdvancedRepairBelow,
            "She uses Advanced Repair when the durability drops below this percent.",
            "耐久低于这个百分比时，她进行高级修理。");
        Add(Settings.AdvancedRepairKeepAtLeast,
            "She doesn't use Advanced Repair when it would leave your home with fewer than this many of that repair kit.",
            "如果修理会让家里的这种修补材料少于这个数，她就不进行高级修理。");
        Add(Settings.RepairFixturesEnabled,
            "When true, she fixes the workbench, the stairs and the entrance, once each, when she has what each fix needs.",
            "设为 true 时，她会修好工作台、楼梯和入口，每样修一次，前提是她有修理需要的东西。");
        Add(Settings.ReinforceDoorEnabled,
            "When true, she reinforces doors, using 1 Scrap Metal for +50 max durability on a door. Off by default because it uses up Scrap Metal.",
            "设为 true 时，她会加固房门，每次用 1 块铁皮让房门最大耐久 +50。默认关闭，因为会用掉铁皮。");
        Add(Settings.ReinforceDoorKeepAtLeast,
            "She doesn't reinforce a door when it would leave your home with fewer than this much Scrap Metal.",
            "如果加固会让家里的铁皮少于这个数，她就不加固房门。");
        Add(Settings.ReinforceWindowEnabled,
            "When true, she reinforces windows, using 1 Broken Glass for +50 max durability on a window. Off by default because it uses up Broken Glass.",
            "设为 true 时，她会加固窗户，每次用 1 块碎玻璃让窗户最大耐久 +50。默认关闭，因为会用掉碎玻璃。");
        Add(Settings.ReinforceWindowKeepAtLeast,
            "She doesn't reinforce a window when it would leave your home with fewer than this much Broken Glass.",
            "如果加固会让家里的碎玻璃少于这个数，她就不加固窗户。");

        AddTab(Add, Chores.Housework, "家务");

        // Housework
        Add(Settings.BagsEnabled,
            "When true, she puts what's in the shopping bags by the front door into storage. She only uses storage tagged for each item, so anything with no tagged storage stays in the bag.",
            "设为 true 时，她会把门口购物袋里的东西收进储物。她只用贴着对应标签的储物家具，没有对应标签的东西会留在袋子里。");
        Add(Settings.MagazinesEnabled,
            "When true, she tidies the Pile of Books. The game allows it once a day.",
            "设为 true 时，她会整理书堆。游戏里每天只能整理一次。");
        Add(Settings.StoveEnabled,
            "When true, she lights the Heating Stove when the room gets cold.",
            "设为 true 时，房间冷了她会点燃暖炉。");
        Add(Settings.StoveKeepAtLeast,
            "She lights the stove when the room is colder than this. These are the words the game shows for a room, from cold to warm: SlightChill, Warm, Comfortable.",
            "房间比这个更冷时，她去生火。这是游戏显示的房间冷暖，从冷到暖：SlightChill 是「微寒」，Warm 是「温暖」，Comfortable 是「舒适」。");
        Add(Settings.GeneratorsEnabled,
            "When true, she adds fuel to each generator that's running low. She only takes fuel from storage tagged Fuel, so books and notes never get burned. Off by default because fuel in a generator burns whenever it runs.",
            "设为 true 时，她会给快没油的发电机加燃料。她只从贴着「燃料」标签的储物家具里拿燃料，所以书和笔记不会被烧掉。默认关闭，因为发电机运转时会一直烧燃料。");
        Add(Settings.GeneratorsHoursLeft,
            "She adds fuel when a generator has less than this many hours left.",
            "发电机剩余时间少于这么多小时时，她去加燃料。");
        Add(Settings.GeneratorsWhich,
            "Which fuel she uses. CheapestFirst: the one with the lowest trade value. MostHeatFirst: the one that burns longest.",
            "她用哪种燃料。CheapestFirst：交易价值最低的。MostHeatFirst：烧得最久的。");
        Add(Settings.ManualPowerEnabled,
            "When true, she makes power on the manual generator. Off by default because it costs her Stamina and Satiety.",
            "设为 true 时，她会手动发电。默认关闭，因为会消耗她的精力和饱腹。");
        Add(Settings.ManualPowerBelow,
            "She only makes power by hand when the stored power is below this percent.",
            "储存的电量低于这个百分比时，她才手动发电。");
        Add(Settings.RatCagesEnabled,
            "When true, she keeps food in every rat cage so the rats keep making power. Off by default because it uses up food.",
            "设为 true 时，她会给每个老鼠笼添食物，让老鼠一直发电。默认关闭，因为会用掉食物。");
        Add(Settings.RatCagesDays,
            "She adds food when a cage has food for fewer days of power than this. The cage panel shows the days.",
            "老鼠笼里的食物够发电的天数少于这个数时，她去添食物。老鼠笼面板上能看到天数。");
        Add(Settings.RatCagesFood,
            "Which food she puts in the cages. SpoilsSoonestFirst: the food that will spoil first. CheapestFirst: the food with the lowest trade value.",
            "她往老鼠笼里放哪种食物。SpoilsSoonestFirst：最快腐败的。CheapestFirst：交易价值最低的。");
        Add(Settings.RatCagesAddRats,
            "When true, she puts live rats in a cage's empty spots.",
            "设为 true 时，她会把活老鼠放进老鼠笼的空位。");
        Add(Settings.DronesEnabled,
            "When true, she empties the Drone Control Hub's cargo bay into tagged storage. A drone back from a trip only unloads into the bay when its load fits, and it can't trade again until it has.",
            "设为 true 时，她会把无人机中控台货仓里的东西放进对应标签的储物家具。无人机回来后，货仓放得下才会卸货，卸货前不能再去交易。");

        AddTab(Add, Chores.Kitchen, "厨房");

        // Kitchen
        Add(Settings.CookingEnabled,
            "When true, she cooks on a stove whenever storage tagged Dishes has fewer dishes than you set. She takes the ingredients from tagged food storage, and the dish goes to storage tagged Dishes.",
            "设为 true 时，贴着「菜品」标签的储物家具里的菜少于你设的数量，她就去灶台做饭。食材从对应标签的储物家具里拿，做好的菜放进贴着「菜品」标签的储物家具。");
        Add(Settings.CookingKeepReady,
            "How many dishes she keeps ready in storage tagged Dishes.",
            "她在贴着「菜品」标签的储物家具里备好几份菜。");
        Add(Settings.CookingBestFor,
            "Which dish she cooks: the best one she can make for this stat. Satiety, Stamina, Morale or Life.",
            "她做哪道菜：她能做的对这项属性最好的菜。Satiety 是饱腹，Stamina 是精力，Morale 是心态，Life 是生命。");
        Add(Settings.CookingSpoilsSoonestFirst,
            "When true, she uses the ingredients that will spoil soonest first.",
            "设为 true 时，她先用最快腐败的食材。");
        Add(Settings.HotPotEnabled,
            "When true, she cooks a hot pot in the Electric Hot Pot. You both eat from it, a serving at a time, until it's empty. Off by default because it uses a lot of ingredients.",
            "设为 true 时，她会用电火锅煮火锅。你们俩一次吃一份，直到吃完。默认关闭，因为会用掉很多食材。");
        Add(Settings.BrewingEnabled,
            "When true, she starts a brew in the Brewing Barrel. Off by default because it uses up ingredients for days.",
            "设为 true 时，她会用酿酒桶酿造。默认关闭，因为会占用食材好几天。");
        Add(Settings.BrewingBottleWhenDone,
            "When true, she bottles a brew as soon as it's done. What she bottles goes to storage tagged for it.",
            "设为 true 时，酿好后她马上装瓶。装好的放进贴着对应标签的储物家具。");
        Add(Settings.DisinfectEnabled,
            "When true, during the mold crisis she moves clean food off moldy spots and sprays the spots with Disinfectant Spray. Off by default because it uses up Disinfectant Spray.",
            "设为 true 时，霉菌危机期间她会把干净的食物从长霉的格子移开，再用消毒喷雾消毒。默认关闭，因为会用掉消毒喷雾。");
        Add(Settings.DisinfectCleanFood,
            "When true, she cleans the moldy food too and moves it to storage with no mold.",
            "设为 true 时，她也会清理发霉的食物，再把它放进没有霉菌的储物家具。");

        AddTab(Add, Chores.Workshop, "工坊");

        // Workshop
        Add(Settings.CraftEnabled,
            "When true, she crafts at the Workbench or Tool Bench to keep things in stock. She takes the materials from storage tagged for them, and each thing she makes goes to storage tagged for it.",
            "设为 true 时，她会在工作台或工具台制作东西，保持库存。材料从贴着对应标签的储物家具里拿，做好的东西放进贴着对应标签的储物家具。");
        Add(Settings.CraftKeepInStock,
            "What she keeps in stock and how many of each. She crafts one when storage has fewer than that.",
            "她要保持库存的东西和每样的数量。储物里少于这个数时，她就做一个。");

        // Last
        Add(Settings.UninstallPrep,
            "Turn this on at home before you remove Companionship. She leaves the house and is taken out of the loaded save. Then save the game, quit to the menu, and delete Companionship.dll from BepInEx/plugins.",
            "移除陪伴模组之前，请在家时打开此项。她会离开家，并从当前存档中移除。然后存档、退出到主菜单，再从 BepInEx/plugins 删除 Companionship.dll。");
        Add(Settings.LogToFile,
            "When true, what Companionship does is also written to BepInEx\\companionship.log, which is kept between game starts. Turn it on when reporting a problem.",
            "设为 true 时，Companionship 的操作也会写入 BepInEx\\companionship.log，该文件在重启游戏后保留。报告问题时再打开。");

        return texts;
    }

    private static void AddTab(Action<Setting, string, string> add, ChoreTab tab, string zhName)
    {
        add(Settings.EnabledOf(tab),
            $"When true, she does the jobs on the {tab.Name} tab that are turned on. When false, she does none of them unless you ask for one.",
            $"设为 true 时，她会做「{zhName}」页里已打开的工作。设为 false 时，她一项都不做，除非你让她做某一项。");
        add(Settings.PriorityOf(tab),
            $"How soon the {tab.Name} tab's jobs go, against the other tabs. High: they go before Normal and Low tabs. Normal: they go after High tabs and before Low ones. Low: they wait while High and Normal tabs have work.",
            $"「{zhName}」页的工作和其他页比谁先做。High：排在 Normal 和 Low 页之前。Normal：排在 High 页之后、Low 页之前。Low：High 和 Normal 页还有工作时先等着。");
    }
}

/// <summary>
/// Checks a value the panel sends for a setting and writes it the way the cfg stores it. Key values are only checked
/// for being a name here; the binding checks them against Unity's key names.
/// </summary>
public static class SettingValue
{
    public static bool TryNormalize(Setting setting, string text, out string value)
    {
        var trimmed = (text ?? "").Trim();

        value = setting.Kind switch
        {
            SettingKind.OnOff => OnOff(trimmed),
            SettingKind.Number => Number(setting, trimmed),
            SettingKind.Choice => setting.Choices.FirstOrDefault(choice => string.Equals(choice, trimmed, StringComparison.OrdinalIgnoreCase)),
            SettingKind.Ids => ItemValues.FormatList(ItemValues.ParseList(trimmed)),
            SettingKind.Counts => ItemValues.FormatCounts(ItemValues.ParseCounts(trimmed)),
            SettingKind.Key => trimmed.Length > 0 && trimmed.All(char.IsLetterOrDigit) ? trimmed : null,
            _ => null,
        } ?? "";

        // An empty list is a real value, but text that held no item at all is a mistake, not "clear the list".
        if (setting.Kind is SettingKind.Ids or SettingKind.Counts) return value.Length > 0 || trimmed.Length == 0;

        return value.Length > 0;
    }

    private static string? OnOff(string text) =>
        string.Equals(text, "true", StringComparison.OrdinalIgnoreCase) ? "true"
        : string.Equals(text, "false", StringComparison.OrdinalIgnoreCase) ? "false"
        : null;

    private static string? Number(Setting setting, string text)
    {
        if (!int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number)) return null;
        if (number < setting.Min || number > setting.Max) return null;

        return number.ToString(CultureInfo.InvariantCulture);
    }
}
