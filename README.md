# Stardew Tracker

A Windows desktop app that tracks what you still need to complete Stardew Valley. Built with C#, WPF and .NET 10.

There is a tab for each season and one for everything that isn't tied to a season. Inside each are checklists for fishing, farming, mining and foraging, split by where the items are needed, such as the Community Center.

An item that you can get in several seasons is one entry: tick it in one season and it is ticked in the others. Your progress is saved every time you tick something, in `%AppData%\StardewTracker\progress.json`.

Some bundles take any few items, such as 5 of 9. Once you have ticked enough, the rest fade out and count as done.

## Where the item list comes from

`src/StardewTracker.Core/Data/items.json` is made from the data of [stardew.app](https://github.com/communitycenter/stardew.app), an open-source tracker for Stardew Valley 1.6, used under its [MIT license](THIRD-PARTY-NOTICES.md). It has not been checked against the Stardew Valley Wiki.

- It covers the standard Community Center bundles, not the remixed ones.
- Two seasons were missing there and filled in by hand: Salmonberry (spring) and Apple (fall).
- You can edit the file by hand. Changing an item's name, or the `for` or `part` of a need, loses its tick.

## Build it yourself

1. Install Visual Studio 2026 with the **.NET desktop development** workload.
2. Open `StardewTracker.slnx`.
3. Press **F5**.

Or, from a terminal: `dotnet run --project src/StardewTracker`
