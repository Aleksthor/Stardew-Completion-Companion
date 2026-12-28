# Stardew Tracker

A Windows desktop app that tracks what you still need to complete Stardew Valley. Built with C#, WPF and .NET 10.

There is a tab for each season and one for everything that isn't tied to a season. Inside each are checklists for fishing, farming, mining and foraging, split by where the items are needed, such as the Community Center.

An item that you can get in several seasons is one entry: tick it in one season and it is ticked in the others. Your progress is saved every time you tick something, in `%AppData%\StardewTracker\progress.json`.

## Status

The item list, `src/StardewTracker.Core/Data/items.json`, is still empty, so the tabs are too.

## Build it yourself

1. Install Visual Studio 2026 with the **.NET desktop development** workload.
2. Open `StardewTracker.slnx`.
3. Press **F5**.

Or, from a terminal: `dotnet run --project src/StardewTracker`
