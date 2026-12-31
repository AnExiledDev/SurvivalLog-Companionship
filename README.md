# Companionship

Once you've helped the neighbor across the street get back on their feet, they can move into your home. She eats, sleeps and looks after herself, and she does the chores on her own: the farm, the animals, repairs, housework, cooking and crafting. Everything she makes, picks or moves goes into the storage tagged for it.

Press the heart button in the tool column on the left of the screen to open her panel. You can also set a key for it (`[Panel] Hotkey`), which is unbound by default. Click her to ask for something right away, like Cook a Meal.

When your neighbor is ready (day 35 or later), a popup asks if they can move in. **If you say yes, their storyline ends in that run**: no bridge and no neighbor ending. The girl moves in with the Wage Slave, and the man with the Student. This page says "she" for both.

If you say no, the storyline goes on, and they move in when you pick casual play after that ending. You can also change your mind from the Her tab in the panel until the bridge starts. To have her move in only after an ending, set `[MoveIn] When` to `AfterEnding`. To have her from day 1, or if your character has no neighbor to help, set it to `FromStart`.

## Features

- **She lives with you**: she walks around the home, eats when she's hungry, naps in a bed or on a sofa when she's tired and uses the toilet. At night she shares the double bed you use, or takes any free bed. She can't be hurt, and zombies and disasters leave her alone.
- **When she's free**: with nothing to do, she finds something. She walks around the house, naps on a free sofa, sits on a free sofa, chair or stool, reads at a bookshelf, looks out a window, fusses over the plants, looks at pictures, cleans around the furniture, stretches or does yoga, dances, or sits down on the floor. She gets up from a seat or away from a shelf when you want it, and out of a bed you go to sleep in. You can turn each one off in her panel.
- **She eats what you let her**: she only takes food from storage with the tags you pick, Ready-to-Eat and Snacks at first. She never eats a food you tell her not to, and she leaves as many dishes for you as you set. When there's nothing she may eat, she cooks for herself.
- **Chores on her own**: six tabs of chores, each with its own on/off and priority. Every job on a tab has its own on/off and settings. Jobs that use things up or can't be undone start off.
- **Looks after your animals**: she can clean and disinfect the pens, feed the animals, collect eggs and down, treat sick animals, take out dead or grown ones and grind feed. These jobs all start off. Turn on the ones you want in the Animals tab.
- **Click her for quick jobs**: Cook a Meal shows the best dish she can make right now for Satiety, Stamina, Morale and Life. Repair now, Harvest now, Craft what's low and Put the shopping bags away show up when there's something to do.
- **Pause chores**: Take a break on her click menu, or Pause chores in her panel for 2 hours, until tomorrow or until you say. She still eats and sleeps.
- **Up next**: what she'll do next, in order. Move a job to the front with Do it next, or skip it for the rest of the day.
- **Needs you**: what she's waiting on that only you can fix, like no planks for a repair or a full storage. The heart button shows how many.
- **Where things went**: what she made, picked or moved today, and which storage it went to.
- **Tagged storage only**: she only puts things in storage tagged for them. When none has room, she leaves it in a shopping bag by the front door or waits for room, as you set.
- **Her model**: she looks like your partner from the ending, or your character's neighbor when she moves in before that. You can pick another model in her panel.

## Uninstall

1. With your save loaded, turn on `[Uninstall] UninstallPrep`. In her panel's Settings tab it's called "Get the save ready to remove the mod". It's also on the Mod Manager's Mods screen and in the cfg file. She leaves the house and is taken out of the save. If you're away from home, she leaves when you get back, so go home before you save.
2. Save the game, then quit to the menu.
3. Delete `Companionship.dll` from the `BepInEx\plugins` folder.

Anything she made stays in your storage.

Works in English, Chinese, Korean, Japanese, Russian, French and Spanish. Korean, Japanese, Russian, French and Spanish are machine translations. The game has no French pack, so to get French, pick it in the Toolkit's `Language` setting.

## Requirements

- Survival Log 1.3.26018.
- BepInEx for Survival Log.
- Exiled's Toolkit 0.51.0 or newer. Companionship does not load without it.
- Optional: [Mod Manager](https://www.nexusmods.com/survivallog/mods/73). With it, you can change every setting in game on its Mods screen and see what each one does. Without it, use her panel or edit the config file.

## Install

1. Install the [BepInEx Pack for Survival Log](https://www.nexusmods.com/survivallog/mods/12) (if no other mods were installed before, start the game once so BepInEx finishes setup, then quit).
2. Install Exiled's Toolkit 0.51.0 or newer. Download `ExiledToolkit-x.y.z.zip` from [its latest release](https://github.com/AnExiledDev/SurvivalLog-ExiledToolkit/releases/latest) or from [Nexus Mods](https://www.nexusmods.com/survivallog/mods/61), and extract it into the game folder (the folder with `SurvivalLog.exe`).
3. Download `Companionship-x.y.z.zip` from the [latest release](https://github.com/AnExiledDev/SurvivalLog-Companionship/releases/latest).
4. Extract the zip into the game folder. It holds a `BepInEx` folder, so the DLL lands in the right place. When asked, merge the folders. The result should be:
   `C:\Program Files (x86)\Steam\steamapps\common\Survival Log\BepInEx\plugins\Companionship.dll`

## Settings

Every setting is in her panel, on the Mod Manager's Mods screen and in `BepInEx\config\com.dev.survivallog.companionship.cfg`. [CONFIG.md](CONFIG.md) lists them all.

## Known issues

None known.

## Feedback and bug reports

Found a bug or have an idea? Come say hi in the [unofficial modding Discord for Survival Log](https://discord.gg/pDrQtqbZgb). You can also post in the Posts tab of the mod's Nexus Mods page. When reporting a bug, attach `BepInEx\LogOutput.log` and, if you turned on `LogToFile`, `BepInEx\companionship.log`.

To reach me directly, message `exiled.dev` on Discord. You can find me in the [unofficial modding Discord](https://discord.gg/pDrQtqbZgb) and the [official Survival Log Discord](https://discord.gg/MZGg4gQAUe). I'm also on X as [@AnExiledDev](https://x.com/AnExiledDev).

Check out my [Survival Log wiki](https://sldb.core-directive.com/en/) for items, crafting, maps and more.

## License

MIT. See [LICENSE](LICENSE).
