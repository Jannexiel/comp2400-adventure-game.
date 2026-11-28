# COMP2400 Adventure Game

A text-based dungeon adventure for COMP2400, developed from the Adventure Game design document and lessons 01–06.

## Features

- Explore connected dungeon rooms and interact with doors and a lever.
- Collect and use a lamp, keys, potion, and weapon.
- Navigate darkness, evade the Grue, and confront a Goblin.
- Unlock the treasure chest and win by taking the treasure.

## Build and run

Requires the .NET 10 SDK.

```powershell
dotnet run --project .\AdventureGame.csproj
```

## Commands

`GO <direction>`, `LOOK`, `TAKE <object>`, `DROP <object>`, `USE <object>`, `OPEN <object>`, `INTERACT <object>`, `INVENTORY`, and `QUIT`.

Commands are case-insensitive. Type `HELP` in the game for a reminder.

## Repository status

This repository currently contains the README only. The game source remains in the local project folder and has not been uploaded.
