# First day with a real build

Do these in order. Do not write game-specific code until step 5 says you may.

1. [ ] Check the game's Unity version (the file version of `UnityPlayer.dll`, or the header of
   `<Game>_Data/globalgamemanagers`) and confirm the game is Mono: `<Game>_Data/Managed/Assembly-CSharp.dll`
   must exist. An IL2CPP game (`GameAssembly.dll`, no `Assembly-CSharp.dll`) is out of scope.
2. [ ] If the game is not net472-compatible, change `UnityTargetFramework` and `UnityVersion`
   in `Directory.Build.props`. They are defined only there.
3. [ ] Install BepInEx 5 and confirm the shell loads: run manual checks M1 to M5 from
   [manual-test.md](manual-test.md) and record the results there.
4. [ ] Decompile `Assembly-CSharp.dll` (for example with ILSpy). Check for obfuscation
   (unreadable or meaningless type and member names) and for anti-cheat (EasyAntiCheat,
   BattlEye or Denuvo files in the game folder).
5. [ ] Commit to the game layer only if the code is unobfuscated and there is no anti-cheat.
   Otherwise stop here: the framework shell remains usable, but `MQDFramework.Game` stays empty.
6. [ ] Use `SceneDumper` and `ReflectionDumper` (also available from the Tools panel) on the
   live game to map its objects and types.
7. [ ] Design the `IGameBridge` members from what steps 4 and 6 found, never before.
   Reference game DLLs only from the gitignored `lib/` folder.
