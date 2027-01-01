using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Companionship.Core;
using ExiledToolkit;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using GameCore.HotUpdate.ReduxUI;
using Il2CppInts = Il2CppSystem.Collections.Generic.List<int>;

namespace Companionship.Adapters;

/// <summary>A finished dish that waits on an idle stove.</summary>
internal sealed record KitchenDish(long InstanceId, int ItemId, string Name, string Icon, long StoveId, string StoveName);

/// <summary>
/// A hot pot. IsEmpty is Cook Hot Pot (2123) showing, IsFull is Enjoy Hot Pot (2124) showing. MaxFood is how many
/// ingredients its pot takes.
/// </summary>
internal sealed record HotPot(long Id, string Name, bool IsEmpty, bool IsFull, bool HasPower, int MaxFood);

/// <summary>
/// The kitchen as she sees it: the recipes she knows, the food in tagged home storage, the stoves, the dishes waiting
/// on them and the hot pots. A stove is started the way Cooking Hub starts one with its screen closed: the food goes
/// into the pot, the game's recipe check (Furniture.ValidateClientRecipeIds) says the pot makes the dish, and
/// Furniture.OnCookingStart gets the recipe and the time. Food is never taken from a stove or a barrel. Main thread
/// only. Each game call fails soft: a failure is logged once per kind and reads as nothing there.
/// </summary>
internal sealed class GameKitchen
{
    public const int DishesTag = 1002;

    private const int FoodCategory = 1;
    private const int HotPotMode = 1;
    private const int CookHotPotButton = 2123;
    private const int EnjoyHotPotButton = 2124;

    /// <summary>A recipe the game keeps for its own use, never a dish.</summary>
    private const int SkippedRecipe = 100;

    /// <summary>The GameCounter that holds the player's dish mode: 0 Mix, 1 Individual.</summary>
    private const string DishPriorityCounter = "cooking.dishPriority";

    private readonly HomeStock _tagged;
    private readonly ISettings _settings;
    private readonly Action<string> _log;
    private readonly HashSet<string> _reported = new();
    private readonly HashSet<long> _forHer = new();

    private (IntPtr Config, string Language) _bookKey;
    private List<BookRecipe> _book = new();
    private (bool IsChinese, CookKitchen Kitchen)? _kept;

    public GameKitchen(HomeStock tagged, ISettings settings, Action<string> log)
    {
        _tagged = tagged;
        _settings = settings;
        _log = log;
        HomePass.Dropped += () => _kept = null;
    }

    /// <summary>One row of the recipe table, as much of it as she needs. CraftLevel 0 means the recipe is learned by cooking it.</summary>
    private sealed record BookRecipe(int Id, IReadOnlyList<CookIngredient> Items, CookDish Dish, int CraftLevel, int Seconds);

    private sealed record Scene(BattleLogicWorld World, ConfigManager Config, AgentManager Agents, ItemManager Items, LeadingRole Role);

    private bool SpoilsFirst => _settings.IsOn(Settings.CookingSpoilsSoonestFirst);

    /// <summary>Cook a Meal's cards.</summary>
    public IReadOnlyList<CookOption> Options(bool isChinese) => Safe("cook cards", () =>
        Kitchen(isChinese) is { } kitchen ? CookPicker.Options(kitchen, SpoilsFirst) : (IReadOnlyList<CookOption>)Array.Empty<CookOption>(), Array.Empty<CookOption>());

    /// <summary>The dish she would cook now for this stat, or null. Keep, when given, says which recipes she may pick.</summary>
    public CookChoice? Best(CookStat stat, Func<CookRecipe, bool>? keep = null, Func<long, bool>? keepStove = null) => Safe("pick a dish", () =>
    {
        if (Kitchen(GameLanguage.IsChinese()) is not { } kitchen) return null;

        var stoves = keepStove == null ? kitchen.Stoves : kitchen.Stoves.Where(stove => keepStove(stove.Id)).ToList();

        return CookPicker.Best(stat, Only(kitchen, keep) with { Stoves = stoves }, SpoilsFirst);
    }, null);

    /// <summary>The dish she would cook now for this stat on one stove, or null. Used when she gets to the stove, since the food may have moved.</summary>
    public CookChoice? BestOn(CookStat stat, long stoveId, Func<CookRecipe, bool>? keep = null) => Safe("pick a dish", () =>
        Kitchen(GameLanguage.IsChinese()) is { } kitchen
            ? CookPicker.Best(stat, Only(kitchen, keep) with { Stoves = kitchen.Stoves.Where(stove => stove.Id == stoveId).ToList() }, SpoilsFirst)
            : null, null);

    private static CookKitchen Only(CookKitchen kitchen, Func<CookRecipe, bool>? keep) =>
        keep == null ? kitchen : kitchen with { Recipes = kitchen.Recipes.Where(keep).ToList() };

    /// <summary>Marks a stove whose dish is her own meal, so the Cooking job leaves it for her.</summary>
    public void KeepForHer(long stoveId) => _forHer.Add(stoveId);

    public bool IsForHer(long stoveId) => _forHer.Contains(stoveId);

    public void ReleaseForHer(long stoveId) => _forHer.Remove(stoveId);

    /// <summary>True while a stove at home is cooking. False for a stove that is gone.</summary>
    public bool IsCooking(long stoveId) => Safe("stove read", () =>
        Game() is { } game && FurnitureOf(game.Agents, stoveId) is { } stove && AgentTools.GetAgentComponent<CookingComponent>(stove) is { IsCooking: true }, false);

    /// <summary>True during the run, after the disaster, while the player is at home: the only time she works the kitchen.</summary>
    public bool IsAtHome() => Safe("home check", () => Game() != null, false);

    /// <summary>The player's Cooking level, 0 outside a run.</summary>
    public int Level() => Safe("cooking level", () => Game() is { } game ? LevelOf(game) : 0, 0);

    /// <summary>The storage new dishes go to, "" when none is tagged for them, so they go to a shopping bag.</summary>
    public string DishesTo() => Safe("dish storage", () => _tagged.Storages().FirstOrDefault(storage => storage.Tags.Contains(DishesTag))?.Name ?? "", "");

    /// <summary>True when a home storage is tagged for dishes.</summary>
    public bool HasDishStorage() => Safe("dish storage", () => _tagged.Storages().Any(storage => storage.Tags.Contains(DishesTag)), false);

    /// <summary>
    /// The dishes that are ready or on the way: in storage tagged for dishes, in the shopping bags, waiting on a stove,
    /// and one for each stove that is cooking. Without the ones outside storage she would cook more every time the
    /// storage is full. Spoiled dishes, hot pots and the meal she cooks for herself don't count.
    /// </summary>
    public int DishCount() => Safe("dish count", () =>
    {
        if (Game() is not { } game || game.World._CodexManager is not { } codex) return 0;

        var now = Furniture.GetCompressorNowHours();
        var count = 0;

        foreach (var storage in _tagged.Storages().Where(storage => storage.Tags.Contains(DishesTag)))
        {
            count += GameFarm.AllStacks(game.Items, storage.OwnerId).Sum(item => Dishes(game, codex, item, now));
        }

        foreach (var stack in _tagged.ShoppingBagStacks())
        {
            if (game.Items.GetItemData(stack.ItemInstanceId) is { } item) count += Dishes(game, codex, item, now);
        }

        foreach (var stove in HomeBagFurnitures(game.Agents))
        {
            if (IsForHer(stove.InstanceId) || AgentTools.GetAgentComponent<CookingComponent>(stove) is not { } cooking) continue;

            if (CookRow(game.Config, cooking.CookFurnitureId) is not { } cook || cook.CookMode == HotPotMode) continue;

            count += cooking.IsCooking || cooking.HasPendingProduct ? 1 : GameFarm.AllStacks(game.Items, stove.InstanceId).Sum(item => Dishes(game, codex, item, now));
        }

        return count;
    }, 0);

    /// <summary>How many good dishes a stack is, 0 when it isn't a dish or has spoiled.</summary>
    private static int Dishes(Scene game, CodexManager codex, ItemData item, float nowHours) =>
        IsDish(game.Config, codex, item.ItemConfigId) && DaysLeft(ItemRow(game.Config, item.ItemConfigId)?.Life ?? 0, item, nowHours) > 0 ? item.ItemCount : 0;

    /// <summary>
    /// What she knows, what is in tagged storage and the stoves, or null outside a run and away from home. The stoves
    /// are the ones with nothing in them and nothing cooking; IsReady also needs fuel in or the power on.
    /// </summary>
    public CookKitchen? Read(bool isChinese) => Safe("kitchen read", () => Kitchen(isChinese), null);

    /// <summary>A storage tag's name, as the game shows it.</summary>
    public string TagName(int tagId) => Safe("tag name", () => _tagged.TagName(tagId), "");

    /// <summary>
    /// The kitchen, kept while a HomePass is open. Checking the chores, her meal and the chore's plan each ask for it,
    /// and reading it walks every item in the tagged storages.
    /// </summary>
    private CookKitchen? Kitchen(bool isChinese)
    {
        if (HomePass.IsOpen && _kept is { } kept && kept.IsChinese == isChinese) return kept.Kitchen;

        var kitchen = ReadKitchen(isChinese);

        if (HomePass.IsOpen && kitchen != null) _kept = (isChinese, kitchen);

        return kitchen;
    }

    private CookKitchen? ReadKitchen(bool isChinese)
    {
        if (Game() is not { } game) return null;

        var level = LevelOf(game);
        var record = AgentTools.GetAgentComponent<CookingRecordComponent>(game.Role);
        var recipes = new List<CookRecipe>();

        foreach (var row in Book(game.Config, isChinese))
        {
            var minLevel = row.CraftLevel > 0 ? row.CraftLevel : record != null && record.IsCraftRecipeUnlocked(row.Id) ? 0 : int.MaxValue;

            recipes.Add(new CookRecipe(row.Id, row.Items, row.Dish, minLevel, row.Seconds));
        }

        return new CookKitchen(recipes, Stock(game, IsCookable), Stoves(game), level);
    }

    /// <summary>Food in tagged home storage, unspoiled, that passes the check. Stoves, barrels and the shopping bags are left out.</summary>
    public IReadOnlyList<FoodStack> Food(Func<Config_Item, bool> keep) => Safe("food read", () => Game() is { } game ? Stock(game, keep) : (IReadOnlyList<FoodStack>)Array.Empty<FoodStack>(), Array.Empty<FoodStack>());

    /// <summary>A food a recipe can use: food, cookable, and not something the game cuts up first.</summary>
    public static bool IsCookable(Config_Item row) => row.Category == FoodCategory && row.CanCook && row.CutProductId <= 0;

    /// <summary>Every stack of food in home storage with its storage's tags, for her meals. Spoiled food is listed; FoodPick skips it.</summary>
    public IReadOnlyList<EatFood> EatStock() => Safe<IReadOnlyList<EatFood>>("meal read", () =>
        Game() is { } game ? EatFoodIn(game, Pantries(game).Select(storage => new FoodOwner(storage.OwnerId, storage.Name, storage.Tags))) : (IReadOnlyList<EatFood>)Array.Empty<EatFood>(), Array.Empty<EatFood>());

    /// <summary>
    /// Every stack of food with an eating action at home, for finding the dish she cooked for herself wherever it went:
    /// her stove, and every home storage, tagged or not.
    /// </summary>
    public IReadOnlyList<EatFood> HomeFood(long stoveId) => Safe<IReadOnlyList<EatFood>>("home food read", () =>
    {
        if (Game() is not { } game) return Array.Empty<EatFood>();

        var storages = _tagged.Storages()
            .Where(storage => !IsStoveOrBarrel(game.Agents, storage.OwnerId))
            .Select(storage => new FoodOwner(storage.OwnerId, storage.Name, storage.Tags));
        var owners = storages.Prepend(new FoodOwner(stoveId, FurnitureOf(game.Agents, stoveId) is { } stove ? FurnitureName(game.Config, stove) : "", Array.Empty<int>()));

        return EatFoodIn(game, owners);
    }, Array.Empty<EatFood>());

    /// <summary>The items a recipe can turn out, one per quality, since the game rolls the quality when the dish is done.</summary>
    public IReadOnlyList<int> Makes(int recipeId) => Safe<IReadOnlyList<int>>("recipe dishes", () =>
    {
        if (Game() is not { } game || RecipeRow(game.Config, recipeId) is not { } row) return Array.Empty<int>();

        return new[] { row.PerfectItemID, row.GoodItemID, row.NormalItemID, row.FailItemID }.Where(id => id > 0).Distinct().ToList();
    }, Array.Empty<int>());

    /// <summary>A place food sits in, with its name and its storage tags (none for a stove).</summary>
    private sealed record FoodOwner(long OwnerId, string Name, IReadOnlyList<int> Tags);

    private static List<EatFood> EatFoodIn(Scene game, IEnumerable<FoodOwner> owners)
    {
        var food = new List<EatFood>();
        var codex = game.World._CodexManager;
        var now = Furniture.GetCompressorNowHours();

        foreach (var (ownerId, name, tags) in owners)
        {
            var held = game.Items.GetItemDataList(ownerId);

            for (var i = 0; held != null && i < held.Count; i++)
            {
                if (held[i] is not { ItemCount: > 0 } item || ItemRow(game.Config, item.ItemConfigId) is not { } row || row.UseAction <= 0) continue;

                var look = GameLooks.Item(row.ID);
                var isDish = codex != null && IsDish(game.Config, codex, row.ID);

                food.Add(new EatFood(item.InstanceId, row.ID, look?.Name ?? "", look?.Icon ?? "", ownerId, name, tags, Satiety(row), Worth(row), DaysLeft(row.Life, item, now), isDish) { Count = item.ItemCount });
            }
        }

        return food;
    }

    /// <summary>The game's clock in hours, the one food spoils by.</summary>
    public double NowHours() => Safe("clock", () => Furniture.GetCompressorNowHours(), 0.0);

    /// <summary>What her eating action is for an item: its Config_Item UseAction, 0 for none.</summary>
    public int UseAction(int itemId) => Safe("use action", () => Game() is { } game ? ItemRow(game.Config, itemId)?.UseAction ?? 0 : 0, 0);

    /// <summary>The dishes waiting on idle stoves in the home.</summary>
    public IReadOnlyList<KitchenDish> WaitingDishes() => Safe<IReadOnlyList<KitchenDish>>("waiting dishes", () =>
    {
        var dishes = new List<KitchenDish>();

        if (Game() is not { } game || game.World._CodexManager is not { } codex) return dishes;

        foreach (var stove in HomeBagFurnitures(game.Agents))
        {
            if (AgentTools.GetAgentComponent<CookingComponent>(stove) is not { IsCooking: false }) continue;

            var held = game.Items.GetItemDataList(stove.InstanceId);
            var stoveName = FurnitureName(game.Config, stove);

            for (var i = 0; held != null && i < held.Count; i++)
            {
                if (held[i] is not { ItemCount: > 0 } item || !IsDish(game.Config, codex, item.ItemConfigId)) continue;

                var look = GameLooks.Item(item.ItemConfigId);

                dishes.Add(new KitchenDish(item.InstanceId, item.ItemConfigId, look?.Name ?? "", look?.Icon ?? "", stove.InstanceId, stoveName));
            }
        }

        return dishes;
    }, Array.Empty<KitchenDish>());

    /// <summary>Puts a dish from its stove into tagged storage, as the StorageNoRoom setting says.</summary>
    public TaggedPut.Result PutAway(KitchenDish dish) => _tagged.Move(dish.InstanceId, dish.StoveId, NoRoom(_settings));

    /// <summary>The StorageNoRoom setting as the Toolkit's choice.</summary>
    public static TaggedPut.NoRoom NoRoom(ISettings settings) =>
        settings.Choice(Settings.StorageNoRoom) == nameof(TaggedPut.NoRoom.WaitForRoom) ? TaggedPut.NoRoom.WaitForRoom : TaggedPut.NoRoom.ShoppingBag;

    /// <summary>
    /// Fills the stove's pot with the dish's food and starts it. True when the stove is cooking. When it doesn't start,
    /// the food that went in goes back to tagged storage.
    /// </summary>
    public bool Start(CookChoice choice) => Safe("start a stove", () =>
    {
        if (Game() is not { } game || FurnitureOf(game.Agents, choice.Stove.Id) is not { } stove) return false;

        if (AgentTools.GetAgentComponent<CookingComponent>(stove) is not { IsCooking: false } cooking || CookRow(game.Config, cooking.CookFurnitureId) is not { } cook) return false;

        if (!FillPot(game, choice.Uses, stove.InstanceId))
        {
            _log($"the food for recipe {choice.Recipe.Id} did not all go into stove {stove.InstanceId}");
            Empty(game, stove.InstanceId);

            return false;
        }

        var ids = new Il2CppInts();

        ids.Add(choice.Recipe.Id);

        var matched = stove.ValidateClientRecipeIds(ids, game.Items.GetItemDataList(stove.InstanceId), cook);
        var recipe = matched is { Count: > 0 } ? RecipeRow(game.Config, matched[0]) : null;

        if (recipe == null)
        {
            _log($"stove {stove.InstanceId} was not started: its pot is not recipe {choice.Recipe.Id}");
            Empty(game, stove.InstanceId);

            return false;
        }

        var rate = cook.SpeedRate > 0 ? cook.SpeedRate : 1f;
        var duration = GameCookTime(game, stove, cook, matched!) ?? recipe.CookTime / rate;

        stove.OnCookingStart(new CookingStartData { RecipeIds = ids, CookDuration = duration });

        if (cooking.IsCooking) return true;

        _log($"the game did not start stove {stove.InstanceId}");
        Empty(game, stove.InstanceId);

        return false;
    }, false);

    /// <summary>The hot pots in the home.</summary>
    public IReadOnlyList<HotPot> HotPots() => Safe<IReadOnlyList<HotPot>>("hot pot read", () =>
    {
        var pots = new List<HotPot>();

        if (Game() is not { } game) return pots;

        var chapter = game.World._GameTimeManager?.WorldStateType ?? WorldStateType.PostDisaster;

        foreach (var furniture in HomeBagFurnitures(game.Agents))
        {
            if (AgentTools.GetAgentComponent<CookingComponent>(furniture) is not { } cooking || CookRow(game.Config, cooking.CookFurnitureId) is not { CookMode: HotPotMode } cook) continue;

            var name = FurnitureName(game.Config, furniture);

            pots.Add(new HotPot(
                furniture.InstanceId,
                name,
                furniture.IsFurnitureFuncVisible(CookHotPotButton, chapter),
                furniture.IsFurnitureFuncVisible(EnjoyHotPotButton, chapter),
                HasHeat(game.World, furniture.InstanceId, cook, cooking),
                cook.MaxFoodCount));
        }

        return pots;
    }, Array.Empty<HotPot>());

    /// <summary>
    /// Puts the food in an empty hot pot and starts it, the way its Cook button ends (Furniture.OnCookingStart with no
    /// recipe: the pot settles its own result). True when Enjoy Hot Pot shows afterwards. When it doesn't start, the
    /// food goes back to tagged storage.
    /// </summary>
    public bool StartHotPot(long potId, IReadOnlyList<FoodStack> uses) => Safe("start a hot pot", () =>
    {
        if (Game() is not { } game || FurnitureOf(game.Agents, potId) is not { } pot) return false;

        var chapter = game.World._GameTimeManager?.WorldStateType ?? WorldStateType.PostDisaster;

        if (!pot.IsFurnitureFuncVisible(CookHotPotButton, chapter)) return false;

        if (!FillPot(game, uses, potId))
        {
            _log($"the food did not all go into hot pot {potId}");
            Empty(game, potId);

            return false;
        }

        pot.OnCookingStart(new CookingStartData());

        if (pot.IsFurnitureFuncVisible(EnjoyHotPotButton, chapter)) return true;

        _log($"the game did not start hot pot {potId}");
        Empty(game, potId);

        return false;
    }, false);

    /// <summary>
    /// Puts food in a barrel, in the order given, until IsFull says it holds enough. It moves a unit at a time with
    /// Stacking and a whole stack at a time without it, by the brewing screen's quick move. The units that went.
    /// </summary>
    public int FillBarrel(long barrelId, IReadOnlyList<FoodStack> food, Func<bool> isFull) => Safe("fill a barrel", () =>
    {
        if (Game() is not { } game) return 0;

        var moved = 0;

        foreach (var stack in food)
        {
            if (isFull()) break;

            moved += Move(game, stack.InstanceId, stack.OwnerId, barrelId, stack.Count, isFull, isBarrel: true);
        }

        return moved;
    }, 0);

    /// <summary>
    /// Takes the food out again after a start that failed. What no tagged storage has room for goes to a shopping bag,
    /// whatever StorageNoRoom says, because food left behind would keep the stove or barrel from being used.
    /// </summary>
    public void Empty(long ownerId) => Safe("empty a pot", () =>
    {
        if (Game() is { } game) Empty(game, ownerId);

        return true;
    }, false);

    /// <summary>An item's name and icon, "" when the game doesn't have it.</summary>
    public static (string Name, string Icon) Look(int itemId) => GameLooks.Item(itemId) is { } look ? look : ("", "");

    private bool FillPot(Scene game, IReadOnlyList<FoodStack> uses, long potId)
    {
        foreach (var group in uses.GroupBy(stack => stack.InstanceId))
        {
            var stack = group.First();
            var count = group.Count();

            if (Move(game, stack.InstanceId, stack.OwnerId, potId, count) < count) return false;
        }

        return true;
    }

    private void Empty(Scene game, long ownerId)
    {
        var held = game.Items.GetItemDataList(ownerId);
        var ids = new List<long>();

        for (var i = 0; held != null && i < held.Count; i++)
        {
            if (held[i] is { ItemCount: > 0 } item) ids.Add(item.InstanceId);
        }

        foreach (var id in ids) _tagged.Move(id, ownerId, TaggedPut.NoRoom.ShoppingBag);
    }

    /// <summary>
    /// With Stacking, each unit goes in by its one-unit move, and the next unit comes off the stack that appeared where
    /// the old one was. Without it, or for a single item, the stack goes in whole by the cooking screen's quick move, or the
    /// brewing screen's for a barrel. An item used a little at a time goes into a pot a use at a time. IsFull stops it early.
    /// </summary>
    private int Move(Scene game, long instanceId, long fromOwnerId, long toOwnerId, int units, Func<bool>? isFull = null, bool isBarrel = false)
    {
        var items = game.Items;

        if (!isBarrel && items.GetItemData(instanceId) is { ItemCount: > 0 } first && ItemRow(game.Config, first.ItemConfigId) is { StackLimit: <= 1 }) return MoveUses(items, instanceId, fromOwnerId, toOwnerId, units);

        var moved = 0;
        var current = instanceId;

        while (moved < units && isFull?.Invoke() != true && items.GetItemData(current) is { ItemCount: > 0 } item)
        {
            var configId = item.ItemConfigId;
            var count = item.ItemCount;
            var before = IdsOf(items, fromOwnerId, configId);
            var one = count >= 2 ? StackingUnits.MoveOne(current, fromOwnerId, toOwnerId) : null;

            if (one == null)
            {
                if (isBarrel ? BarrelMove(items, current, fromOwnerId, toOwnerId) : QuickMove(items, current, fromOwnerId, toOwnerId)) moved += count;

                break;
            }

            if (one == false)
            {
                _log($"stacking did not move a unit of stack {current} from {fromOwnerId} to {toOwnerId}");

                break;
            }

            moved++;
            current = IdsOf(items, fromOwnerId, configId).FirstOrDefault(id => !before.Contains(id));
        }

        return moved;
    }

    /// <summary>The cooking screen's split of one use off an item, then its move, without the merge into a matching pot item.</summary>
    private int MoveUses(ItemManager items, long instanceId, long fromOwnerId, long toOwnerId, int units)
    {
        var moved = 0;

        while (moved < units && items.GetItemData(instanceId) is { ItemCount: > 0 } item)
        {
            var isLast = !ItemManager.WouldSplitForCooking(item);
            var pieceId = isLast ? instanceId : items.SplitItem(instanceId, 1)?.InstanceId ?? 0;

            if (pieceId == 0) break;

            var before = Holding(items, toOwnerId);
            var isMoved = items.TryQuickMoveItem(pieceId, fromOwnerId, toOwnerId, false, false) && Holding(items, toOwnerId) != before;

            items.RefreshCookingPendingIfSource(fromOwnerId);

            if (!isMoved)
            {
                if (!isLast) items.TryMergeIntoOwner(pieceId, fromOwnerId);

                break;
            }

            moved++;

            if (isLast) break;
        }

        return moved;
    }

    /// <summary>ItemManager.OnCookingQuickMove returns nothing, so the move counts when what the pot holds changed.</summary>
    private bool QuickMove(ItemManager items, long instanceId, long fromOwnerId, long toOwnerId)
    {
        var before = Holding(items, toOwnerId);

        items.OnCookingQuickMove(instanceId, fromOwnerId, toOwnerId);

        var isMoved = Holding(items, toOwnerId) != before;

        if (!isMoved) _log($"the game did not move stack {instanceId} from {fromOwnerId} to {toOwnerId}");

        return isMoved;
    }

    /// <summary>ItemManager.TryQuickMoveItem with its messages off, what the brewing screen's quick move ends in (Brewing Hub moves food the same way).</summary>
    private bool BarrelMove(ItemManager items, long instanceId, long fromOwnerId, long toOwnerId)
    {
        var isMoved = items.TryQuickMoveItem(instanceId, fromOwnerId, toOwnerId, true, false);

        if (!isMoved) _log($"the game did not move stack {instanceId} from {fromOwnerId} into barrel {toOwnerId}");

        return isMoved;
    }

    private static (int Stacks, int Units, int Uses) Holding(ItemManager items, long ownerId)
    {
        var held = items.GetItemDataList(ownerId);
        var (stacks, units, uses) = (0, 0, 0);

        for (var i = 0; held != null && i < held.Count; i++)
        {
            if (held[i] == null) continue;

            stacks++;
            units += held[i].ItemCount;
            uses += held[i].UseTimes;
        }

        return (stacks, units, uses);
    }

    private static HashSet<long> IdsOf(ItemManager items, long ownerId, int configId)
    {
        var ids = new HashSet<long>();
        var held = items.GetItemDataList(ownerId);

        for (var i = 0; held != null && i < held.Count; i++)
        {
            if (held[i] is { } item && item.ItemConfigId == configId) ids.Add(item.InstanceId);
        }

        return ids;
    }

    /// <summary>
    /// The time the cooking screen's Cook button would give this pot (Reducer_Web_Cooking.CalcCookDuration), worked out
    /// from a stand-in screen state the way Cooking Hub does. Null when the game's plan is not the dish being started.
    /// </summary>
    private float? GameCookTime(Scene game, Furniture stove, Config_FurnitureCook cook, Il2CppInts starting)
    {
        try
        {
            if (AgentTools.GetAgentComponent<CookingRecordComponent>(game.Role) is not { } record) return null;

            var state = new State_Web_Cooking
            {
                CookingLevel = record.CookingLevel,
                DishPriority = GameCounter.GetCounter(DishPriorityCounter),
                TagTierFloorRank = Furniture.GetCookTagTierFloorRank(),
            };

            Reducer_Web_Cooking.BuildAllowedRecipeSet(cook, state.AllowedRecipeSet);

            var held = game.Items.GetItemDataList(stove.InstanceId);

            for (var i = 0; held != null && i < held.Count; i++)
            {
                if (held[i] is not { ItemCount: > 0 } item) continue;

                var food = new Data_Web_Cooking_Item();

                food.ItemId.Value = item.InstanceId;
                food.ConfigId.Value = item.ItemConfigId;
                food.Count.Value = item.ItemCount;
                food.SubCategory.Value = ItemRow(game.Config, item.ItemConfigId)?.SubCategory ?? 0;
                state.WorkbenchItems.Add(food);
            }

            var plan = Reducer_Web_Cooking.PreMatchRecipes(state, out _);
            var planned = new List<int>();
            var started = new List<int>();

            for (var i = 0; plan != null && i < plan.Count; i++) planned.Add(plan[i].Item1);
            for (var i = 0; i < starting.Count; i++) started.Add(starting[i]);

            if (planned.Count == 0 || !planned.OrderBy(id => id).SequenceEqual(started.OrderBy(id => id))) return null;

            return Reducer_Web_Cooking.CalcCookDuration(state, cook, plan);
        }
        catch (Exception ex)
        {
            ReportOnce("cook time", ex);

            return null;
        }
    }

    private List<FoodStack> Stock(Scene game, Func<Config_Item, bool> keep)
    {
        var food = new List<FoodStack>();
        var now = Furniture.GetCompressorNowHours();

        foreach (var storage in Pantries(game))
        {
            var held = game.Items.GetItemDataList(storage.OwnerId);

            for (var i = 0; held != null && i < held.Count; i++)
            {
                if (held[i] is not { ItemCount: > 0 } item || ItemRow(game.Config, item.ItemConfigId) is not { } row || !keep(row)) continue;

                var daysLeft = DaysLeft(row.Life, item, now);

                if (daysLeft <= 0) continue;

                var isByUse = row.StackLimit <= 1 && ItemManager.WouldSplitForCooking(item);
                var count = isByUse ? item.UseTimes : row.StackLimit <= 1 ? 1 : item.ItemCount;
                var look = GameLooks.Item(row.ID);

                food.Add(new FoodStack(item.InstanceId, row.ID, look?.Name ?? "", look?.Icon ?? "", count, storage.OwnerId, storage.Name, daysLeft, Worth(row)));
            }
        }

        return food;
    }

    /// <summary>Home storages with at least one tag, minus stoves and barrels: taking food out of a cooking pot stops that stove.</summary>
    private IEnumerable<TaggedPut.Storage> Pantries(Scene game) =>
        _tagged.Storages().Where(storage => storage.Tags.Count > 0 && !IsStoveOrBarrel(game.Agents, storage.OwnerId));

    internal static bool IsStoveOrBarrel(AgentManager agents, long ownerId)
    {
        if (Furniture.IsBrewBarrelOwner(ownerId)) return true;

        return FurnitureOf(agents, ownerId) is { } furniture && AgentTools.GetAgentComponent<CookingComponent>(furniture) != null;
    }

    private List<CookStove> Stoves(Scene game)
    {
        var stoves = new List<CookStove>();

        foreach (var furniture in HomeBagFurnitures(game.Agents))
        {
            if (AgentTools.GetAgentComponent<CookingComponent>(furniture) is not { IsCooking: false, HasPendingProduct: false } cooking) continue;

            if (CookRow(game.Config, cooking.CookFurnitureId) is not { } cook || cook.CookMode == HotPotMode || HoldsAnything(game.Items, furniture.InstanceId)) continue;

            var name = FurnitureName(game.Config, furniture);
            var allowed = new List<int>();

            for (var i = 0; cook.AllowedRecipes != null && i < cook.AllowedRecipes.Count; i++) allowed.Add(cook.AllowedRecipes[i]);

            stoves.Add(new CookStove(furniture.InstanceId, name, allowed, HasHeat(game.World, furniture.InstanceId, cook, cooking), cook.SpeedRate) { MaxFood = cook.MaxFoodCount > 0 ? cook.MaxFoodCount : int.MaxValue });
        }

        return stoves;
    }

    private static bool HasHeat(BattleLogicWorld world, long furnitureId, Config_FurnitureCook cook, CookingComponent cooking)
    {
        var hasPower = world._PowerManager is not { } power || !power.IsPowerOff();

        return StoveHeat.IsReady(cook.CookType, hasPower, HasFuel(cooking), !hasPower && StoveBackups.CanCook(furnitureId));
    }

    private static bool HasFuel(CookingComponent cooking)
    {
        var slots = cooking.GetFuelSlots();

        for (var i = 0; slots != null && i < slots.Count; i++)
        {
            if (slots[i] is { Count: > 0 }) return true;
        }

        return false;
    }

    private static bool HoldsAnything(ItemManager items, long ownerId)
    {
        var held = items.GetItemDataList(ownerId);

        for (var i = 0; held != null && i < held.Count; i++)
        {
            if (held[i] is { ItemCount: > 0 }) return true;
        }

        return false;
    }

    /// <summary>The home furniture with a bag, minus the neighbor's basket.</summary>
    private static List<Furniture> HomeBagFurnitures(AgentManager agents)
    {
        var found = HomePass.WithBag(agents);
        var basketId = NeighborRules.GetBasketFurnitureId();
        var homes = new List<Furniture>();

        for (var i = 0; i < found.Count; i++)
        {
            if (basketId <= 0 || found[i].AgentConfigId != basketId) homes.Add(found[i]);
        }

        return homes;
    }

    /// <summary>A dish is what a stove makes: not a cooking ingredient, and listed in the codex as a cooking output.</summary>
    internal static bool IsDish(ConfigManager config, CodexManager codex, int itemId) =>
        ItemRow(config, itemId) is { CanCook: false } && codex.IsCookingOutput(itemId);

    /// <summary>Days until it spoils, stretched by the shelf factor where it sits. double.MaxValue for food that never spoils.</summary>
    private static double DaysLeft(int life, ItemData item, float nowHours)
    {
        if (life < 1) return double.MaxValue;

        var shelfScale = item.PresetShelfScale > 0f ? item.PresetShelfScale : 1f;

        return Math.Max(0.0, (item.TimeLeft + item.StartTime - nowHours) * shelfScale / 24.0);
    }

    private static int Satiety(Config_Item row) => (int)Math.Round(row.ValueDisplay1);

    private static int Worth(Config_Item row) => row.TradeValue > 0 ? row.TradeValue : row.price;

    private static int LevelOf(Scene game) => Math.Max(1, AgentTools.GetAgentComponent<CookingRecordComponent>(game.Role)?.CookingLevel ?? 1);

    /// <summary>The exact recipes, read once per game config and language. Recipes that match by tags alone are left out.</summary>
    private List<BookRecipe> Book(ConfigManager config, bool isChinese)
    {
        var key = (config.Pointer, GameLanguage.Code());

        if (key == _bookKey && _book.Count > 0) return _book;

        var book = new List<BookRecipe>();
        var table = config._Config_CookingRecipe_Dict;

        if (table == null) return book;

        foreach (var entry in table)
        {
            if (entry.Value is not { } row || row.ID == SkippedRecipe || row.SpecificItems is not { Count: > 0 } specific) continue;

            var dishId = row.GoodItemID > 0 ? row.GoodItemID : row.NormalItemID;

            if (dishId <= 0 || ItemRow(config, dishId) is not { } dishRow) continue;

            var items = new List<CookIngredient>();

            for (var i = 0; i < specific.Count; i++)
            {
                var itemRow = ItemRow(config, specific[i]);
                var look = Look(specific[i]);

                items.Add(new CookIngredient(specific[i], look.Name, look.Icon, itemRow == null ? 0 : Worth(itemRow)));
            }

            var dishLook = Look(dishId);
            var dish = new CookDish(
                dishId,
                dishLook.Name,
                dishLook.Icon,
                (int)Math.Round(dishRow.ValueDisplay1),
                (int)Math.Round(dishRow.ValueDisplay3),
                (int)Math.Round(dishRow.ValueDisplay2),
                (int)Math.Round(dishRow.ValueDisplay4));

            book.Add(new BookRecipe(row.ID, items, dish, row.craft_level, (int)row.CookTime));
        }

        _bookKey = key;
        _book = book;

        return book;
    }

    private static Config_Item? ItemRow(ConfigManager config, int itemId) =>
        config._Config_Item_Dict is { } table && table.TryGetValue(itemId, out var row) ? row : null;

    private static Config_FurnitureCook? CookRow(ConfigManager config, int cookId) =>
        config._Config_FurnitureCook_Dict is { } table && table.TryGetValue(cookId, out var row) ? row : null;

    private static Config_CookingRecipe? RecipeRow(ConfigManager config, int recipeId) =>
        config._Config_CookingRecipe_Dict is { } table && table.TryGetValue(recipeId, out var row) ? row : null;

    private static Furniture? FurnitureOf(AgentManager agents, long furnitureId) => agents.GetAgent(furnitureId)?.TryCast<Furniture>();

    /// <summary>A furniture's name as the game shows it, "" when the table has none.</summary>
    public static string FurnitureName(ConfigManager config, Furniture furniture) =>
        GameNames.Translate(config, config.Get_Config_Furniture(furniture.AgentConfigId)?.Name) ?? "";

    /// <summary>The run, after the disaster, while the player is at home. Null otherwise.</summary>
    private static Scene? Game()
    {
        var world = GameSingleton.Existing<BattleLogicWorld>();
        var config = GameSingleton.Existing<ConfigManager>();
        var agents = world?._AgentManager;
        var items = world?._ItemManager;
        var role = agents?.GetLeadingRole();

        if (world == null || config == null || agents == null || items == null || role == null) return null;

        if (world._GameTimeManager?.WorldStateType != WorldStateType.PostDisaster || !agents.IsHomeMap(ExploreSearchStateManager.GetCurrentMapId())) return null;

        return new Scene(world, config, agents, items, role);
    }

    private T Safe<T>(string doing, Func<T> read, T fallback)
    {
        try
        {
            return read();
        }
        catch (Exception ex)
        {
            ReportOnce(doing, ex);

            return fallback;
        }
    }

    private void ReportOnce(string doing, Exception ex)
    {
        if (_reported.Add(doing)) _log($"the kitchen failed at {doing}: {ex}");
    }

    /// <summary>
    /// Stacking's one-unit move, found by name so this runs without Stacking. Null means Stacking is absent or skipped
    /// the move, and the caller moves the stack itself.
    /// </summary>
    private static class StackingUnits
    {
        private static readonly Lazy<Func<long, long, long, bool?>?> Mover = new(Find);

        public static bool? MoveOne(long itemId, long fromOwnerId, long toOwnerId) => Mover.Value?.Invoke(itemId, fromOwnerId, toOwnerId);

        private static Func<long, long, long, bool?>? Find()
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                var method = assembly.GetType("Stacking.UnitMoves", false)?.GetMethod("MoveOne", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(long), typeof(long), typeof(long) }, null);

                if (method != null && method.ReturnType == typeof(bool?)) return (Func<long, long, long, bool?>)Delegate.CreateDelegate(typeof(Func<long, long, long, bool?>), method);
            }

            return null;
        }
    }

    /// <summary>
    /// Asks Kitchen Expanded whether its stove can cook now, on power or on its fuel backup. Found by name so this runs
    /// without that mod; without it, or for any other stove, the answer is no.
    /// </summary>
    private static class StoveBackups
    {
        private static readonly Lazy<Func<long, bool>?> Asker = new(Find);

        public static bool CanCook(long furnitureId) => Asker.Value?.Invoke(furnitureId) == true;

        private static Func<long, bool>? Find()
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                var method = assembly.GetType("KitchenExpanded.StoveBackup", false)?.GetMethod("CanCook", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(long) }, null);

                if (method != null && method.ReturnType == typeof(bool)) return (Func<long, bool>)Delegate.CreateDelegate(typeof(Func<long, bool>), method);
            }

            return null;
        }
    }
}
