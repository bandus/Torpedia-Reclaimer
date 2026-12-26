# Torpedia Reclaimer

Adds the **Reclaimer**, a powered shredder that breaks crafted items back down and gives you part of what they were made of.

## How to use it

1. Build a Reclaimer (2x2). It costs 8 Steel, 4 Steel Screws and 5 Copper Wire, and draws 2 kW idle, 10 kW working.
2. Right-click an item on your vessel, on the floor or in storage, and choose **Reclaim**. A free crew member carries it over. Choose **Cancel reclaim** to change your mind before it goes in.
3. A crew member with Salvage work turned on operates the machine. What comes back drops beside it and is put away as usual.

You can also have someone pick an item up, then right-click the machine and choose **Reclaim**.

## What you get back

- The item's direct ingredients: a Hard Suit gives back Alloys, Plastic, Steel Screws and Steel, not ore.
- **40%** of each at Salvage level 0, 1% more for each level, up to **60%** at level 20.
- When the amount isn't a whole number, the leftover fraction becomes your chance of getting one more. For example, 50% of 15 Steel is 7.5, so you always get 7 and have a 50% chance of an 8th. Items made from only one or two materials, like a Hammer, can sometimes give back nothing.
- Items made in batches go in as batches: Steel Screws are made 5 at a time, so the machine shreds 5 at a time. What does not fill a batch is put back out, and a stack too small for one batch says *Reclaim (needs at least 5)*.
- Shredding takes half as long as crafting the item, less with a skilled operator.

## What it takes

Anything made at a crafting bench: gear, ammunition and materials. Not food, and not what is made at the Alchemy Table.

## Good to know

- It only shreds what you choose. Items being worn, carried or used by another machine cannot be marked.
- Bags and loaded weapons have to be emptied first: until then the menu says *Reclaim (empty it first)*. If something is put in a bag that is already marked, the order is cancelled.
- Oxygen or charge left in an item is lost.
- It holds 6 items or stacks. Marked items wait where they are until there is room.
- Your own built structures already give back their full cost through the game's Deconstruct, so the Reclaimer does not take them.
- Before removing the mod, empty and deconstruct any Reclaimer you have built. Otherwise the machine will be missing the next time you load the save.

## Needs

[TorpediaML](https://github.com/TorpediaML/TorpediaML) 0.6.0 or newer.

## Credits

The artwork is original, drawn for this mod. The working sound is made from two public domain (CC0) recordings on Freesound, with thanks:
[FACTORY_Industrial Shredder](https://freesound.org/people/nicoproson/sounds/679018/) by nicoproson and
[S31-39 Garbage disposal grinding hard objects](https://freesound.org/people/craigsmith/sounds/675533/) by craigsmith.

## Install

Put the `Reclaimer` folder into `Documents\My Games\Torpedia\Mods`, so that you have `Documents\My Games\Torpedia\Mods\Reclaimer\mod.toml`. Start the game with `TorpediaML.exe` and enable Torpedia Reclaimer in the mod list. It can be added to an existing save.

## Building from source

You need the .NET 10 SDK, the game's `Torpedia.dll` and `Brutal.*.dll` files, and `TorpediaML.Loader.dll` and `0Harmony.dll` from your TorpediaML folder. Copy them into `lib\game` and `lib\loader`, or set `GameAssemblies` and `LoaderFolder` in a `Local.props` file next to this README.

- `dotnet run --project tests` runs the checks for the amounts. They need no game files.
- `dotnet build src -c Release` writes `TorpediaReclaimer.dll` into `mod\Code`.
- `python tools/make_data.py` writes `mod\Data\Reclaimer.xml`. Change the data there, not in the XML.

## Licence

MIT. See [LICENSE](LICENSE).
