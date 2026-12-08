# RezPets — CS2 Chicken Companion

CounterStrikeSharp plugin for the RezTop HvH Deathmatch server.

## Implemented in v0.2.0

- `!pet` toggles the player's native CS2 chicken companion on and off.
- Uses the built-in `chicken` entity / CounterStrikeSharp `CChicken` wrapper; no custom models, textures, sounds, VPK files, or Workshop assets.
- Assigns the player's pawn as the chicken's native AI leader and the player controller as its owner.
- Displays a floating two-line label above the chicken: `Твоя ручная цыпа RezTop` and the owner's current nickname.
- Runs a follow-distance watchdog: if native navigation lets the chicken fall more than 450 units behind, it brings the chicken back near its owner and refreshes the leader/owner handles.
- Uses `Microsoft.Extensions.Logging` for structured plugin logs.
- Stores the enabled/disabled choice by SteamID in `enabled_players.json` beside the plugin.
- Removes the chicken on player death or disconnect; recreates it after respawn.
- Cancels incoming damage in `OnEntityTakeDamagePre`, making the companion immune to weapon, knife, and other entity damage.
- If the tracked chicken entity disappears unexpectedly while its owner is alive and the pet is enabled, the watchdog attempts to respawn it.
- Sets the chicken collision solid type to `SOLID_NONE` so it should not block players or shots.
- Removes tracked chicken entities when the plugin unloads or the map ends.

## Important test notes

This is the first implementation and still requires an in-server test on the target CS2 build. In particular, verify that the native chicken AI follows the assigned player pawn on the current server build, the overhead label renders and tracks correctly, the distance watchdog behaves safely around walls/obstacles, and `SOLID_NONE` gives the intended non-blocking behavior. The distance watchdog is a fallback leash, not a replacement for native pathfinding; its teleport recovery still needs an in-server check.

## Technical requirements

- .NET 10
- CounterStrikeSharp API 1.0.381
- Linux CS2 dedicated server

## Build

```bash
dotnet build src/RezPets/RezPets.csproj -c Release
```

The compiled plugin assembly is `RezPets.dll`.
