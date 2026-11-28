# COMP2400 Adventure Game

A text-based dungeon adventure for COMP2400, based on the Adventure Game design document and lessons 01–06.

## Features

- Explore connected rooms and interact with doors and a lever.
- Collect and use a lamp, keys, potion, and weapon.
- Navigate darkness, evade the Grue, and confront a Goblin.
- Unlock the treasure chest and take the treasure to win.

## Build and run

Requires the .NET 10 SDK.

```powershell
dotnet run --project .\AdventureGame.csproj
```

## Commands

`GO <direction>`, `LOOK`, `TAKE <object>`, `DROP <object>`, `USE <object>`, `OPEN <object>`, `INTERACT <object>`, `INVENTORY`, and `QUIT`.
Commands are case-insensitive. Type `HELP` in the game for a reminder.

## Goblin walkthrough

In the Armory, use `INTERACT LEVER` and then `GO EAST` to enter the Goblin Den. Try `GO EAST` once and the Goblin wounds you. Return with `GO WEST` to the Armory and use `USE POTION`. Go `GO EAST` back to the Den, use `USE WEAPON` there, then `GO EAST` to clear the passage.

## Visual Studio Code

Open this repository folder in VS Code. Press `Ctrl+Shift+B` to build, or run the `Adventure Game: run` task from the Terminal menu.

## Repository contents

The repository contains the C# source, project file, VS Code tasks, and this README. Build output folders are excluded by `.gitignore`.
