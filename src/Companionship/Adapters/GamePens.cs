using System;
using System.Collections.Generic;
using System.Linq;
using Companionship.Core;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using GameCore.HotUpdate.StrangerTrade;
using UnityEngine;

namespace Companionship.Adapters;

/// <summary>A pen at home: a coop, cage, rat box or pond, with its animals and what its upgrades make of it.</summary>
internal sealed record Pen(HomeScene Scene, Furniture Furniture, HusbandryComponent Animals, Config_HusbandryFurniture Config)
{
    public long Id => Furniture.InstanceId;

    public string Name => GameHouse.Name(Scene, Furniture);

    public int Tidy => HusbandryRules.TidyTier(Animals.Dung, Config.Capacity);
}

/// <summary>Where an animal, egg or body taken out of a pen goes. BagWhy says why it is a shopping bag, "" for a storage.</summary>
internal sealed record PenTarget(long OwnerId, string Name, string BagWhy);

/// <summary>The game reads the Animals jobs share.</summary>
internal static class GamePens
{
    /// <summary>The pen's button. Its action only opens the pen's panel, so the jobs do their work in code.</summary>
    public const int PenButton = 1795;

    private const int GrinderButton = OwnJobs.GrindFeed;
    private const int RatCageButton = 1790;
    private const int DishesTag = 1002;
    private const int FeedCategory = 23;
    private const int ShoppingBagFurniture = 1024;
    private const int ShoppingBags = 2;

    private static IntPtr _animalTable;
    private static HashSet<int> _animals = new();

    public static IReadOnlyList<Pen> Pens(HomeScene scene) => GameHouse.WithButton(scene, PenButton).Select(furniture => PenOf(scene, furniture)).OfType<Pen>().ToList();

    public static Pen? Find(HomeScene scene, long id) => GameHouse.Find(scene, id, PenButton) is { } furniture ? PenOf(scene, furniture) : null;

    private static Pen? PenOf(HomeScene scene, Furniture furniture) =>
        AgentTools.GetAgentComponent<HusbandryComponent>(furniture) is { } animals && animals.GetConfig() is { } config ? new Pen(scene, furniture, animals, config) : null;

    public static IReadOnlyList<HusbandryAnimal> Living(Pen pen)
    {
        var found = new List<HusbandryAnimal>();
        var animals = pen.Animals.GetAnimals();

        for (var i = 0; animals != null && i < animals.Count; i++)
        {
            if (animals[i] is { } animal) found.Add(animal);
        }

        return found;
    }

    public static IReadOnlyList<HusbandryCorpse> Dead(Pen pen)
    {
        var found = new List<HusbandryCorpse>();
        var corpses = pen.Animals.GetCorpses();

        for (var i = 0; corpses != null && i < corpses.Count; i++)
        {
            if (corpses[i] is { } corpse) found.Add(corpse);
        }

        return found;
    }

    /// <summary>
    /// The storages she takes animal food from: any with tags that isn't a pen, a rat cage or a grinder. IsFood says it
    /// has a tag for raw food. Dishes stay for people.
    /// </summary>
    public static IEnumerable<(long OwnerId, bool IsFood)> FoodStorages(HomeScene scene, TaggedStorage storage)
    {
        foreach (var home in storage.Storages())
        {
            if (home.Tags.Count == 0 || IsAnimalFurniture(scene, home.FurnitureConfigId)) continue;

            // Taking food out of a stove or a barrel stops what is cooking or brewing in it.
            if (GameKitchen.IsStoveOrBarrel(scene.Agents, home.OwnerId)) continue;

            yield return (home.OwnerId, home.Tags.Any(tag => tag != DishesTag && PanelJson.FoodTags.Contains(tag)));
        }
    }

    /// <summary>The ground feeds this pen's trough takes that its animals eat.</summary>
    public static IReadOnlyList<int> FeedsFor(Pen pen)
    {
        var feeds = new List<int>();
        var kind = Furniture.HusbandryActiveKind(pen.Animals);
        var items = pen.Config.FeedItemIds;

        for (var i = 0; items != null && i < items.Count; i++)
        {
            if (GameFarm.ItemRow(pen.Scene.Config, items[i]) is { } row && HusbandryRules.IsTroughAccepted(pen.Config, row, kind)) feeds.Add(row.ID);
        }

        return feeds;
    }

    /// <summary>Animal feed, ground in the Feed Grinder.</summary>
    public static bool IsFeed(Config_Item row) => row.Category == FeedCategory;

    /// <summary>How much of a feed Feed the Animals could use now. Spoiled and polluted feed doesn't count.</summary>
    public static int FeedCount(HomeScene scene, TaggedStorage storage, int feed)
    {
        if (GameFarm.ItemRow(scene.Config, feed) is not { } row) return 0;

        return FoodStorages(scene, storage)
            .SelectMany(place => GameHouse.Held(scene.Items, place.OwnerId))
            .Where(item => item.ItemConfigId == feed && IsSpare(scene, item, row))
            .Sum(item => item.ItemCount);
    }

    /// <summary>
    /// Food she may give to animals or grind: not spoiled, not polluted, no dish, no animal alive or dead, and nothing a
    /// trade task asks for.
    /// </summary>
    public static bool IsSpare(HomeScene scene, ItemData item, Config_Item row)
    {
        if (item.Polluted || DaysLeft(scene, item, row) <= 0) return false;

        if (AnimalItems(scene.Config).Contains(row.ID) || GiveAwayRules.IsTaskItem(row.ID)) return false;

        return scene.World._CodexManager is not { } codex || !GameKitchen.IsDish(scene.Config, codex, row.ID);
    }

    public static float DaysLeft(HomeScene scene, ItemData item, Config_Item row) => ItemManager.GetRemainingShelfDays(row, item, scene.Now / 3600f);

    /// <summary>Moves a whole stack and says how many went. What moved is read from what stayed behind.</summary>
    public static int MoveInto(HomeScene scene, long itemId, long fromOwnerId, long toOwnerId)
    {
        var before = GameFarm.CountAt(scene.Items, itemId, fromOwnerId);

        if (before == 0) return 0;

        scene.Items.TryQuickMoveItem(itemId, fromOwnerId, toOwnerId, true);

        return before - GameFarm.CountAt(scene.Items, itemId, fromOwnerId);
    }

    /// <summary>
    /// The best storage tagged for the item with room for one more, else a shopping bag when the Storage setting says so.
    /// Null when nothing takes it, and why says so. The game shows the player a message when a take fails, so room is
    /// checked before each one.
    /// </summary>
    public static PenTarget? Target(HomeScene scene, TaggedStorage storage, int itemId, ISettings settings, out string why)
    {
        why = "";

        var hasStorage = false;

        foreach (var place in GameFarm.PlacesWith(storage, itemId))
        {
            if (scene.Agents.GetAgent(place.OwnerId)?.TryCast<Furniture>() is not { } furniture || IsAnimalFurniture(scene, furniture.AgentConfigId)) continue;

            hasStorage = true;

            if (HasRoom(scene, place.OwnerId, itemId)) return new PenTarget(place.OwnerId, place.Name, "");
        }

        why = (hasStorage ? HouseTexts.TaggedStorageFull : HouseTexts.NoTaggedStorage).Pick(scene.IsChinese);

        if (GameHouse.NoRoom(settings) != ExiledToolkit.TaggedPut.NoRoom.ShoppingBag || !scene.Agents.IsHomeMap(ExploreSearchStateManager.GetCurrentMapId())) return null;

        for (var box = 0; box < ShoppingBags; box++)
        {
            var bag = VehicleConfig.GetBoxOwnerId(box);

            if (EnsureShoppingBag(scene, box) && HasRoom(scene, bag, itemId)) return new PenTarget(bag, "", why);
        }

        return null;
    }

    /// <summary>Shows the player's screen what went in a shopping bag.</summary>
    public static void RefreshBags(HomeScene scene) => scene.Agents.GetLeadingRole()?.PushDoorBoxToRedux();

    public static WentEntry Went(PenTarget target, int itemId, int count)
    {
        var look = GameLooks.Item(itemId);

        return new WentEntry(0, "", 0, itemId, count, look?.Name ?? "", look?.Icon ?? "", target.Name, target.BagWhy);
    }

    private static bool HasRoom(HomeScene scene, long ownerId, int itemId) =>
        !ItemManager.IsBagCategoryBlocked(ownerId, itemId, true) && scene.Items.CanBagAcceptNewItem(ownerId, itemId, 1);

    private static bool EnsureShoppingBag(HomeScene scene, int box)
    {
        if (scene.Agents.FindDoorBoxFurniture(box) != null) return true;

        var role = scene.Agents.GetLeadingRole();
        var build = role == null ? null : AgentTools.GetAgentComponent<BuildComponent>(role);
        var position = role == null ? Vector3.zero : AgentTools.GetAgentComponent<TransformComponent>(role)?.Position ?? Vector3.zero;

        return build != null && build.CreateBagFurniture(ShoppingBagFurniture, position, true, box) != 0;
    }

    /// <summary>A pen, a rat cage or a Feed Grinder. What is in one is being eaten or ground.</summary>
    private static bool IsAnimalFurniture(HomeScene scene, int furnitureConfigId) =>
        scene.Config.Get_Config_Furniture(furnitureConfigId)?.FurnitureFunc is { } buttons && (buttons.Contains(PenButton) || buttons.Contains(GrinderButton) || buttons.Contains(RatCageButton));

    /// <summary>Every animal the game has a pen for, young, grown or dead, as items. Read once per config table.</summary>
    private static HashSet<int> AnimalItems(ConfigManager config)
    {
        if (config._Config_Husbandry_Dict is not { } table || table.Pointer == _animalTable) return _animals;

        var found = new HashSet<int>();

        foreach (var pair in table)
        {
            if (pair.Value is not { } row) continue;

            found.Add(row.BabyItemId);
            AddAll(row.ItemIds);
            AddAll(row.CorpseIds);
            AddAll(row.BabyItemIds);
            AddAll(row.BabyCorpseIds);
        }

        _animalTable = table.Pointer;
        _animals = found;

        return found;

        void AddAll(Il2CppSystem.Collections.Generic.List<int>? ids)
        {
            for (var i = 0; ids != null && i < ids.Count; i++) found.Add(ids[i]);
        }
    }
}
