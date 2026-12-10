---
title: Start on a real game build
---

# Start on a real game build

Check a real Unity game in order, from its engine version to a first look at its objects, before you write any game-specific code. Open items that wait for the game are tracked in [Post-release gaps](../reference/post-release-gaps.md).

## Prerequisites

- A Unity game you own, installed on your machine.
- The framework source (see [Install BepInEx and the framework](install-framework.md)).

## Steps

Do these in order. Do not write game-specific code until step 5 says you may.

1. Check the game's Unity version (the file version of `UnityPlayer.dll`, or the header of
   `<Game>_Data/globalgamemanagers`) and confirm the game is Mono: `<Game>_Data/Managed/Assembly-CSharp.dll`
   must exist. An IL2CPP game (`GameAssembly.dll`, no `Assembly-CSharp.dll`) is out of scope.
2. In the framework repository, if the game is not net472-compatible, change `UnityTargetFramework` and `UnityVersion`
   in `Directory.Build.props`. They are defined only there.
3. Install BepInEx 5 and confirm the shell loads: run manual checks M1 to M5 (see [Run the manual in-game checks](run-manual-checks.md)) and record the results in [Status and known issues](../reference/status-and-known-issues.md) (`PASS`, `FAIL` with notes, or `NOT RUN`). To install, see [Install BepInEx and the framework](install-framework.md).
4. Decompile `Assembly-CSharp.dll` (for example with ILSpy). Check for obfuscation
   (unreadable or meaningless type and member names) and for anti-cheat (EasyAntiCheat,
   BattlEye or Denuvo files in the game folder).
5. Commit to the game layer only if the code is unobfuscated and there is no anti-cheat.
   Otherwise stop here: the framework shell remains usable, but `MQDFramework.Game` stays empty.
6. Map the game's objects and types on the live game with your own mod code. In a mod, use
   <xref:MQDFramework.Helpers.SceneDumper> and <xref:MQDFramework.Diagnostics.ReflectionDumper> on the game's
   objects. The overlay's Tools panel only runs the scene dump (text or JSON) and the dump of the
   framework's own overlay settings; it does not call `ReflectionDumper` on game objects.
   See [Find objects in the running game](find-objects.md), [Dump the scene hierarchy](dump-a-scene.md)
   and [Dump the fields and properties of an object](dump-a-type.md).
7. Design the <xref:MQDFramework.Game.IGameBridge> members from what steps 4 and 6 found, never before.
   Reference game DLLs only from the gitignored `lib/` folder.

## Next steps

- Find objects in the running game: [Find objects in the running game](find-objects.md).
- Run the checklist against the game: [Run the manual in-game checks](run-manual-checks.md).
