using System;
using System.Collections.Generic;
using System.Linq;
using Companionship.Core;
using ExiledToolkit;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using Il2CppCounts = Il2CppSystem.Collections.Generic.Dictionary<int, int>;

namespace Companionship.Adapters;

/// <summary>The game objects one Check, Plan or OnArrive reads, taken once.</summary>
internal sealed record HomeScene(BattleLogicWorld World, ConfigManager Config, AgentManager Agents, ItemManager Items, WorldStateType Chapter, int Now, bool IsChinese);

/// <summary>
/// The home reads every Repairs and Housework job shares: the furniture in the home with a button, how that button
/// stands, names, what a storage holds, and what a tagged storage move says about where things went.
/// </summary>
internal static class GameHouse
{
    /// <summary>The Fuel storage tag (Config_FurnitureTag 1013). Light the Stove and Fuel the Generators take fuel only from storage with it.</summary>
    public const int FuelTag = 1013;

    public static HomeScene? Scene()
    {
        var world = GameSingleton.Existing<BattleLogicWorld>();
        var config = GameSingleton.Existing<ConfigManager>();
        var agents = world?._AgentManager;
        var items = world?._ItemManager;

        if (world == null || config == null || agents == null || items == null) return null;

        var chapter = world._GameTimeManager?.WorldStateType ?? WorldStateType.PostDisaster;
        var now = world._GameTimeManager?.GetTotalSeconds() ?? 0;

        return new HomeScene(world, config, agents, items, chapter, now, GameLanguage.IsChinese());
    }

    /// <summary>Every furniture that is out in the home and has one of the buttons.</summary>
    public static IReadOnlyList<Furniture> WithButton(HomeScene scene, params int[] buttons)
    {
        var found = new List<Furniture>();
        var furnitures = HomePass.Furniture(scene.Agents);

        for (var i = 0; i < furnitures.Count; i++)
        {
            if (HasAny(scene, furnitures[i], buttons)) found.Add(furnitures[i]);
        }

        return found;
    }

    /// <summary>A plain loop, since this runs for every furniture in the world on every think.</summary>
    private static bool HasAny(HomeScene scene, Furniture furniture, int[] buttons)
    {
        foreach (var button in buttons)
        {
            if (IsHome(scene, furniture, button)) return true;
        }

        return false;
    }

    /// <summary>The furniture with this id while it is still out in the home with the button, else null.</summary>
    public static Furniture? Find(HomeScene scene, long furnitureId, int button)
    {
        var furniture = scene.Agents.GetAgent(furnitureId)?.TryCast<Furniture>();

        return furniture != null && IsHome(scene, furniture, button) ? furniture : null;
    }

    /// <summary>
    /// The button the way the furniture's menu builds it (Furniture.BuildBtnDataList), null when the menu hides it.
    /// The stamina check is the player's, so it is skipped.
    /// </summary>
    public static ButtonState? Button(HomeScene scene, Furniture furniture, int button)
    {
        if (!furniture.IsFurnitureFuncVisible(button, scene.Chapter)) return null;

        var used = AgentTools.GetAgentComponent<FurnitureFuncCDComponent>(furniture);
        var cooldowns = used?.GetCDDict() ?? new Il2CppCounts();
        var daily = used?.GetDailyUsageDict() ?? new Il2CppCounts();
        var data = furniture.BuildSingleBtnData(0, button, cooldowns, daily, scene.Now, true);

        if (data == null || !data.IsVisible) return null;

        return new ButtonState(data.IsLocked, string.IsNullOrWhiteSpace(data.LockTipText) ? "" : data.LockTipText);
    }

    /// <summary>The first of the buttons the menu shows, with how it stands, or null when it shows none.</summary>
    public static (int Button, ButtonState State)? FirstShown(HomeScene scene, Furniture furniture, IReadOnlyList<int> buttons)
    {
        foreach (var button in buttons)
        {
            if (!HasButton(scene, furniture, button)) continue;

            if (Button(scene, furniture, button) is { } state) return (button, state);
        }

        return null;
    }

    public static string Name(HomeScene scene, Furniture furniture) =>
        GameNames.Translate(scene.Config, scene.Config.Get_Config_Furniture(furniture.AgentConfigId)?.Name) ?? "";

    public static string ButtonName(HomeScene scene, int button) =>
        GameNames.Translate(scene.Config, scene.Config.Get_Config_FurnitureFunc(button)?.BtnName) ?? "";

    public static string ItemName(int itemConfigId) => GameLooks.Item(itemConfigId)?.Name ?? "";

    /// <summary>A check's Key: the job, what kind of thing, and its furniture id.</summary>
    public static string Key(int actionId, string kind, long furnitureId) => $"{actionId}:{kind}:{furnitureId}";

    /// <summary>The furniture id at the end of a Key made by <see cref="Key"/>.</summary>
    public static bool TryId(string key, int actionId, string kind, out long furnitureId)
    {
        var start = $"{actionId}:{kind}:";

        furnitureId = 0;

        return key.StartsWith(start, StringComparison.Ordinal) && long.TryParse(key.Substring(start.Length), out furnitureId);
    }

    /// <summary>The stacks an owner (a storage, a bag, a cage) really holds. A pooled item can sit in a list it no longer belongs to.</summary>
    public static IReadOnlyList<ItemData> Held(ItemManager items, long ownerId)
    {
        var held = new List<ItemData>();
        var list = items.GetItemDataList(ownerId);

        for (var i = 0; list != null && i < list.Count; i++)
        {
            if (list[i] is { } item && item.OwnerId == ownerId && item.ItemCount > 0) held.Add(item);
        }

        return held;
    }

    /// <summary>The home storages with the tag, by owner id.</summary>
    public static IReadOnlyList<long> StoragesTagged(HomeStock storage, int tagId) =>
        storage.Storages().Where(home => home.Tags.Contains(tagId)).Select(home => home.OwnerId).ToList();

    /// <summary>
    /// Fuel the way the stove and generator panels take it (Furniture.OnFuelGeneratorFuelAdd): burnable, burns for some
    /// time, and not an item a trade task asks for.
    /// </summary>
    public static IReadOnlyList<FuelStack> Fuel(HomeScene scene, HomeStock storage)
    {
        var stacks = new List<FuelStack>();

        foreach (var owner in StoragesTagged(storage, FuelTag))
        {
            foreach (var item in Held(scene.Items, owner))
            {
                var row = scene.Config.Get_Config_Item(item.ItemConfigId);

                if (row == null || !row.Burnable || row.BurnValue <= 0 || GameCore.HotUpdate.StrangerTrade.GiveAwayRules.IsTaskItem(row.ID)) continue;

                stacks.Add(new FuelStack(item.InstanceId, owner, item.ItemConfigId, item.ItemCount, row.TradeValue, row.BurnValue));
            }
        }

        return stacks;
    }

    /// <summary>The cfg's "what to do with what has no room" as the Toolkit's choice.</summary>
    public static TaggedPut.NoRoom NoRoom(ISettings settings) =>
        settings.Choice(Settings.StorageNoRoom) == "WaitForRoom" ? TaggedPut.NoRoom.WaitForRoom : TaggedPut.NoRoom.ShoppingBag;

    /// <summary>What a tagged storage move put where, for Where things went. Whatever is still waiting moved nowhere and isn't listed.</summary>
    public static IEnumerable<WentEntry> Went(TaggedPut.Result result, int itemConfigId, bool isChinese)
    {
        var look = GameLooks.Item(itemConfigId);
        var name = look?.Name ?? "";
        var icon = look?.Icon ?? "";

        foreach (var part in result.Parts)
        {
            if (part.Count <= 0) continue;

            if (part.Where == TaggedPut.Where.Stored) yield return new WentEntry(0, "", 0, itemConfigId, part.Count, name, icon, part.Name, "");
            else if (part.Where == TaggedPut.Where.ShoppingBag) yield return new WentEntry(0, "", 0, itemConfigId, part.Count, name, icon, "", Why(result.Reason, isChinese));
        }
    }

    /// <summary>Why a move left things out of tagged storage, "" when nothing did.</summary>
    public static string Why(TaggedPut.Reason reason, bool isChinese) => reason switch
    {
        TaggedPut.Reason.NoTaggedStorage => HouseTexts.NoTaggedStorage.Pick(isChinese),
        TaggedPut.Reason.TaggedStorageFull => HouseTexts.TaggedStorageFull.Pick(isChinese),
        TaggedPut.Reason.NotReady => HerTexts.Error.Pick(isChinese),
        _ => "",
    };

    /// <summary>A furniture out in the home with the button on its furniture row.</summary>
    private static bool IsHome(HomeScene scene, Furniture furniture, int button) =>
        HasButton(scene, furniture, button) && furniture.IsShow && !furniture.IsDead && scene.Agents.IsHomeMap(furniture.MapConfigId);

    private static bool HasButton(HomeScene scene, Furniture furniture, int button) =>
        HomePass.HasButton(scene.Config, furniture.AgentConfigId, button);
}
