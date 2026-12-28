# Stardew Tracker

A Windows desktop app that tracks what you still need to complete Stardew Valley. Built with C#, WPF and .NET 10.

The menu on the left has a section for each season, with checklists for fishing, farming, foraging and festivals. Each checklist starts with what is **Seasonal**. Things you can get all year, such as Chub or Seaweed, are below that under **Every season**. What doesn't depend on the season has sections of its own: mining, artifacts, animals, artisan goods, farm supplies like clay, wood and flour, festivals, rarecrows, and cooking.

A season shows everything to collect in it, whatever it is for, so you don't forget anything: bundles, collections, and **Cooking ingredients**. Those say which dishes they are for and how many it takes to make every dish once. Ingredients that don't depend on the season, such as milk, cheese and flour, are in Animals, Artisan goods and Farm supplies.

**Festivals** has what completing the game needs from the festivals, in the order of the year with the dates: rarecrows, recipes, a Stardrop, the fish of the Night Market, and what earns an achievement. Festivals without anything like that are left out: the Desert Festival, Trout Derby, Moonlight Jellies and Winter Star.

**Rarecrows** has all eight, including the four that don't come from a festival.

Seasons, places and weather are colored tags, with one color for each kind of place, such as ocean, river, lake, mines or desert. When a box has no room for all its places, the last tag says how many more there are, and pointing at the box shows them.

**Cooking** has every recipe, with what it is cooked from and how you learn it. Tick a dish when you have made it. Its ingredients then count as collected, unless you had counted them already.

The search bar at the top of the menu looks through every section at once, for items, ingredients, places and bundles. You can tick what it finds right there. Press **Ctrl+F** to start typing and **Esc** to go back.

Everything is split by where the items are needed, such as the Community Center, the raccoon's hut or the movie theater.

Every item is a box that shows where to get it, and for fish the weather and time of day. Bundles in the Community Center have a heading each, with how far along the whole bundle is.

Click the name of a bundle, or **see all** next to a collection, to see everything it takes in one place, with the season for each item. **Back** or **Esc** returns to where you were.

Click a box when you are done and it turns green. If more than one is needed, such as 15 of every crop, count them with **-** and **+**, or click the box to go straight to all of them. Boxes are sorted by where to get the item, and dishes by how you learn the recipe.

An item that you can get in several seasons is one entry: tick it in one season and it is ticked in the others.

## Saves

You can keep several saves, one for each farm, and switch between them at the top of the window. Your progress is saved every time you change something, in `%AppData%\StardewTracker\saves`. A save you delete moves to the `deleted` folder in there.

Some bundles take any few items, such as 5 of 9. Once you have ticked enough, the rest fade out and count as done.

## Scenery and Junimos

The seasons and Animals show a farm built from the buildings, trees, crops and animals in your own copy of the game. Without the game, and in the other sections, you see a scene painted for this app. To use a picture of your own, such as a screenshot of your farm, press **Scenery**. It opens in the folder where the game keeps the screenshots you take from its options menu. The app keeps a copy in `%AppData%\StardewTracker\scenery`.

The Junimos at the bottom hop when you finish something, or when you click them. They come from your own copy of the game, like the item icons. Without it, little sprouts drawn for this app take their place. Everything holds still while you use another window, or if animation effects are turned off in Windows.

## Item icons

The icons are read from your own copy of Stardew Valley, so the app doesn't include any of the game's art. It looks for the Steam and GOG versions by itself. If it can't find the game, use **Choose game folder**. Items without an icon show their first letter, including the few that Stardew 1.6 added, whose pictures are in a different file.

## Where the item list comes from

`src/StardewTracker.Core/Data/items.json` is made from the data of [stardew.app](https://github.com/communitycenter/stardew.app), an open-source tracker for Stardew Valley 1.6, used under its [MIT license](THIRD-PARTY-NOTICES.md). It has not been checked against the Stardew Valley Wiki.

- It covers the standard Community Center bundles, not the remixed ones.
- Three seasons were missing there and filled in by hand: Salmonberry (spring), Apple (fall) and Tea Leaves (all but winter).
- It only says where to find fish and museum items. Where to get everything else was written by hand, and so were the spots of a few fish.
- What Willy's boat, the obelisks, Pam's house and the Island Field Office need was also written by hand.
- The year and day that The Queen of Sauce first shows a recipe come from there too. The show repeats older recipes on Wednesdays.
- Ingredients of ingredients are included: a Fish Taco takes a Tortilla, so it counts one Corn. The extra Fried Egg and Maki Roll for the Chef's Bundle are not.
- The rarecrows and recipes sold at festivals, the Stardrop and the achievements are in that data too. Dates, and what it leaves out, come from guides: [festival calendar](https://www.destructoid.com/stardew-valley-festival-calendar-unique-items-from-each-festival/), [Fair](https://www.destructoid.com/complete-stardew-valley-fair-guide-how-to-get-star-tokens-and-rewards/), [Grange Display](https://gamerant.com/stardew-valley-fair-guide/), [Spirit's Eve](https://bisecthosting.com/blog/stardew-valley-spirits-eve-halloween-event-guide-haunted-maze-items), [Luau](https://shockbyte.com/blog/what-to-bring-to-the-stardew-valley-luau), [SquidFest](https://www.destructoid.com/stardew-valley-squidfest-guide/), [Night Market](https://www.bisecthosting.com/blog/stardew-valley-night-market-guide-schedule-activities) and [strawberries](https://www.destructoid.com/how-to-get-strawberries-in-stardew-valley/).
- The raccoon picks its requests at random from a list, so some boxes show the whole list.
- You can edit the file by hand. Changing an item's name, or the `for` or `part` of a need, loses its tick.

## Build it yourself

1. Install Visual Studio 2026 with the **.NET desktop development** workload.
2. Open `StardewTracker.slnx`.
3. Press **F5**.

Or, from a terminal: `dotnet run --project src/StardewTracker`
