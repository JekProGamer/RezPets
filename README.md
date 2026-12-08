# RezPets — CS2 Chicken Companion

A CounterStrikeSharp plugin project for the RezTop HvH Deathmatch server.

## Agreed scope

- Use the **built-in Counter-Strike 2 chicken entity** (classname: `chicken`).
- Do not bundle custom models, textures, sounds, VPK files, or Workshop assets.
- Each player can have their own chicken companion.
- The chicken should follow its owner by moving naturally, not by visibly teleporting.
- The chicken must not block players, shots, or normal Deathmatch movement.
- Remove the chicken when its owner dies or disconnects; restore it after respawn if the player had it enabled.
- Persist each player's enabled/disabled choice by SteamID.
- Provide a player command/menu integration in a later implementation step.

## Technical constraints

- CounterStrikeSharp API 1.0.381
- .NET 10
- Linux CS2 dedicated server
- Keep the update loop lightweight; avoid one timer per player.
- Validate entity creation, chicken movement, collision, and cleanup on a test server before enabling it on a live full server.

## Important implementation note

Creating a native chicken entity and making it follow a moving player are separate problems. The plugin must be tested against the actual CS2 server build to confirm the entity classname, movement/AI controls, collision behavior, and cleanup. Do not treat this repository's initial scaffold as a production-ready plugin until those tests and a Release build pass.

## Build

```bash
dotnet build src/RezPets/RezPets.csproj -c Release
```
