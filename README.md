# RezPets — CS2 Chicken Companion

CounterStrikeSharp plugin for the RezTop HvH Deathmatch server.

## Implemented in v0.2.0

- `!pet` toggles the player's native CS2 chicken companion on and off.
- Uses the built-in `chicken` entity / CounterStrikeSharp `CChicken` wrapper; no custom models, textures, sounds, VPK files, or Workshop assets.
- Assigns the player's pawn as the chicken's native AI leader and the player controller as its owner.
- Stores the enabled/disabled choice by SteamID in `enabled_players.json` beside the plugin.
- Removes the chicken on player death or disconnect; recreates it after respawn.
- Sets the chicken collision solid type to `SOLID_NONE` so it should not block players or shots.
- Removes tracked chicken entities when the plugin unloads or the map ends.

## Important test notes

This is the first implementation and still requires an in-server test on the target CS2 build. In particular, verify that the native chicken AI follows the assigned player pawn on the current server build and that `SOLID_NONE` gives the intended non-blocking behavior. If the engine does not follow the assigned leader automatically, movement behavior will need a separate implementation.

## Technical requirements

- .NET 10
- CounterStrikeSharp API 1.0.381
- Linux CS2 dedicated server

## Build

```bash
dotnet build src/RezPets/RezPets.csproj -c Release
```

The compiled plugin assembly is `RezPets.dll`.
