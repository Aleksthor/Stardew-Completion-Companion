# Stardew Tracker

A Windows desktop app that tracks what you still need to complete Stardew Valley. Built with C#, WPF and .NET 10.

There is a tab for each season and one for everything that isn't tied to a season. Inside each are checklists for fishing, farming, mining and foraging, split by where the items are needed, such as the Community Center.

Every item is a box that shows where to get it, and for fish the weather and time of day. Click the box when you are done and it turns green. Boxes are sorted by where to get the item.

An item that you can get in several seasons is one entry: tick it in one season and it is ticked in the others. Your progress is saved every time you tick something, in `%AppData%\StardewTracker\progress.json`.

Some bundles take any few items, such as 5 of 9. Once you have ticked enough, the rest fade out and count as done.

## Item icons

The icons are read from your own copy of Stardew Valley, so the app doesn't include any of the game's art. It looks for the Steam and GOG versions by itself. If it can't find the game, use **Choose game folder**. Items without an icon show their first letter, including the few that Stardew 1.6 added, whose pictures are in a different file.

## Where the item list comes from

`src/StardewTracker.Core/Data/items.json` is made from the data of [stardew.app](https://github.com/communitycenter/stardew.app), an open-source tracker for Stardew Valley 1.6, used under its [MIT license](THIRD-PARTY-NOTICES.md). It has not been checked against the Stardew Valley Wiki.

- It covers the standard Community Center bundles, not the remixed ones.
- Two seasons were missing there and filled in by hand: Salmonberry (spring) and Apple (fall).
- It only says where to find fish and museum items. Where to get everything else was written by hand, and so were the spots of a few fish.
- You can edit the file by hand. Changing an item's name, or the `for` or `part` of a need, loses its tick.

## Build it yourself

1. Install Visual Studio 2026 with the **.NET desktop development** workload.
2. Open `StardewTracker.slnx`.
3. Press **F5**.

Or, from a terminal: `dotnet run --project src/StardewTracker`
