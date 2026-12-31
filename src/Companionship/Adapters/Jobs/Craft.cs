using System;
using System.Collections.Generic;
using System.Linq;
using Companionship.Core;
using ExiledToolkit;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using Il2CppIds = Il2CppSystem.Collections.Generic.List<long>;

namespace Companionship.Adapters.Jobs;

/// <summary>
/// Craft, button 37 on a workbench. The button opens the bench window, where the player puts materials on the bench
/// and presses make. ToolTableManager.StartProduction then looks the recipe up by exactly what is on the bench, checks
/// the player's stamina, takes it, and sets the bench to Making. When the time is up, TryCreateItem puts the products
/// in the bench's own bag and the bench waits until GetProduct sets it back to Idle. She does the same without the
/// window: she walks to a free bench, the mod puts the recipe's materials from tagged storage on it and starts it
/// under the farm mark (so the stamina is hers), and when it is done she takes the products to tagged storage.
/// </summary>
internal sealed class Craft : IChoreJob
{
    private const int Button = 37;
    private const int BenchRow = 7761002;
    private const int DoNothing = 2;
    private const string ItemWord = "item";
    private const string BenchWord = "bench";

    private readonly HomeStock _storage;
    private readonly ISettings _settings;
    private readonly Action<string> _log;
    private readonly Dictionary<long, int> _making = new();

    /// <summary>The benches a load stopped, and how many of each item on them are hers. Null until they have been counted.</summary>
    private readonly Dictionary<long, IReadOnlyDictionary<int, int>?> _stopped = new();

    private readonly Dictionary<string, CraftStart> _planned = new();
    private readonly Dictionary<IntPtr, IReadOnlyList<RecipeRow>> _recipes = new();

    public Craft(HomeStock storage, ISettings settings, Action<string> log)
    {
        _storage = storage;
        _settings = settings;
        _log = log;
    }

    public int ActionId => Button;

    /// <summary>
    /// Runs when home has loaded. The game has stopped every craft by then and left the materials on the bench, so she
    /// clears the benches the save marks as hers. The game never finishes those crafts, so they need no result hook.
    /// </summary>
    public void OnHomeLoaded()
    {
        try
        {
            FindHerBenches();
        }
        catch (Exception ex)
        {
            _log($"craft: finding the benches she was using failed: {ex}");
        }
    }

    private void FindHerBenches()
    {
        foreach (var benchId in _making.Keys) FarmHooks.UnmarkBench(benchId);

        _making.Clear();
        _stopped.Clear();

        var marks = GameCompanion.CraftTags();

        if (marks.Count == 0) return;

        GameCompanion.RemoveTags(marks);

        foreach (var (benchId, bench) in CraftMarks.Follow(marks, GameCompanion.NewId))
        {
            _making[benchId] = bench.ProductId;
            _stopped[benchId] = bench.Hers;
            GameCompanion.AddTag(CraftMarks.Of(benchId, bench));
        }

        if (GameFarm.Scene() is { } scene) CountHers(scene);

        _log($"craft: {_making.Count} of {marks.Count} benches she was using are here to clear");
    }

    /// <summary>
    /// Counts what is on each bench a load stopped, before you can put anything there, and keeps it in the save. From
    /// then on only that much is hers. A bench that shows nothing yet is counted at the next check.
    /// </summary>
    private void CountHers(FarmScene scene)
    {
        foreach (var benchId in _stopped.Where(bench => bench.Value == null).Select(bench => bench.Key).ToList())
        {
            var stacks = StacksOn(scene, benchId);

            if (stacks.Count > 0) KeepHers(benchId, CraftMarks.CountOf(stacks));
        }
    }

    private void KeepHers(long benchId, IReadOnlyDictionary<int, int> hers)
    {
        var old = CraftMarks.Of(benchId, new MarkedBench(_making[benchId], _stopped[benchId]));

        _stopped[benchId] = hers;
        GameCompanion.RemoveTags(new[] { old });
        GameCompanion.AddTag(CraftMarks.Of(benchId, new MarkedBench(_making[benchId], hers)));
    }

    /// <summary>What Keep in stock is short of now, in the list's order. The click menu's Craft what's low reads it.</summary>
    public IReadOnlyList<ItemCount> Low()
    {
        using var pass = HomePass.Open();

        if (GameFarm.Scene() is not { } scene) return Array.Empty<ItemCount>();

        return LowIn(scene, StorageCounts(scene));
    }

    public IReadOnlyList<JobCheck> Check(ISettings settings)
    {
        var checks = new List<JobCheck>();

        if (GameFarm.Scene() is not { } scene || scene.World._ToolTableManager is not { } tables) return checks;

        var benches = Benches(scene);

        if (benches.Count == 0) return checks;

        CountHers(scene);
        ForgetBenchesYouTook(scene, tables);

        foreach (var benchId in ReadyBenches(scene, tables)) checks.Add(ReadyCheck(scene, benchId));

        var have = StorageCounts(scene);
        var free = FreeBench(scene, tables, benches);
        var tired = Tired(scene, tables);

        foreach (var item in CraftPicks.ToMake(LowIn(scene, have), _making.Values.ToHashSet()))
        {
            checks.Add(ItemCheck(scene, tables, item, have, free, tired));
        }

        return checks;
    }

    public JobPlan? Plan(JobCheck check, ISettings settings)
    {
        if (GameFarm.Scene() is not { } scene || scene.World._ToolTableManager is not { } tables) return null;

        if (!GameFarm.EnsureRow(scene.Config, BenchRow, Button, DoNothing)) return null;

        if (GameFarm.TryId(check.Key, Button, BenchWord, out var readyId))
        {
            if (!IsReady(scene, tables, readyId)) return null;

            return new JobPlan(readyId, BenchRow) { OnArrive = () => GameFarm.Scene() is { } now && now.World._ToolTableManager is { } benches && IsReady(now, benches, readyId) };
        }

        if (!GameFarm.TryId(check.Key, Button, ItemWord, out var itemId) || Startable(scene, tables, (int)itemId) is not { } start) return null;

        _planned[check.Key] = start;

        return new JobPlan(start.BenchId, BenchRow) { OnArrive = () => GameFarm.Scene() is { } now && now.World._ToolTableManager is { } benches && IsStillStartable(now, benches, start) };
    }

    public JobOutcome Finish(JobCheck check, bool ranToEnd, ISettings settings)
    {
        var isChinese = GameLanguage.IsChinese();
        var start = _planned.Remove(check.Key, out var planned) ? planned : null;

        if (!ranToEnd || GameFarm.Scene() is not { } scene || scene.World._ToolTableManager is not { } tables) return Failed("");

        if (GameFarm.TryId(check.Key, Button, BenchWord, out var benchId)) return TakeOff(scene, tables, benchId, isChinese);

        if (start == null) return Failed("");

        return StartCraft(scene, tables, start, isChinese);
    }

    /// <summary>One recipe row with what it makes, read once per config table.</summary>
    private sealed record RecipeRow(CraftRecipe Recipe, Config_ProductionList Row, int Makes);

    /// <summary>The bench and recipe Plan picked for a low item.</summary>
    private sealed record CraftStart(long BenchId, int ProductId, RecipeRow Recipe);

    private static JobOutcome Failed(string why) => new(false, Array.Empty<WentEntry>(), why);

    // Check

    private JobCheck ReadyCheck(FarmScene scene, long benchId)
    {
        var name = _making.TryGetValue(benchId, out var productId) ? GameFarm.ItemName(productId) : "";
        var bench = scene.Agents.GetAgent(benchId)?.TryCast<Furniture>();
        var where = bench == null ? "" : GameFarm.FurnitureName(scene.Config, bench.AgentConfigId);

        if (_stopped.ContainsKey(benchId))
        {
            return new JobCheck(Button, GameFarm.Key(Button, BenchWord, benchId), JobState.Due, CraftTexts.ClearBench.Pick(scene.IsChinese), where, CraftTexts.Stopped.Pick(scene.IsChinese));
        }

        return new JobCheck(Button, GameFarm.Key(Button, BenchWord, benchId), JobState.Due, CraftTexts.TakeOff.Say(scene.IsChinese, name), where, CraftTexts.Ready.Pick(scene.IsChinese));
    }

    /// <summary>
    /// One low item. She can start it when an unlocked recipe has its materials in tagged storage, a bench is free and
    /// both of you have the stamina. Otherwise it waits, and it needs you when only you can change that.
    /// </summary>
    private JobCheck ItemCheck(FarmScene scene, ToolTableManager tables, ItemCount item, IReadOnlyDictionary<int, int> have, Furniture? free, CraftTired tired)
    {
        var isChinese = scene.IsChinese;
        var key = GameFarm.Key(Button, ItemWord, item.Id);
        var name = GameFarm.ItemName(item.Id);
        var stored = Count(have, item.Id) + Count(InBags(), item.Id);
        var recipe = Recipe(scene, tables, item.Id, have);
        var what = CraftTexts.What.Say(isChinese, name, recipe?.Makes ?? 1);
        var where = free == null ? "" : Where(scene, free, item.Id);

        if (!CanStore(item.Id)) return new JobCheck(Button, key, JobState.Waiting, what, where, HouseTexts.NoTaggedStorage.Pick(isChinese)) { NeedsYou = true };

        if (recipe == null) return new JobCheck(Button, key, JobState.Waiting, what, where, NoRecipeWhy(scene, tables, item.Id, have)) { NeedsYou = true };

        if (free == null) return new JobCheck(Button, key, JobState.Waiting, what, where, CraftTexts.NoBench.Pick(isChinese));

        if (tired == CraftTired.Her) return new JobCheck(Button, key, JobState.Waiting, what, where, CraftTexts.TooTired.Pick(isChinese));

        if (tired == CraftTired.You) return new JobCheck(Button, key, JobState.Waiting, what, where, CraftTexts.YouAreTired.Pick(isChinese)) { NeedsYou = true };

        var low = CraftTexts.Low.Say(isChinese, stored, stored + item.Count);

        if (!HasStorage(item.Id)) low = JoinTexts.Sentences(isChinese, new[] { low, HouseTexts.NoTaggedStorage.Pick(isChinese) });

        return new JobCheck(Button, key, JobState.Due, what, where, low);
    }

    private bool HasStorage(int itemId) => _storage.Rank(itemId).Count > 0;

    /// <summary>With Wait for room set and no storage tagged for it, the craft would stay on the bench, so she doesn't start it.</summary>
    private bool CanStore(int itemId) =>
        StockWent.HasPlace(HasStorage(itemId), _settings.Choice(Settings.StorageNoRoom));

    /// <summary>"Workbench, then Material Rack": where she makes it and where it goes.</summary>
    private string Where(FarmScene scene, Furniture bench, int itemId)
    {
        var benchName = GameFarm.FurnitureName(scene.Config, bench.AgentConfigId);
        var storageName = _storage.Rank(itemId).FirstOrDefault()?.Name ?? "";

        return storageName.Length == 0 ? benchName : CraftTexts.Then.Say(scene.IsChinese, benchName, storageName);
    }

    /// <summary>Why no recipe can be made: the game locks one that storage has the materials for, or none has them.</summary>
    private string NoRecipeWhy(FarmScene scene, ToolTableManager tables, int itemId, IReadOnlyDictionary<int, int> have)
    {
        var locked = Recipes(scene.Config)
            .Where(row => row.Recipe.ProductId == itemId && CraftPicks.HasAll(CraftPicks.Needs(row.Recipe.Materials), id => Count(have, id)))
            .OrderBy(row => row.Recipe.Id)
            .FirstOrDefault();

        if (locked == null) return CraftTexts.NoMaterials.Pick(scene.IsChinese);

        return CraftTexts.ForLock((int)tables.GetProductionCraftLockReason(locked.Row)).Pick(scene.IsChinese);
    }

    // Plan

    private CraftStart? Startable(FarmScene scene, ToolTableManager tables, int itemId)
    {
        var have = StorageCounts(scene);

        if (_making.ContainsValue(itemId) || !LowIn(scene, have).Any(item => item.Id == itemId)) return null;

        if (!CanStore(itemId)) return null;

        if (Tired(scene, tables) != CraftTired.None || FreeBench(scene, tables, Benches(scene)) is not { } bench) return null;

        return Recipe(scene, tables, itemId, have) is { } recipe ? new CraftStart(bench.InstanceId, itemId, recipe) : null;
    }

    private bool IsStillStartable(FarmScene scene, ToolTableManager tables, CraftStart start) =>
        IsFree(scene, tables, start.BenchId) && CraftPicks.HasAll(CraftPicks.Needs(start.Recipe.Recipe.Materials), id => GameFarm.Tagged(_storage, scene.Items, id));

    // Finish

    /// <summary>
    /// Puts the materials on the bench and starts it the way the bench window does. When the game doesn't start it,
    /// the materials go back to tagged storage.
    /// </summary>
    private JobOutcome StartCraft(FarmScene scene, ToolTableManager tables, CraftStart start, bool isChinese)
    {
        var needs = CraftPicks.Needs(start.Recipe.Recipe.Materials);
        var tired = Tired(scene, tables);

        if (!IsFree(scene, tables, start.BenchId)) return Failed(CraftTexts.NoBench.Pick(isChinese));

        if (!CraftPicks.HasAll(needs, id => GameFarm.Tagged(_storage, scene.Items, id))) return Failed(CraftTexts.NoMaterials.Pick(isChinese));

        if (tired != CraftTired.None) return Failed(TiredWhy(tired, isChinese));

        if (!PutOnBench(scene, start.BenchId, needs))
        {
            PutBack(scene, start.BenchId);

            return Failed(CraftTexts.BenchFull.Pick(isChinese));
        }

        var started = FarmHooks.StartHerBench(start.BenchId, () =>
        {
            StartBench(scene, tables, start.BenchId);

            return tables.GetToolTableState(start.BenchId) == HandMadeState.Making;
        });

        if (started)
        {
            _making[start.BenchId] = start.ProductId;
            GameCompanion.AddTag(CraftMarks.Of(start.BenchId, start.ProductId));

            return new JobOutcome(true, Array.Empty<WentEntry>(), "") { Detail = CraftTexts.Started.Say(isChinese, GameFarm.ItemName(start.ProductId)) };
        }

        var tiredNow = Tired(scene, tables);

        PutBack(scene, start.BenchId);

        return Failed(tiredNow == CraftTired.None ? CraftTexts.Failed.Pick(isChinese) : TiredWhy(tiredNow, isChinese));
    }

    /// <summary>
    /// Takes everything off a bench she finished and tells the game the bench is free again. From a bench a load
    /// stopped she takes only what is hers, and anything you put there stays. With Wait for room set,
    /// what no storage takes stays on the bench, and the bench stays hers until it is empty.
    /// </summary>
    private JobOutcome TakeOff(FarmScene scene, ToolTableManager tables, long benchId, bool isChinese)
    {
        if (!IsReady(scene, tables, benchId)) return Failed("");

        var went = new List<WentEntry>();
        var leftId = 0;

        var isStopped = _stopped.TryGetValue(benchId, out var hers);
        var before = StacksOn(scene, benchId);

        foreach (var stack in CraftMarks.ToTake(before, hers))
        {
            var isWhole = before.Any(whole => whole == stack);
            var (stored, left) = isWhole ? GameFarm.Store(_storage, stack.Id, stack.ItemId, benchId, _settings) : StorePart(scene, benchId, stack);

            went.AddRange(stored);

            if (left > 0) leftId = stack.ItemId;
        }

        if (isStopped && hers != null)
        {
            hers = CraftMarks.After(hers, CraftMarks.After(CraftMarks.CountOf(before), CraftMarks.CountOf(StacksOn(scene, benchId))));

            if (hers.Count > 0) KeepHers(benchId, hers);
        }

        if (leftId > 0) return new JobOutcome(false, went, FarmTexts.NoRoomFor.Say(isChinese, GameFarm.ItemName(leftId)));

        if (!isStopped) tables.GetProduct(benchId, false);

        Forget(benchId);

        return new JobOutcome(true, went, "");
    }

    /// <summary>
    /// Copies the exact amount of each material from tagged storage into the bench's bag, then takes it out of storage,
    /// the way the toolkit moves a part of a stack. The bench must hold the recipe and nothing else.
    /// </summary>
    private bool PutOnBench(FarmScene scene, long benchId, IReadOnlyDictionary<int, int> needs)
    {
        foreach (var (itemId, count) in needs)
        {
            if (MoveOnto(scene.Items, benchId, itemId, count) < count) return false;
        }

        return true;
    }

    private int MoveOnto(ItemManager items, long benchId, int itemId, int count)
    {
        var moved = 0;

        foreach (var place in GameFarm.PlacesWith(_storage, itemId))
        {
            foreach (var stackId in GameFarm.Stacks(items, place.OwnerId, itemId))
            {
                if (moved >= count) return moved;

                var want = Math.Min(count - moved, GameFarm.CountAt(items, stackId, place.OwnerId));

                if (want <= 0 || items.GetItemData(stackId) is not { } item) continue;

                var added = CopyPart(items, item, place.OwnerId, benchId, want);

                if (added == 0) return moved;

                moved += added;
            }
        }

        return moved;
    }

    /// <summary>Moves some of a stack: copies them to the other owner, then takes as many as it took out of the stack.</summary>
    private static int CopyPart(ItemManager items, ItemData item, long fromId, long toId, int count)
    {
        var itemId = item.ItemConfigId;
        var held = GameFarm.HeldCount(items, toId, itemId);

        items.TryAddItemToBag(toId, itemId, count, item.StartTime, item.TimeLeft, item.UseTimes, item.TimeScale, null, item.MaxUseTimes, item.InstanceVD, item.InstanceEffectEnd, item.OriginalTimeLeft, item.InstanceBurnValue, item.Polluted, item.IsMapPreset, item.NoPackage, true, item.InstanceWeight, item.AnimalState, item.Soaked);

        var added = Math.Max(0, GameFarm.HeldCount(items, toId, itemId) - held);

        if (added > 0) items.CostItem(fromId, item.InstanceId, added, true);

        return added;
    }

    /// <summary>
    /// Her part of a stack you added to goes to tagged storage. The rest stays on the bench, and so does what no storage
    /// has room for: a shopping bag only takes whole stacks.
    /// </summary>
    private (IReadOnlyList<WentEntry> Went, int Left) StorePart(FarmScene scene, long benchId, BenchStack part)
    {
        var look = GameLooks.Item(part.ItemId);
        var parts = new List<TaggedPut.Part>();
        var left = part.Count;

        foreach (var place in _storage.Rank(part.ItemId))
        {
            if (left <= 0 || scene.Items.GetItemData(part.Id) is not { } item) break;

            var added = CopyPart(scene.Items, item, benchId, place.OwnerId, left);

            if (added > 0) parts.Add(new TaggedPut.Part(TaggedPut.Where.Stored, added, place.OwnerId, place.Name));

            left -= added;
        }

        return (StockWent.From(new TaggedPut.Result(parts, TaggedPut.Reason.None), part.ItemId, look?.Name ?? "", look?.Icon ?? "", ""), left);
    }

    /// <summary>Puts what is on the bench back in tagged storage. A shopping bag takes what no storage does, so nothing is left on it.</summary>
    private void PutBack(FarmScene scene, long benchId)
    {
        foreach (var stack in GameFarm.AllStacks(scene.Items, benchId))
        {
            var result = _storage.Move(stack.InstanceId, benchId, TaggedPut.NoRoom.ShoppingBag);

            if (result.Count(TaggedPut.Where.Waiting) > 0) _log($"craft: {result.Count(TaggedPut.Where.Waiting)} of item {stack.ItemConfigId} stayed on bench {benchId}");
        }
    }

    /// <summary>Starts the bench under the farm mark, so the stamina the game takes from the player goes on her.</summary>
    private static void StartBench(FarmScene scene, ToolTableManager tables, long benchId)
    {
        var ids = new Il2CppIds();

        foreach (var stack in GameFarm.AllStacks(scene.Items, benchId)) ids.Add(stack.InstanceId);

        FarmHooks.Mark.Enter();

        try
        {
            tables.StartProduction(benchId, ids);
        }
        finally
        {
            FarmHooks.Mark.Leave();
        }
    }

    // Shared reads

    private IReadOnlyList<ItemCount> LowIn(FarmScene scene, IReadOnlyDictionary<int, int> have)
    {
        var bags = InBags();

        return StockCheck.Low(_settings.Counts(Settings.CraftKeepInStock), id => Count(have, id) + Count(bags, id));
    }

    /// <summary>
    /// How many are in the shopping bags. She puts a craft there when no tagged storage has room, so without them she
    /// would make more every time. Only the stock counts them, since she takes materials from tagged storage alone.
    /// </summary>
    private Dictionary<int, int> InBags() =>
        _storage.ShoppingBagStacks().GroupBy(stack => stack.ItemConfigId).ToDictionary(stacks => stacks.Key, stacks => stacks.Sum(stack => stack.Count));

    /// <summary>What tagged storage holds of every item Keep in stock or a recipe for it needs. Read once per call.</summary>
    private Dictionary<int, int> StorageCounts(FarmScene scene)
    {
        var have = new Dictionary<int, int>();
        var wants = _settings.Counts(Settings.CraftKeepInStock).Select(item => item.Id).ToHashSet();
        var ids = new HashSet<int>(wants);

        foreach (var row in Recipes(scene.Config).Where(row => wants.Contains(row.Recipe.ProductId))) ids.UnionWith(row.Recipe.Materials);

        foreach (var id in ids) have[id] = GameFarm.Tagged(_storage, scene.Items, id);

        return have;
    }

    private static int Count(IReadOnlyDictionary<int, int> have, int itemId) => have.TryGetValue(itemId, out var count) ? count : 0;

    /// <summary>The first recipe, by id, that makes the item, that the game lets you make, and that storage has the materials for.</summary>
    private RecipeRow? Recipe(FarmScene scene, ToolTableManager tables, int itemId, IReadOnlyDictionary<int, int> have)
    {
        var unlocked = Recipes(scene.Config)
            .Where(row => row.Recipe.ProductId == itemId && tables.GetProductionCraftLockReason(row.Row) == ProductionCraftLockReason.None)
            .ToList();
        var pick = CraftPicks.Recipe(unlocked.Select(row => row.Recipe), itemId, id => Count(have, id));

        return pick == null ? null : unlocked.First(row => row.Recipe.Id == pick.Id);
    }

    /// <summary>Every recipe this build can use: IsUseable and not blocked in this game mode.</summary>
    private IReadOnlyList<RecipeRow> Recipes(ConfigManager config)
    {
        if (config._Config_ProductionList_Dict is not { } table) return Array.Empty<RecipeRow>();

        if (_recipes.TryGetValue(table.Pointer, out var cached)) return cached;

        var rows = new List<RecipeRow>();

        foreach (var pair in table)
        {
            if (pair.Value is not { IsUseable: true } row || GameKey.IsRowBlockedInDemoTwo(row.DemoTwoMode)) continue;

            var products = ToList(row.ProductID);
            var materials = ToList(row.MaterialList);

            if (products.Count == 0 || products[0] <= 0) continue;

            rows.Add(new RecipeRow(new CraftRecipe(row.ID, products[0], materials), row, CraftPicks.Makes(products, products[0])));
        }

        _recipes[table.Pointer] = rows;

        return rows;
    }

    private static List<int> ToList(Il2CppSystem.Collections.Generic.List<int>? list)
    {
        var values = new List<int>();

        for (var i = 0; list != null && i < list.Count; i++) values.Add(list[i]);

        return values;
    }

    /// <summary>Every workbench at home whose button shows and can be pressed now.</summary>
    private static List<Furniture> Benches(FarmScene scene) =>
        GameFarm.HomeWith(scene, Button).Where(bench => GameFarm.Button(scene, bench, Button) is { IsLocked: false }).ToList();

    private Furniture? FreeBench(FarmScene scene, ToolTableManager tables, List<Furniture> benches) =>
        benches.FirstOrDefault(bench => IsFree(scene, tables, bench.InstanceId));

    /// <summary>A bench is free when it isn't making anything and nothing is on it, so the player isn't using it.</summary>
    private bool IsFree(FarmScene scene, ToolTableManager tables, long benchId) =>
        !_making.ContainsKey(benchId) && tables.GetToolTableState(benchId) == HandMadeState.Idle && GameFarm.AllStacks(scene.Items, benchId).Count == 0;

    private HerBenchNow BenchNow(FarmScene scene, ToolTableManager tables, long benchId)
    {
        if (!_making.ContainsKey(benchId)) return HerBenchNow.NotHers;

        var state = tables.GetToolTableState(benchId);

        return CraftMarks.Now(_stopped.TryGetValue(benchId, out var hers), FarmHooks.IsHerBench(benchId), state == HandMadeState.Idle, state == HandMadeState.Making, CraftMarks.ToTake(StacksOn(scene, benchId), hers).Count > 0);
    }

    private static List<BenchStack> StacksOn(FarmScene scene, long benchId) =>
        GameFarm.AllStacks(scene.Items, benchId).Select(stack => new BenchStack(stack.InstanceId, stack.ItemConfigId, stack.ItemCount)).ToList();

    private bool IsReady(FarmScene scene, ToolTableManager tables, long benchId) => BenchNow(scene, tables, benchId) == HerBenchNow.ToClear;

    private IEnumerable<long> ReadyBenches(FarmScene scene, ToolTableManager tables) => _making.Keys.Where(benchId => IsReady(scene, tables, benchId)).ToList();

    /// <summary>
    /// A bench of hers that you emptied or used stops being hers, so your next craft there gets its result window back.
    /// </summary>
    private void ForgetBenchesYouTook(FarmScene scene, ToolTableManager tables)
    {
        foreach (var benchId in _making.Keys.Where(benchId => BenchNow(scene, tables, benchId) == HerBenchNow.NotHers).ToList()) Forget(benchId);
    }

    private void Forget(long benchId)
    {
        _stopped.Remove(benchId, out var hers);

        if (_making.Remove(benchId, out var productId)) GameCompanion.RemoveTags(new[] { CraftMarks.Of(benchId, new MarkedBench(productId, hers)) });

        FarmHooks.UnmarkBench(benchId);
    }

    /// <summary>Her stamina against the craft's cost, and yours, because the game checks yours before it starts.</summary>
    private static CraftTired Tired(FarmScene scene, ToolTableManager tables)
    {
        var her = scene.Agents.GetAgent(GameCompanion.HerId) is { } agent ? HerStats.Read(agent)?.StaminaValue ?? 0f : 0f;

        tables.GetCraftStamina(out var yours, out var required);

        return CraftPicks.Tired(her, yours, required);
    }

    private static string TiredWhy(CraftTired tired, bool isChinese) =>
        tired == CraftTired.Her ? CraftTexts.TooTired.Pick(isChinese) : CraftTexts.YouAreTired.Pick(isChinese);
}
