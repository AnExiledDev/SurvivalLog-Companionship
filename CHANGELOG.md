# Changelog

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
- With `[MoveIn] When` set to `FromStart`, she no longer moves in when you play as the Kitten.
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
