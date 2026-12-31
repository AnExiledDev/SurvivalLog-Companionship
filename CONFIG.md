# Companionship settings

Settings live in `BepInEx\config\com.dev.survivallog.companionship.cfg`, created the first time the game starts with the mod. Edit it while the game is closed, or change the settings in game on the Mod Manager's Mods screen or in her panel. Every setting applies right away. Delete the file to get the defaults back.

Lists of items are item ids split by commas, like `15026,15030`. Lists with amounts put a colon between the id and the amount, like `20302:4,2400:5`. In her panel, the + Add buttons pick items by name, so you don't need the ids there.

## MoveIn

| Setting | Default | What it does |
| --- | --- | --- |
| `When` | `AfterNeighborQuest` | When she moves in. `AfterNeighborQuest`: once you've helped your neighbor get back on their feet (day 35 or later), a popup asks if they can move in. If you say yes, their storyline ends in that run. If you say no, they still move in after the ending, as with `AfterEnding`. `AfterEnding`: she moves in when you pick casual play after the Girl Next Door or Companionship ending, and later runs don't get her. `FromStart`: she moves in on day 1 of every new run, as your character's neighbor. |

## Model

| Setting | Default | What it does |
| --- | --- | --- |
| `Model` | `Auto` | Which model she uses. `Auto`: the partner from the ending she moved in after, or your character's neighbor when she moves in before that. `GirlNextDoor` and `WageSlave` are made for people who live at home. `Student`, `WarehouseManager` and `Veteran` are the player models. `Town1` to `Town12` are people you meet outside, and they might be missing some animations at home. |

## Eating

| Setting | Default | What it does |
| --- | --- | --- |
| `Below` | `40` | She eats when her Satiety drops below this number. |
| `Order` | `CheapestFirst` | Which food she eats first. `CheapestFirst`: the food with the lowest trade value. `SpoilsSoonestFirst`: the food that will spoil first. `MostFillingFirst`: the food that gives the most Satiety. |
| `Tags` | `1020,1027,1002` | The storage tags she may take food from, as tag ids split by commas. She only eats food from storage with one of these tags. `1020` is Ready-to-Eat, `1027` is Snacks and `1002` is Dishes. She eats a cooked dish before anything else. |
| `Never` | `2526,2156` | Foods she never eats, even when they are in storage she may eat from. The default is Coffee and Dry Red Wine. |
| `LeaveDishes` | `2` | How many dishes she leaves for you. She won't eat a dish from storage when it would leave fewer than this. |
| `HotPot` | `true` | When `true`, she eats from the hot pot first when it has food in it. |
| `CookForHerself` | `true` | When `true`, she cooks something for herself when there is nothing she may eat. When `false`, she waits until there is. |

## Sleep

| Setting | Default | What it does |
| --- | --- | --- |
| `ShareBed` | `true` | When `true`, she sleeps on the other side of the double bed you use. With no double bed, she sleeps in any free bed, or wherever she can. |
| `NapBelow` | `30` | She takes a nap when her Stamina drops below this number. |

## Pastimes

| Setting | Default | What it does |
| --- | --- | --- |
| `Enabled` | `true` | When `true`, she finds something to do when no meal, sleep or chore is due, instead of standing still. |
| `Chance` | `70` | How often she walks somewhere to do something when she's free, in percent. The rest of the time she stretches, dances or sits on the floor right where she is, if those are on. |
| `Walk` | `true` | When `true`, she walks around the house. She keeps away from doors, beds and stairs. |
| `Rest` | `true` | When `true`, she takes a short nap on a free sofa or lounge chair. She never takes one you are using, and gets up when you want it. |
| `Window` | `true` | When `true`, she goes and looks out a window. |
| `Read` | `true` | When `true`, she reads a book at a bookshelf. It gives her nothing and doesn't use up your reads for the day. She steps aside when you want the shelf. |
| `Sit` | `true` | When `true`, she sits on a free sofa, chair or stool on her floor. She never takes one you are using, and gets up when you want it. |
| `Plants` | `true` | When `true`, she waters or picks at a plant or planter. It's only for show: your crops don't get watered or harvested. |
| `Art` | `true` | When `true`, she looks at a picture or a drawing board. |
| `Tidy` | `true` | When `true`, she cleans around cabinets, shelves, sinks and baths. It's only for show: nothing is moved or cleaned. |
| `Stretch` | `true` | When `true`, she stretches, or does yoga when there's a free yoga mat. |
| `Dance` | `true` | When `true`, she dances for a bit. |
| `SitOnFloor` | `true` | When `true`, she sits down on the floor for a while. |

## Storage

| Setting | Default | What it does |
| --- | --- | --- |
| `NoRoom` | `ShoppingBag` | What happens to something she makes or picks when no storage tagged for it has room. She only puts things in storage tagged for them. `ShoppingBag`: it goes in a shopping bag by the front door. `WaitForRoom`: she leaves that job until a tagged storage has room. |

## Toasts

| Setting | Default | What it does |
| --- | --- | --- |
| `Bag` | `true` | When `true`, a toast tells you when something she made or picked goes in a shopping bag, and why. |
| `NeedsYou` | `true` | When `true`, a toast tells you when she needs something from you, once for each thing. |
| `JobDone` | `false` | When `true`, a toast tells you each time she finishes a job. |

## Panel

| Setting | Default | What it does |
| --- | --- | --- |
| `Hotkey` | `None` | Key that opens and closes the Companionship panel. Unbound by default: the heart button in the HUD's tool column opens it. Set a key here to open it from the keyboard too. The key does nothing while you type. |
| `ShowButton` | `true` | When `true`, the heart button that opens the panel is in the HUD's tool column. Turn it off and set a hotkey to open the panel with a key only. |
| `ShowBadge` | `true` | When `true`, the heart button shows a count when she needs something from you. |

## Chore tabs

Each tab in her panel has its own section: `Farm`, `Animals`, `Repairs`, `Housework`, `Kitchen` and `Workshop`. Every one starts with the same two settings:

- `Enabled`: when `true`, she does the tab's jobs that are turned on. When `false`, she does none of them unless you ask for one.
- `Priority`: how soon the tab's jobs go, against the other tabs. `High` tabs go first, then `Normal` ones. `Low` tabs wait while `High` and `Normal` tabs have work.

Then each job has its own `Enabled` and settings. Jobs that use things up or can't be undone start off.

## Farm

| Setting | Default | What it does |
| --- | --- | --- |
| `Enabled` | `true` | Turns the Farm tab on or off. |
| `Priority` | `Normal` | How soon Farm jobs go against the other tabs. |
| `Water.Enabled` | `true` | When `true`, she waters every planter that hasn't been watered today. The game allows one watering a day for each planter. |
| `RemoveWeeds.Enabled` | `true` | When `true`, she pulls the weeds out of a planter. |
| `RemovePests.Enabled` | `true` | When `true`, she gets rid of the pests on a plant. |
| `Harvest.Enabled` | `true` | When `true`, she picks ripe crops. What she picks goes to storage tagged for it. |
| `Plant.Enabled` | `true` | When `true`, she plants a seed in an empty planter. She takes seeds from storage tagged for them. |
| `Plant.What` | `SameCropAgain` | What she plants. `SameCropAgain`: the crop the planter had last. `FromMyList`: the first seed from `Plant.List` that she has. |
| `Plant.List` | `15026,15030` | The seeds she plants when `Plant.What` is `FromMyList`, in order. The default is Tomato Seeds, then Corn Seeds. |
| `Plant.KeepAtLeast` | `1` | She doesn't plant a seed when it would leave fewer than this many of it in storage. |
| `Fertilize.Enabled` | `true` | When `true`, she puts fertilizer on a planter. She takes fertilizer from storage tagged for it. |
| `Fertilize.Which` | `CheapestFirst` | Which fertilizer she uses. `CheapestFirst`: the one with the lowest trade value. `BestFirst`: the best one she has. |
| `Fertilize.KeepAtLeast` | `2` | She doesn't use a fertilizer when it would leave fewer than this many of it in storage. |
| `TillSoil.Enabled` | `false` | When `true`, she resets a planter's soil. Off by default because it can't be undone. |
| `TillSoil.Which` | `OnlyEmptyOnes` | Which planters she resets. `OnlyEmptyOnes`: planters with nothing growing. `OnlyOnesIPick`: only the planters you pick in her panel. |
| `Compost.Enabled` | `true` | When `true`, she fills the Compost Bin and takes out the fertilizer. The fertilizer goes to storage tagged for it. |
| `Compost.UseSpoiled` | `true` | When `true`, she puts spoiled food in the Compost Bin. |
| `Compost.UseFresh` | `false` | When `true`, she puts fresh produce in the Compost Bin too. |

## Animals

| Setting | Default | What it does |
| --- | --- | --- |
| `Enabled` | `true` | Turns the Animals tab on or off. Every job on it starts off. |
| `Priority` | `Normal` | How soon Animals jobs go against the other tabs. |
| `CleanPens.Enabled` | `false` | When `true`, she cleans the manure out of the animal pens and empties the Manure Trough. Each pile of manure becomes one Basic Fertilizer in storage tagged for it. Off by default. |
| `CleanPens.When` | `SlightlyDirty` | When she cleans a pen. `AnyDung`: as soon as there is any manure. `SlightlyDirty`: when the pen's panel says Slightly Dirty. `VeryDirty`: when it says Very Dirty. |
| `CleanPens.TroughAt` | `80` | She also empties a pen's Manure Trough when it is this percent full. |
| `FeedPens.Enabled` | `false` | When `true`, she puts food in the Feeding Trough of the animal pens. She takes it from tagged storage and never uses spoiled food, polluted food or dishes. Off by default because it uses up food. |
| `FeedPens.Days` | `2` | She adds food when a pen has food for fewer days than this. |
| `FeedPens.Food` | `SpoilsSoonestFirst` | Which food she gives the animals. `SpoilsSoonestFirst`: the food that will spoil first. `CheapestFirst`: the food with the lowest trade value. |
| `FeedPens.FeedOnly` | `false` | When `true`, she only gives the animals feed made in the Feed Grinder, never other food. |
| `CollectEggs.Enabled` | `false` | When `true`, she collects the eggs from the animal pens and puts them in tagged storage. Off by default because eggs you want to hatch would be taken too. |
| `CollectEggs.Leave` | `0` | How many eggs she leaves in each pen, so they can hatch. |
| `CollectEggs.Down` | `true` | When `true`, she collects down from the pens too. |
| `TreatSick.Enabled` | `false` | When `true`, she gives sick animals medicine from tagged storage. Off by default because it uses up medicine. |
| `TreatSick.Which` | `AllSickness` | Which sickness she treats. `AllSickness`: Cold, Diarrhea and Plague. `PlagueOnly`: only Plague. |
| `DisinfectPens.Enabled` | `false` | When `true`, she disinfects the animal pens with Disinfectant Spray. One use lasts 3 days. Off by default because it uses up disinfectant. |
| `DisinfectPens.When` | `DirtyOrSick` | When she disinfects a pen. `DirtyOrSick`: when the pen is dirty or an animal in it is sick. `Always`: every time the last spray wears off. |
| `DisinfectPens.KeepAtLeast` | `0` | She doesn't spray a pen when storage has this many cans of Disinfectant Spray or fewer. |
| `RemoveDead.Enabled` | `false` | When `true`, she takes dead animals out of the pens and puts them in storage tagged for them. Off by default. |
| `TakeOutGrown.Enabled` | `false` | When `true`, she takes grown animals out of the pens alive and puts them in storage tagged for them. She never takes a sick animal or one you marked Keep. Off by default because it takes animals out of your pens. |
| `TakeOutGrown.Leave` | `2` | How many grown animals of each kind she leaves in a pen. Animals you marked Keep count too. |
| `TakeOutGrown.Newborns` | `false` | When `true`, she also takes out newborns the pen has no room for. They don't live long in storage, so put them in another pen soon. |
| `GrindFeed.Enabled` | `false` | When `true`, she grinds animal feed in the Feed Grinder and puts it in tagged storage. The ingredients come from storage tagged for food. Off by default because it uses up food. |
| `GrindFeed.Feed` | `MyAnimals` | Which feed she makes in the Feed Grinder: `MyAnimals` (what the animals in your pens eat), `PoultryFeed` (Poultry Feed), `CrackedSeedMix` (Cracked Seed Mix), `QuailFeed` (Quail Feed), `RabbitGrassCake` (Rabbit Grass Cake), `RodentChowCake` (Rodent Chow Cake), `OmnivoreBaitBall` (Omnivore Bait Ball), `FruityBait` (Fruity Bait), `FishFeed` (Fish Feed). |
| `GrindFeed.KeepReady` | `2` | She grinds more when tagged storage has less feed than this. With `MyAnimals`, she counts the feed for each pen. |
| `GrindFeed.Ingredients` | `8` | The most ingredients she puts in the Feed Grinder at a time. With more ingredients the feed is more filling, but it takes longer to grind. |

## Repairs

| Setting | Default | What it does |
| --- | --- | --- |
| `Enabled` | `true` | Turns the Repairs tab on or off. |
| `Priority` | `High` | How soon Repairs jobs go against the other tabs. |
| `FixDoor.Enabled` | `true` | When `true`, she fixes doors, using her Stamina. |
| `FixDoor.Below` | `60` | She fixes a door when its durability drops below this percent. |
| `RepairWindow.Enabled` | `true` | When `true`, she repairs windows. It costs her Stamina. |
| `RepairWindow.Below` | `60` | She repairs a window when its durability drops below this percent. |
| `Repair.Enabled` | `true` | When `true`, she repairs traps and barriers, like the Electric Trap, Mechanical Chainsaw, Sandbags and Spike Barrier. The game takes the materials from your home, the same as when you repair it. |
| `Repair.Below` | `50` | She repairs a trap or barrier when its durability drops below this percent. |
| `AdvancedRepair.Enabled` | `true` | When `true`, she uses Advanced Repair on badly damaged doors and windows. It uses a Door Repair Kit or a Window Repair Kit from your home. |
| `AdvancedRepair.Below` | `30` | She uses Advanced Repair when the durability drops below this percent. |
| `AdvancedRepair.KeepAtLeast` | `2` | She doesn't use Advanced Repair when it would leave your home with fewer than this many of that repair kit. |
| `RepairFixtures.Enabled` | `true` | When `true`, she fixes the workbench, the stairs and the entrance, once each, when she has what each fix needs. |
| `ReinforceDoor.Enabled` | `false` | When `true`, she reinforces doors, using 1 Scrap Metal for +50 max durability on a door. Off by default because it uses up Scrap Metal. |
| `ReinforceDoor.KeepAtLeast` | `4` | She doesn't reinforce a door when it would leave your home with fewer than this much Scrap Metal. |
| `ReinforceWindow.Enabled` | `false` | When `true`, she reinforces windows, using 1 Broken Glass for +50 max durability on a window. Off by default because it uses up Broken Glass. |
| `ReinforceWindow.KeepAtLeast` | `2` | She doesn't reinforce a window when it would leave your home with fewer than this much Broken Glass. |

## Housework

| Setting | Default | What it does |
| --- | --- | --- |
| `Enabled` | `true` | Turns the Housework tab on or off. |
| `Priority` | `Low` | How soon Housework jobs go against the other tabs. |
| `OrganizeBags.Enabled` | `true` | When `true`, she puts what's in the shopping bags by the front door into storage. She only uses storage tagged for each item, so anything with no tagged storage stays in the bag. |
| `TidyMagazines.Enabled` | `true` | When `true`, she tidies the Pile of Books. The game allows it once a day. |
| `LightStove.Enabled` | `true` | When `true`, she lights the Heating Stove when the room gets cold. |
| `LightStove.KeepAtLeast` | `Warm` | She lights the stove when the room is colder than this. These are the words the game shows for a room, from cold to warm: `SlightChill`, `Warm`, `Comfortable`. |
| `FuelGenerators.Enabled` | `false` | When `true`, she adds fuel to each generator that's running low. She only takes fuel from storage tagged Fuel, so books and notes never get burned. Off by default because fuel in a generator burns whenever it runs. |
| `FuelGenerators.HoursLeft` | `4` | She adds fuel when a generator has less than this many hours left. |
| `FuelGenerators.Which` | `CheapestFirst` | Which fuel she uses. `CheapestFirst`: the one with the lowest trade value. `MostHeatFirst`: the one that burns longest. |
| `ManualPower.Enabled` | `false` | When `true`, she makes power on the manual generator. Off by default because it costs her Stamina and Satiety. |
| `ManualPower.Below` | `10` | She only makes power by hand when the stored power is below this percent. |
| `FeedRatCages.Enabled` | `false` | When `true`, she keeps food in every rat cage so the rats keep making power. Off by default because it uses up food. |
| `FeedRatCages.Days` | `2` | She adds food when a cage has food for fewer days of power than this. The cage panel shows the days. |
| `FeedRatCages.Food` | `SpoilsSoonestFirst` | Which food she puts in the cages. `SpoilsSoonestFirst`: the food that will spoil first. `CheapestFirst`: the food with the lowest trade value. |
| `FeedRatCages.AddRats` | `true` | When `true`, she puts live rats in a cage's empty spots. |
| `UnloadDrones.Enabled` | `true` | When `true`, she empties the Drone Control Hub's cargo bay into tagged storage. A drone back from a trip only unloads into the bay when its load fits, and it can't trade again until it has. |

## Kitchen

| Setting | Default | What it does |
| --- | --- | --- |
| `Enabled` | `true` | Turns the Kitchen tab on or off. |
| `Priority` | `Normal` | How soon Kitchen jobs go against the other tabs. |
| `Cooking.Enabled` | `true` | When `true`, she cooks on a stove whenever storage tagged Dishes has fewer dishes than you set. She takes the ingredients from tagged food storage, and the dish goes to storage tagged Dishes. |
| `Cooking.KeepReady` | `2` | How many dishes she keeps ready in storage tagged Dishes. |
| `Cooking.BestFor` | `Satiety` | Which dish she cooks: the best one she can make for this stat. `Satiety`, `Stamina`, `Morale` or `Life`. |
| `Cooking.SpoilsSoonestFirst` | `true` | When `true`, she uses the ingredients that will spoil soonest first. |
| `CookHotPot.Enabled` | `false` | When `true`, she cooks a hot pot in the Electric Hot Pot. You both eat from it, a serving at a time, until it's empty. Off by default because it uses a lot of ingredients. |
| `Brewing.Enabled` | `false` | When `true`, she starts a brew in the Brewing Barrel. Off by default because it uses up ingredients for days. |
| `Brewing.BottleWhenDone` | `true` | When `true`, she bottles a brew as soon as it's done. What she bottles goes to storage tagged for it. |
| `Disinfect.Enabled` | `false` | When `true`, during the mold crisis she moves clean food off moldy spots and sprays the spots with Disinfectant Spray. Off by default because it uses up Disinfectant Spray. |
| `Disinfect.CleanFood` | `true` | When `true`, she cleans the moldy food too and moves it to storage with no mold. |

## Workshop

| Setting | Default | What it does |
| --- | --- | --- |
| `Enabled` | `true` | Turns the Workshop tab on or off. |
| `Priority` | `Low` | How soon Workshop jobs go against the other tabs. |
| `Craft.Enabled` | `true` | When `true`, she crafts at the Workbench or Tool Bench to keep things in stock. She takes the materials from storage tagged for them, and each thing she makes goes to storage tagged for it. |
| `Craft.KeepInStock` | `20302:4,2400:5,20330:1` | What she keeps in stock and how many of each. She crafts one when storage has fewer than that. The default is 4 Repair Parts, 5 Bandages and 1 Crowbar. |

## Uninstall

| Setting | Default | What it does |
| --- | --- | --- |
| `UninstallPrep` | `false` | Turn this on at home before you remove Companionship. She leaves the house and is taken out of the loaded save. Then save the game, quit to the menu, and delete `Companionship.dll` from `BepInEx/plugins`. |

## Diagnostics

| Setting | Default | What it does |
| --- | --- | --- |
| `LogToFile` | `false` | When `true`, what Companionship does is also written to `BepInEx\companionship.log`, which is kept between game starts. Turn it on when reporting a problem. |
