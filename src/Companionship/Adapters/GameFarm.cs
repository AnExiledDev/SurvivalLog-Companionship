using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Companionship.Core;
using ExiledToolkit;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using Il2CppCounts = Il2CppSystem.Collections.Generic.Dictionary<int, int>;
using Il2CppInts = Il2CppSystem.Collections.Generic.List<int>;

namespace Companionship.Adapters;

/// <summary>What every Farm and Workshop job reads the game through, read once per call.</summary>
internal sealed record FarmScene(BattleLogicWorld World, AgentManager Agents, ConfigManager Config, ItemManager Items, bool IsChinese, WorldStateType Chapter, int Now, int Day);

/// <summary>A planter at home with its plant part, how much it holds, and its name.</summary>
internal sealed record Pot(Furniture Furniture, PlantComponent Plant, int Capacity, string Where)
{
    public long Id => Furniture.InstanceId;
}

/// <summary>
/// The game reads the Farm and Workshop jobs share. Planters are found the way the game's plant HUD finds them
/// (FarmHub's GameFarm does the same). Items count only when they sit in a storage tagged for them, so she never
/// uses what you keep elsewhere.
/// </summary>
internal static class GameFarm
{
    /// <summary>The plant button and action. The game queues it for a pot the player is about to plant.</summary>
    public const int PlantAction = 1610;

    private const string ModGuid = "com.dev.survivallog.companionship";
    private const string Suffix = "_k__BackingField";
    private const BindingFlags Instance = BindingFlags.Public | BindingFlags.Instance;

    private static readonly HashSet<IntPtr> _ourRows = new();
    private static readonly Dictionary<(IntPtr Table, int Category), IReadOnlyList<Config_Item>> _categories = new();
    private static (IntPtr Table, HashSet<int> Ids)? _crops;

    public static FarmScene? Scene()
    {
        var world = GameSingleton.Existing<BattleLogicWorld>();
        var config = GameSingleton.Existing<ConfigManager>();
        var agents = world?._AgentManager;
        var items = world?._ItemManager;
        var time = world?._GameTimeManager;

        if (world == null || config == null || agents == null || items == null || time == null) return null;

        return new FarmScene(world, agents, config, items, GameLanguage.IsChinese(), time.WorldStateType, time.GetTotalSeconds(), time.GetDay());
    }

    /// <summary>Every planter the plant HUD would show: placed, at home, on an unlocked floor and in an unlocked area.</summary>
    public static List<Pot> Pots(FarmScene scene)
    {
        var pots = new List<Pot>();
        var furnitures = HomePass.Furniture(scene.Agents);
        var tags = scene.World._TagManager;
        var potRows = scene.Config._Config_FurniturePlant_Dict;

        for (var i = 0; i < furnitures.Count; i++)
        {
            var furniture = furnitures[i];

            if (!scene.Config._Config_Furniture_Dict.TryGetValue(furniture.AgentConfigId, out var row) || row == null || row.PlantFurnitureID <= 0) continue;

            if (!IsHome(tags, scene.Agents, furniture)) continue;

            if (AgentTools.GetAgentComponent<PlantComponent>(furniture) is not { } plant) continue;

            var capacity = potRows != null && potRows.TryGetValue(row.PlantFurnitureID, out var potRow) && potRow != null ? potRow.Capacity : 0;
            var where = GameNames.Translate(scene.Config, row.Name) ?? "";

            pots.Add(new Pot(furniture, plant, capacity, where));
        }

        return pots;
    }

    public static Pot? FindPot(FarmScene scene, long id) => Pots(scene).Find(pot => pot.Id == id);

    /// <summary>An item's name in the game's language, "" when it has none.</summary>
    public static string ItemName(int itemConfigId) => GameLooks.Item(itemConfigId)?.Name ?? "";

    /// <summary>
    /// Nobody else is on the planter: no robot has claimed it, nothing is waiting to be planted or fed, and the player
    /// hasn't queued a plant there.
    /// </summary>
    public static bool IsFree(FarmScene scene, Pot pot)
    {
        var claims = scene.World._PlantChoreManager?._claims;

        if (claims != null && claims.TryGetValue(pot.Id, out var claimedBy) && claimedBy != 0L) return false;

        if (pot.Plant.IsPendingPlant || pot.Plant.IsPendingFertWork()) return false;

        return scene.World._ActionManager?.HasActionInQueue(LeaderId(scene.Agents), PlantAction, pot.Id) != true;
    }

    /// <summary>The player's character, 0 when there is none.</summary>
    public static long LeaderId(AgentManager agents) => agents.GetLeadingRole()?.InstanceId ?? 0;

    /// <summary>A button's name in the game's language.</summary>
    public static string ButtonName(ConfigManager config, int button) =>
        GameNames.Translate(config, config.Get_Config_FurnitureFunc(button)?.BtnName) ?? "";

    public static string FurnitureName(ConfigManager config, int furnitureConfigId) =>
        GameNames.Translate(config, config.Get_Config_Furniture(furnitureConfigId)?.Name) ?? "";

    /// <summary>
    /// The furniture's button the way the game's menu builds it (Furniture.BuildBtnDataList), null when the furniture
    /// doesn't have it or the game hides it now. The stamina check in it is the player's.
    /// </summary>
    public static ButtonState? Button(FarmScene scene, Furniture furniture, int button)
    {
        if (scene.Config.Get_Config_Furniture(furniture.AgentConfigId)?.FurnitureFunc is not { } buttons || !buttons.Contains(button)) return null;

        if (!furniture.IsFurnitureFuncVisible(button, scene.Chapter)) return null;

        var used = AgentTools.GetAgentComponent<FurnitureFuncCDComponent>(furniture);
        var cooldowns = used?.GetCDDict() ?? new Il2CppCounts();
        var daily = used?.GetDailyUsageDict() ?? new Il2CppCounts();
        var data = furniture.BuildSingleBtnData(0, button, cooldowns, daily, scene.Now, true);

        if (data == null || !data.IsVisible) return null;

        return new ButtonState(data.IsLocked, data.LockTipText ?? "");
    }

    /// <summary>
    /// The storages tagged for an item that she may take it from. Stoves and barrels are left out, since taking food out
    /// of one stops what is cooking or brewing in it.
    /// </summary>
    public static IEnumerable<TaggedPut.Place> PlacesWith(HomeStock storage, int itemConfigId)
    {
        if (GameSingleton.Existing<BattleLogicWorld>()?._AgentManager is not { } agents) yield break;

        foreach (var place in storage.Rank(itemConfigId))
        {
            if (!GameKitchen.IsStoveOrBarrel(agents, place.OwnerId)) yield return place;
        }
    }

    /// <summary>How many of an item sit in the storages tagged for it.</summary>
    public static int Tagged(HomeStock storage, ItemManager items, int itemConfigId)
    {
        if (itemConfigId <= 0 || !storage.MayHold(items, itemConfigId)) return 0;

        var total = 0;
        var seen = new HashSet<long>();

        foreach (var place in PlacesWith(storage, itemConfigId))
        {
            if (seen.Add(place.OwnerId)) total += HeldCount(items, place.OwnerId, itemConfigId);
        }

        return total;
    }

    /// <summary>Takes up to count of an item out of the storages tagged for it, best storage first. Returns how many it took.</summary>
    public static int Take(HomeStock storage, ItemManager items, int itemConfigId, int count)
    {
        var taken = 0;

        foreach (var place in PlacesWith(storage, itemConfigId))
        {
            foreach (var stack in Stacks(items, place.OwnerId, itemConfigId))
            {
                if (taken >= count) return taken;

                var before = CountAt(items, stack, place.OwnerId);
                var want = Math.Min(count - taken, before);

                if (want <= 0) continue;

                items.CostItem(place.OwnerId, stack, want, true);
                taken += before - CountAt(items, stack, place.OwnerId);
            }
        }

        return taken;
    }

    /// <summary>The instance ids of the owner's stacks of an item. A recycled stack can sit in a list it left, so its owner is checked.</summary>
    public static List<long> Stacks(ItemManager items, long ownerId, int itemConfigId)
    {
        var stacks = new List<long>();
        var held = items.GetItemDataList(ownerId);

        for (var i = 0; held != null && i < held.Count; i++)
        {
            var item = held[i];

            if (item != null && item.OwnerId == ownerId && item.ItemConfigId == itemConfigId && item.ItemCount > 0) stacks.Add(item.InstanceId);
        }

        return stacks;
    }

    public static int HeldCount(ItemManager items, long ownerId, int itemConfigId)
    {
        var total = 0;

        foreach (var stack in Stacks(items, ownerId, itemConfigId)) total += CountAt(items, stack, ownerId);

        return total;
    }

    public static int CountAt(ItemManager items, long itemId, long ownerId) =>
        items.GetItemData(itemId) is { } item && item.InstanceId == itemId && item.OwnerId == ownerId ? Math.Max(0, item.ItemCount) : 0;

    public static Config_Item? ItemRow(ConfigManager config, int itemConfigId) =>
        config._Config_Item_Dict is { } table && table.TryGetValue(itemConfigId, out var row) ? row : null;

    /// <summary>
    /// Writes one of her own buttons into Config_FurnitureFunc: a copy of a stock button that runs a different action.
    /// The stock buttons for planting, feeding, crafting and the compost bin open a game window for the player, so she
    /// gets copies that run the work action, or the game's do-nothing action 2 when the mod does the work itself.
    /// False when the row is taken by something else.
    /// </summary>
    public static bool EnsureRow(ConfigManager config, int id, int copyFrom, int actionId)
    {
        var table = config._Config_FurnitureFunc_Dict;

        if (table == null || !table.ContainsKey(copyFrom) || table[copyFrom] is not { } stock) return false;

        if (table.ContainsKey(id) && table[id] is { } existing) return _ourRows.Contains(existing.Pointer);

        var row = new Config_FurnitureFunc();
        var actions = new Il2CppInts();

        CopyAll(stock, row);
        actions.Add(actionId);
        row._ID_k__BackingField = id;
        row._ActionIds_k__BackingField = actions;
        table[id] = row;
        _ourRows.Add(row.Pointer);
        Claims.AddedRows(ModGuid, nameof(Config_FurnitureFunc), new[] { id });

        return true;
    }

    /// <summary>A check's Key: "&lt;actionId&gt;:&lt;what&gt;:&lt;id&gt;".</summary>
    public static string Key(int actionId, string what, long id) => $"{actionId}:{what}:{id}";

    public static bool TryId(string key, int actionId, string what, out long id)
    {
        id = 0;

        var start = $"{actionId}:{what}:";

        return key.StartsWith(start, StringComparison.Ordinal) && long.TryParse(key.Substring(start.Length), out id);
    }

    /// <summary>Furniture at home with the button in its row: placed, on an unlocked floor and in an unlocked area.</summary>
    public static List<Furniture> HomeWith(FarmScene scene, int button)
    {
        var found = new List<Furniture>();
        var furnitures = HomePass.Furniture(scene.Agents);
        var tags = scene.World._TagManager;

        for (var i = 0; i < furnitures.Count; i++)
        {
            var furniture = furnitures[i];

            if (HomePass.HasButton(scene.Config, furniture.AgentConfigId, button) && IsHome(tags, scene.Agents, furniture)) found.Add(furniture);
        }

        return found;
    }

    /// <summary>The item rows in a category that the game lets this build use. Read once per config table.</summary>
    public static IReadOnlyList<Config_Item> ItemsIn(ConfigManager config, int category)
    {
        if (config._Config_Item_Dict is not { } table) return Array.Empty<Config_Item>();

        if (_categories.TryGetValue((table.Pointer, category), out var cached)) return cached;

        var rows = new List<Config_Item>();

        foreach (var pair in table)
        {
            if (pair.Value is { } row && row.Category == category && !GameKey.IsRowBlockedInDemoTwo(row.DemoTwoMode)) rows.Add(row);
        }

        _categories[(table.Pointer, category)] = rows;

        return rows;
    }

    /// <summary>What a plant gives when it is picked, 0 when the game doesn't say.</summary>
    public static int CropOf(ConfigManager config, int plantId) => config.Get_Config_Plant(plantId) is { } plant ? CropsOf(plant).FirstOrDefault() : 0;

    /// <summary>Everything the plants give when they are picked.</summary>
    public static HashSet<int> Crops(ConfigManager config)
    {
        if (config._Config_Plant_Dict is not { } plants) return new HashSet<int>();

        if (_crops is { } known && known.Table == plants.Pointer) return known.Ids;

        var crops = new HashSet<int>();

        foreach (var pair in plants)
        {
            if (pair.Value is { } plant) crops.UnionWith(CropsOf(plant));
        }

        _crops = (plants.Pointer, crops);

        return crops;
    }

    private static IEnumerable<int> CropsOf(Config_Plant plant)
    {
        var crops = new List<int>();

        foreach (var gains in new[] { plant.Gain, plant.Perfect_Gain })
        {
            for (var i = 0; gains != null && i < gains.Count; i++) crops.Add(gains[i]);
        }

        return crops;
    }

    /// <summary>Whether a storage tagged for the item looks like it has room for one more (StorageRoom says how).</summary>
    public static bool HasRoom(HomeStock storage, FarmScene scene, int itemConfigId) => HasRoom(storage, scene.Config, scene.Items, itemConfigId);

    public static bool HasRoom(HomeStock storage, ConfigManager config, ItemManager items, int itemConfigId)
    {
        var tagged = storage.Rank(itemConfigId).Select(place => place.OwnerId).ToHashSet();
        var limit = ItemRow(config, itemConfigId)?.StackLimit ?? 1;

        return StorageRoom.HasRoom(storage.Storages().Where(home => tagged.Contains(home.OwnerId)).Select(home =>
        {
            var held = AllStacks(items, home.OwnerId).Where(stack => stack.ItemConfigId == itemConfigId).Select(stack => stack.ItemCount).ToList();

            return new StorageSpace(home.Tags.Count == 0, home.UsedCells, home.TotalCells, held);
        }), limit);
    }

    /// <summary>The item stacks an owner holds, any item.</summary>
    public static List<ItemData> AllStacks(ItemManager items, long ownerId)
    {
        var stacks = new List<ItemData>();
        var held = items.GetItemDataList(ownerId);

        for (var i = 0; held != null && i < held.Count; i++)
        {
            if (held[i] is { } item && item.OwnerId == ownerId && item.ItemCount > 0) stacks.Add(item);
        }

        return stacks;
    }

    /// <summary>
    /// Moves a whole stack into tagged storage and says where it went. What no storage takes goes to a shopping bag or
    /// stays put, as the Storage setting says. Left is how many stayed.
    /// </summary>
    public static (IReadOnlyList<WentEntry> Went, int Left) Store(HomeStock storage, long stackId, int itemId, long fromOwnerId, ISettings settings)
    {
        var result = storage.Move(stackId, fromOwnerId, StockWent.NoRoom(settings.Choice(Settings.StorageNoRoom)));
        var look = GameLooks.Item(itemId);
        var tags = storage.TagsOf(itemId);
        var tag = tags.Count > 0 ? storage.TagName(tags[0]) : "";
        var bagWhy = StockWent.BagWhy(result.Reason, tag, GameLanguage.IsChinese());

        return (StockWent.From(result, itemId, look?.Name ?? "", look?.Icon ?? "", bagWhy), result.Count(TaggedPut.Where.Waiting));
    }

    private static bool IsHome(TagManager? tags, AgentManager agents, Furniture furniture)
    {
        var map = furniture.MapConfigId;

        return furniture.IsShow && !furniture.IsDead && agents.IsHomeMap(map) && FloorTagConstants.IsMapPointUnlocked(tags, map) && AreaUnlockConstants.IsFurnitureAreaUnlocked(furniture);
    }

    /// <summary>Copies every field of a row onto another of the same table. Lists are shared, so a list we change is replaced.</summary>
    private static void CopyAll(object from, object to)
    {
        foreach (var property in to.GetType().GetProperties(Instance))
        {
            if (!property.Name.StartsWith("_", StringComparison.Ordinal) || !property.Name.EndsWith(Suffix, StringComparison.Ordinal)) continue;

            if (!property.CanRead || !property.CanWrite) continue;

            property.SetValue(to, property.GetValue(from));
        }
    }
}
