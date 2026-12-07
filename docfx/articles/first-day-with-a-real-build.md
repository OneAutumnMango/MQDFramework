---
title: First day with a real build
---

# First day with a real build

Do these in order. Do not write game-specific code until step 5 says you may.

1. [ ] Check the game's Unity version (the file version of `UnityPlayer.dll`, or the header of
   `<Game>_Data/globalgamemanagers`) and confirm the game is Mono: `<Game>_Data/Managed/Assembly-CSharp.dll`
   must exist. An IL2CPP game (`GameAssembly.dll`, no `Assembly-CSharp.dll`) is out of scope.
2. [ ] If the game is not net472-compatible, change `UnityTargetFramework` and `UnityVersion`
   in `Directory.Build.props`. They are defined only there.
3. [ ] Install BepInEx 5 and confirm the shell loads: run manual checks M1 to M5 from
   `docs/manual-test.md` in the repository and record the results there (`PASS`, `FAIL` with notes, or `NOT RUN`).
   See [Testing](testing.md#manual-in-game-checks) for what each check covers.
4. [ ] Decompile `Assembly-CSharp.dll` (for example with ILSpy). Check for obfuscation
   (unreadable or meaningless type and member names) and for anti-cheat (EasyAntiCheat,
   BattlEye or Denuvo files in the game folder).
5. [ ] Commit to the game layer only if the code is unobfuscated and there is no anti-cheat.
   Otherwise stop here: the framework shell remains usable, but `MQDFramework.Game` stays empty.
6. [ ] Map the game's objects and types on the live game with your own mod code. In a mod, use
   <xref:MQDFramework.Helpers.SceneDumper> and <xref:MQDFramework.Diagnostics.ReflectionDumper> on the game's
   objects. The overlay's Tools panel only runs the scene dump (text or JSON) and the dump of the
   framework's own overlay settings; it does not call `ReflectionDumper` on game objects.
   See [Debugging helpers](debugging-helpers.md).
7. [ ] Design the <xref:MQDFramework.Game.IGameBridge> members from what steps 4 and 6 found, never before.
   Reference game DLLs only from the gitignored `lib/` folder.
