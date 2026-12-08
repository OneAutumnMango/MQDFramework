# MQDFramework.Game

The game layer. It is an empty placeholder: `IGameBridge` and `GameBridge` have no members
on purpose, because they are designed only after decompiling a real build of the target game.

Open items that wait for the game are listed in [docfx/reference/post-release-gaps.md](../../docfx/reference/post-release-gaps.md).

## What belongs here

- Wrappers around the target game's classes, exposed through `IGameBridge`.
- Game-specific Harmony patches, written as `HarmonyModule`s.

## What does not belong here

- Generic helpers that work in any Unity game (object lookup, UI components, patch isolation,
  scene dumping). They go in `MQDFramework`. Engine-neutral helpers such as the reflection dumper
  (`ReflectionDumper`) go in `MQDFramework.Core`.
- Anything that needs no knowledge of the game. If in doubt, it is generic.

## Game DLLs

Game assemblies (for example `Assembly-CSharp.dll`) are referenced only from the gitignored
`lib/` folder at the repository root. Never commit them, and never reference them from a path
outside `lib/`.
