# Changelog

## 0.4.2

- She now fills the Small and Large Brewing Stands from my new Brewing Expanded mod with the right amount of food. Before, she would put all your brewing food into a small one.
- Less work for the game each time she decides what to do. She used to look over your whole home up to four times per decision and read your kitchen and food storage several more times, which could cause stutters in a big home. Now she looks once.

## 0.4.0

- She has a lot more to do when she's free, so she no longer stands around. She now waters and tends the plants, looks at pictures, cleans around the furniture, stretches or does yoga, dances, and sits down on the floor.
- These are only for show. They don't water your crops, clean anything or use anything up.
- Each new pastime has its own switch under Pastimes in her panel: `Plants`, `Art`, `Tidy`, `Stretch`, `Dance` and `SitOnFloor`. They all start on.
- Changed: she now waits only a few game minutes between pastimes. Before, it was 10 to 40.
- Changed: `Chance` under Pastimes is now how often she walks somewhere for a pastime. The rest of the time she does one right where she is. Before, she stood still.
- Fixed a possible cause of constant lag: when furniture blocked her way to food, a bed or a chore, she tried again on every frame. She now waits a little longer after each failed try, and tries another place first.
- Less work for the game when she decides what to do next. It used to check the same storages and furniture many times over, which could cause stutters in a big home.
- Fixed you and her sleeping on top of each other when you share a double bed. You now each sleep on your own side.
- Fixed her skipping a chore for a game hour after you stopped it yourself.
- Fixed the Repairs tab showing repairs from another save after you loaded a different one.

## 0.3.2

- Now in Spanish too. This is a machine translation. For Spanish you need Exiled's Toolkit 0.53.1 or later.

## 0.3.1

- She can now look after your animals. There's a new Animals tab in her panel with eight jobs, and each one has its own switch and settings.
- All eight jobs start off. Turn on the ones you want in the Animals tab, or under `[Animals]` in the config.
- Clean the Pens (`CleanPens`): she cleans out the manure and empties the Manure Trough. You get the Basic Fertilizer in tagged storage.
- Feed the Animals (`FeedPens`): she fills the Feeding Trough when the food in it won't last as many days as you set. You can have her use only feed from the Feed Grinder.
- Collect Eggs and Down (`CollectEggs`): you can set how many eggs she leaves in each pen to hatch.
- Treat Sick Animals (`TreatSick`): she gives sick animals the right medicine, for every sickness or only Plague.
- Disinfect the Pens (`DisinfectPens`): she uses Disinfectant Spray when a pen is dirty or an animal is sick, or every time the last spray wears off.
- Remove Dead Animals (`RemoveDead`): she takes dead animals out of the pens and puts them in tagged storage.
- Take Out Grown Animals (`TakeOutGrown`): you set how many of each kind stay in the pen. She never takes a sick animal or one you marked Keep.
- Grind Animal Feed (`GrindFeed`): she keeps feed ready for the animals you have, or makes the one feed you pick. The Feed Grinder needs power.
- She takes food, medicine and spray only from tagged storage, and puts everything back in storage tagged for it. Today shows what she's missing under "Needs you".
- Changed: the mod now sends her harvest to tagged storage in a way that's much less likely to break when the game updates. Nothing changes in how she harvests.
- Works with Survival Log 1.3.26018.

## 0.2.1

- Fixed her standing still for too long when she had nothing to do. After a pastime she waited a whole game hour before the next one, every time. She now waits 10 to 40 game minutes, as she was meant to.
- When she decides to stand still for a bit, that wait is 10 to 40 game minutes too.
- If the pastime she picks has nowhere to go, like a walk with every spot blocked, she tries another one instead of standing there.
- To see her stand around less, raise `Chance` under Pastimes in the config.

## 0.2.0

- Her panel has a new look, with the game's icons. The menu is down the left side, with her stats, what she's doing and an on/off switch for each chore tab always in view.
- Today shows what she does next, what needs you and where things went side by side. Click a job in Up next to open its settings.
- A job's page shows its settings, what it uses, where the results go, when she does it next and what it made today.
- Today tells you when things are sitting in shopping bags, with a button to ask her to put them away.
- Settings shows how full each storage she uses is.
- Long lists draw a bit at a time as you scroll, and only the parts that changed are drawn again.
- The menu you get when you click her, and the list you pick a dish from, have the new look too.
- Needs Exiled's Toolkit 0.51.0 or newer.
- Made for Survival Log 1.3.25706.

## 0.1.20

- Fixed her never putting fertilizer on a planter. She always said there wasn't enough, even with fertilizer in storage tagged for it.
- When she can't fertilize because there's too little, "Needs you" now says how many the planter takes of one kind, how many you set her to keep, and how many tagged storage has.

## 0.1.19

- When the power is out, she can now cook on Kitchen Expanded's Professional Stove if its fuel backup is on and has fuel.

## 0.1.18

- She now sits on plain chairs and stools too, not only sofas and armchairs.
- When you pick Move on a seat she's on, she gets up right away.

## 0.1.17

- When she's free, she can now read a book at a bookshelf, or sit on a free sofa or armchair on her floor. Reading gives her nothing and doesn't use up your reads for the day.
- She steps aside when you go to use the shelf or seat she's using.
- New `[Pastimes]` settings `Read` and `Sit`, both on, on the Her tab under "When she's free".
- Fixed her cooking for herself over and over without eating when the dish was moved off her stove, by Cooking Hub for example. She now finds and eats her own dish anywhere at home. If her dish goes missing twice or she can't eat it, she waits 12 game hours before she cooks for herself again, or less if she eats something else.
- She won't cook a dish for herself that could turn out as something on her Never list.
- The Workshop tab now has the right name in Korean, Japanese and French.

## 0.1.16

- When she has nothing to do, she now walks around the house, naps on a free sofa or lounge chair, or looks out a window, instead of standing still. She doesn't do the same thing twice in a row, and stands still for a bit in between. A meal, sleep, a chore or anything you ask for comes first.
- She gets off a sofa or lounge chair when you go to use it.
- New `[Pastimes]` settings, on the Her tab under "When she's free": one switch for all of it, how often she does something, and a switch for each kind.
- Fixed her standing still next to a bed after you went to sleep in it, so you couldn't get to it. She now gets up, walks clear of the bed and finds another one or something else to do. If it was her night's sleep, she still gets it later.
- Fixed her waiting up to an hour before doing anything else after her sleep or nap was cut short.
- The Wooden Bed now counts as a double bed, so she can share it with you. So do the Memory Foam Bed, Heated Bed and Canopy Bed from Beds Expanded.

## 0.1.15

- Cleaned up the description of the `[MoveIn] When` setting.

## 0.1.14

- Your neighbor can now move in during a run. Once you've helped them get back on their feet (day 35 or later), a popup asks if they can move in with you. The girl moves in with the Wage Slave, and the man with the Student.
- If you say yes, their storyline ends in that run: no bridge and no neighbor ending. The popup says so before you pick. If you say no, the storyline goes on as usual.
- If you said no, the Her tab has a button to ask them again until the bridge starts.
- `[MoveIn] When` has a new choice for this, `AfterNeighborQuest`, and it's the default. If you already have the mod, your setting stays as it is, so pick "After helping your neighbor" on the Her tab to get it.

## 0.1.13

- Disinfect now checks how much spray there is first. She only moves food off mold she has the spray to clear.
- When a load or a trip stops her craft, she takes only her own things off the bench. What you put there stays.
- Fixed you and her ending up in one single bed. When you go to sleep in the bed she is in, she gets up and finds another one.
- The third double bed in the game now counts as a double bed, so she can share it with you.
- Keep in stock now tells you when no storage is tagged for an item. With `NoRoom` on `WaitForRoom`, she waits until you tag one.
- Fixed Compost showing as due when there is no room for the fertilizer. The panel now tells you.
- Fixed Light the Stove saying there is no fuel when the stove is full of it.
- Fixed four setting descriptions in CONFIG.md that didn't match the ones in game.
- The panel does less work while it is open.

## 0.1.12

- Made for Survival Log 1.2.25264.
- Fixed her cooking more and more dishes when the storage for them is full. Dishes in the shopping bags and on the stoves now count as ready.
- Fixed her crafting more of a Keep in stock item when the storage for it is full. What is in the shopping bags now counts.
- Fixed a craft you start on a workbench she used before. You now see it and its result, and she leaves it alone.
- Fixed harvesting with `NoRoom` on `WaitForRoom`. She now leaves a ripe plant until a storage has room for it, and the panel tells you.
- Bugs that drop while she clears pests now go to storage. They used to go in your bag.
- `Compost.UseFresh` now takes only what your plants give. It used to take cooked dishes and other food too.
- She no longer adds food to a brewing barrel you already put food in.
- She no longer feeds cooked dishes to the rats.
- Food she couldn't start cooking no longer stays in the stove when `NoRoom` is `WaitForRoom`.
- Spoiled dishes no longer count as ready.
- The Cook a Meal card now shows a dish that one of your ready stoves can cook.
- Fixed her skipping a night's sleep after you load an earlier save.
- With two double beds, she now goes to the one you are in.
- Fixed her sleeping or eating carrying on when you change her model or turn on `UninstallPrep`.
- She no longer tries to put the shopping bags away every hour when the storage is full. The panel tells you it is full.
- Fixed the panel opening on the main menu.
- Fixed the panel showing a setting she didn't accept, item names staying in the old language after you change it, and keys staying blocked after the game reloads its page.
- The Today tab is no longer drawn again each time her Satiety, Stamina or Morale changes, so it stops jumping while you use it.

## 0.1.11

- Now in Korean, Japanese, Russian and French too. These are machine translations. They need Exiled's Toolkit 0.47.0 or later.
- Fixed her not using a workbench again after you loaded a save or took a trip while she was crafting. The game stops the craft, and she now puts what's on the bench back in storage. A bench that got stuck this way before this version still has to be emptied by hand once.
- She no longer takes food out of a stove or a brewing barrel for a craft or the compost bin.

## 0.1.10

- Made for Survival Log 1.2.24806. Needs Exiled's Toolkit 0.39.0 or newer.
- Her panel no longer checks the game's web page every 2 seconds. When the game reloads that page, her panel comes back right away.

## 0.1.9

- Made for Survival Log 1.2.24510. Needs Exiled's Toolkit 0.39.0 or newer.
- In Chinese, the note under Right now when she has nothing to eat, and the uninstall note after "On.", no longer put a space between their sentences.

## 0.1.8

- Made for Survival Log 1.2.24510. Needs Exiled's Toolkit 0.39.0 or newer.
- Lines about one thing now read right, such as "1 thing in the bags" and "Food for 1 day".

## 0.1.7

- Made for Survival Log 1.2.24510. Needs Exiled's Toolkit 0.34.0 or newer.
- Cleaned up how the mod keeps its text, so it can be translated.
- Some English lines are clearer: "Only 5 hours of fuel left" when a generator runs low, "Food for only 2 days" for a hungry rat cage, and "starts cooking" or "starts brewing" where it said "starts it". The chore she's on is marked "Doing now", and the column for what's in storage reads "Have". The food order choices read "Cheapest food" and "Most filling food".
- In Chinese, lists of what she did last are split with 、, and a few lines lost a stray space.

## 0.1.6

- Fixed her putting too much food in a rat cage with the Large Feed Trough or Careful Feeding upgrade. The days of food she counts now match the cage's panel.
- She now naps on sofas and the recliner too. Since Survival Log 1.2 they have the same Nap as a bed.
- Made for Survival Log 1.2.24330.

## 0.1.5

- Made for Survival Log 1.2.24311.
- Items she moves to a workbench for a craft now stay soaked if they were soaked, and animals stay as they were.

## 0.1.4

- Fixed her standing around all day after you load a save or she moves in. Until the game gave her something to do, the mod counted her as busy, so she never started a meal, a nap or a chore.
- Fixed her waiting forever on a chore she was doing when you quit or left home. Loading in now ends that chore, and she moves on to the next one.
- When she waits, the log now says which of the game's actions she's waiting on.

## 0.1.3

- Fixed her doing nothing in casual play. A zombie wave is open most of the day there, and she stopped every chore while one was. Zombies stay outside and never touch her, so she now works right through waves.
- Removed the When settings. A job that's on now gets done as soon as it's needed. The removed settings are `[Farm] Water.When`, `RemoveWeeds.When`, `RemovePests.When` and `Harvest.When`, `[Housework] OrganizeBags.When` and `UnloadDrones.When`, and `[Kitchen] CookHotPot.When`. They do nothing now, and you can delete them from your config file.

## 0.1.2

- Fixed her panel and click menu not taking clicks over the world. Every click now goes to the panel while it's open, and it shuts when you leave home.
- Fixed clicking her doing nothing.
- Fixed her standing around when the mod lost track of her after a load. The mod now finds her again each time she thinks, so her chores, meals and sleep carry on.
- The log now says why she's waiting when she has nothing to do, once each time that changes.

## 0.1.1

- Fixed your workbench not laying out recipes after she started a craft on another bench. Crafting Hub's queue stopped with "The game did not lay out the materials" for the same reason.

## 0.1.0

- First release.
- A companion moves into your home when you keep playing after the Girl Next Door or Companionship ending. To have her move in on day 1 of every run, set `[MoveIn] When` to `FromStart`.
- She eats, sleeps, naps and uses the toilet on her own. At night she shares the double bed you use. She can't be hurt, and zombies and disasters leave her alone.
- She does chores on her own across five tabs: Farm, Repairs, Housework, Kitchen and Workshop. Each tab and each job has its own on/off and settings, and jobs that use things up or can't be undone start off.
- Her panel opens from the heart button in the tool column. It shows what she's doing, what's up next, what she needs from you and where everything she made went.
- Click her for quick jobs: Cook a Meal, Take a break, and Repair now, Harvest now, Craft what's low or Put the shopping bags away when there's something to do.
- She only puts things in storage tagged for them. When none has room, they go in a shopping bag by the front door, or she waits for room, as you set.
- `[Uninstall] UninstallPrep` takes her out of the save so you can remove the mod.
- Made for Survival Log 1.1.21671.
