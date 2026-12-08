---
title: Status and known issues
---

# Status and known issues

This page records what has and has not been verified, and lists the known limitations and deferred items from the reviews of the first version. Each known-issue bullet says how much it matters. Nothing listed is a known crash; most items are edge cases or unverified assumptions. The page is updated when an item is fixed or verified. Work that is blocked until the game ships is listed in [Post-release gaps](post-release-gaps.md).

## Verification status

**Verified locally:** the build, the unit tests, the format check and the docs build (see Documentation build in [Repository layout](repository-layout.md)).

**Run on GitHub:** the three workflows `ci.yml`, `release.yml` and `docs.yml` in `.github/workflows/` have run on GitHub on 2026-12-08 and passed: CI (the `lint`, `build` and `test` jobs, including the artifact round trip), the release workflow on the tags `0.1.0` and `0.1.1` (each published a release with the BepInEx zip and the loose DLLs and XML docs) and the docs workflow (build and Pages deploy). The first docs run failed because the solution was not built before `docfx metadata`; that is fixed. Only the `DeployToGame` build target, which no workflow runs, is still unverified.

**Run in a game:** on 2026-12-08 the in-game checks M1-M10 and M3b were run once on a single Unity 2018.4 Mono game (BepInEx 5.4.23.4, ScriptEngine 11.2) and all passed after three problems found by the first runs were fixed (see the notes below the table). That is one game and one run: other games, Unity versions and ScriptEngine versions are untested, and reflection dumps (`ReflectionDumper`) were not part of the checks.

### In-game check results

The checks and their steps are in [Run the manual in-game checks](../how-to/run-manual-checks.md). The result of each is `PASS`, `FAIL` with notes, or `NOT RUN`. All results below are from 2026-12-08.

| Check | Result |
| --- | --- |
| M1 | `PASS` (the first run failed, see problem 1) |
| M2 | `PASS` (toggle, drag, position restored after a restart) |
| M3 | `PASS` (red error row; one log entry per second) |
| M3b | `PASS` (no Unity layout errors) |
| M4 | `PASS` (level filter, clear, a 50-line buffer dropped the oldest lines) |
| M5 | `PASS` (a 250 px `MaxWindowHeight` capped the window and scrolled) |
| M6 | `PASS` (after problems 2 and 3 were fixed) |
| M7 | `PASS` (five reloads, one "Sample Mod" section, no duplicate-registration errors) |
| M8 | `PASS` (text and JSON dumps; inactive and `DontDestroyOnLoad` objects present; the JSON parses) |
| M9 | `PASS` (the dump ended with `(truncated: 113 nodes omitted)` in a real scene; `MaxNodes` was not lowered) |
| M10 | `PASS` (one Error line, `Applied 1/2 patches, 1 failed`, the good patch applied) |
| M11 | `NOT RUN` (the game was not available; added with the game build check) |
| M12 | `NOT RUN` (the game was not available; when run, record whether a plugin loaded later, for example by ScriptEngine, appears after Refresh as an observation, not a pass criterion) |

**Problems the first runs found, all fixed:**

1. **No `netstandard.dll` in the game.** The game's `Managed` folder had none, so the netstandard2.0 build of `MQDFramework.Core` could not load and Unity reported `The script 'MQDFramework.FrameworkPlugin' could not be instantiated!` (BepInEx logged only `Loading [MQDFramework]`, no error). `MQDFramework.Core` is now built for both `netstandard2.0` and `net472`, and the plugin ships the net472 build (see [Compatibility](compatibility.md)).
2. **ScriptEngine needs a symbol file.** ScriptEngine 11.2 refuses a DLL that has no `.pdb` next to it (`SymbolsNotFoundException`). The sample's deploy target now copies `SampleMod.pdb` as well.
3. **ScriptEngine must be able to resolve the framework DLLs.** ScriptEngine reads the mod with Cecil and looks for referenced assemblies only in `BepInEx/scripts`, the game's `Managed` folder and `BepInEx/core`. With `MQDFramework.dll` only in `BepInEx/plugins` it cannot see the `ReloadableMod` base class, so the plugin's `Info` stays `null`, the first load works, and the next reload throws a `NullReferenceException` inside ScriptEngine. Copying `MQDFramework.dll` and `MQDFramework.Core.dll` to `BepInEx/core` fixes it (see [Set up hot reload](../how-to/set-up-hot-reload.md)).

## Unverified surface

- **One game only (medium).** The in-game checks ran on one Unity 2018.4 Mono game; see the table above.
- **Game version check and Installed Plugins entry (medium).** M11 and M12 (the game and Unity version log line with `GameVersion.Check`, and the Installed Plugins overlay entry) are `NOT RUN`; the unit-tested Core parts are verified, but the Unity and BepInEx parts have not run in a game.
- **`GameVersion` first call off the main thread (low).** `GameVersion` caches its checker the first time `Check` is used. If that first call happens off the Unity main thread, `Application.version` throws, null is cached and every check reports `Unknown` for the session. Call it from the main thread.
- **Runtime profile (low).** Built for Unity 2018.4 Mono and BepInEx 5.4 and run on one such game (a .NET 4.x profile `mscorlib`).
  Other Unity and Mono versions are untested.
- **Hot-reload ordering (low to medium).** <xref:MQDFramework.Reload.ReloadableMod> handles both orders in which ScriptEngine may swap a plugin (old
  destroyed first, or new added first). In the game ScriptEngine 11.2 destroyed the old plugin first every time (six reloads);
  the "new added first" order, and the takeover code for it, was not observed. M7 does not cover patch
  survival because the sample applies no patches.
- **ScriptEngine setup is manual (low).** Hot reload needs the extra steps in [Set up hot reload](../how-to/set-up-hot-reload.md): a `.pdb` next to the
  mod DLL and copies of the framework DLLs in `BepInEx/core`. The `DeployToGame` build target does not copy into `BepInEx/core`, so a
  rebuilt framework needs a manual copy there (a stale copy is only used to resolve the base class, not run).

## Build and CI

- No NuGet `packageSourceMapping` in `NuGet.config` (low; dependency-confusion hardening).
- Unverified: the `DeployToGame` target, which no workflow runs (low). The CI artifact round trip and the lint job have run green on GitHub.
- `release.yml`: re-running a failed tag release fails on the existing release because `allowUpdates` is not set (low).
- `scripts/package.sh`: `command -v python3` can find the Windows Store stub on Windows (low; CI runs on Linux).
- `docs.yml` (low to medium): the shared `pages` concurrency group can let a queued PR run replace a pending main
  deploy; `pages` and `id-token` permissions are granted at workflow level; the path filter omits
  `Directory.Build.props`; the `docfx metadata` warning filter is a text regex.

## Core

- <xref:MQDFramework.Diagnostics.ReflectionDumper> prints the items of `IEnumerable` objects instead of their members (a `Transform` shows its
  children, not its position) (low).
- `ReflectionDumper` has no outer try/catch; the Tools panel wraps it, but direct callers can see a
  `TypeLoadException` (low).
- Scene names containing newlines are not escaped in the text dump (low).
- <xref:MQDFramework.UI.ModUIRegistry> and <xref:MQDFramework.Modding.ModuleManager> are main-thread only and their entries are mutable (changing `Priority` or
  `ModName` on an entry bypasses the sort cache) (low).
- A `ModuleManager` detached by `UnregisterMod` or `RegisterOrReplace` stays usable (low).
- <xref:MQDFramework.Diagnostics.SceneNodeFormatter>'s `omitted` counter can overflow with `OmittedNodes = int.MaxValue` (low).

## Plugin

- <xref:MQDFramework.UI.LogPanel> rebuilds its lines on every layout pass while the Log section is open (low; allocations).
- Overlay objects have no `HideFlags`, and `GUI.depth` is not set (low).
- An `ExitGUIException` thrown by a draw callback is shown as an error row instead of being rethrown (low).
- The error limiter keys `Log` and `MQDFramework.Overlay` collide with a mod of that name (low).
- `LayoutGuard` does not repair `GUILayout.BeginArea`/`GUI.BeginGroup` or a callback that closes more groups than it
  opened, and its "unavailable on this Unity version" warning is misleading when the depth cap is hit (low).
- A draw callback that throws only in the layout pass or only in the repaint pass can make the two passes draw a
  different number of controls (low to medium; IMGUI may log errors for that frame).
- Using `Modules` before `RegisterMod` only logs a warning; the mod keeps a standalone registry the framework does not
  list (low).
- Objects from `CreateOwnedObject` are not `DontDestroyOnLoad`, so a scene load destroys them (low; documented).
- <xref:MQDFramework.Helpers.ObjectFinder.FindByPath*> allocates per scanned object (low).
- `SafePatch` (low): the "not annotated" message wording; the pre-patch snapshot is not guarded separately; rollback
  stops at the first failing `Unpatch`; a class with only reverse patches gets a spurious warning.
- <xref:MQDFramework.FrameworkPlugin>: a partial `Awake` failure leaves some statics null, and `OnDestroy` leaves `Mods` and `UIRegistry`
  alive (low).
- <xref:MQDFramework.ConfigBinder> has no unit tests (Unity/BepInEx types; covered only by M1) (low).

## Spec drift

The design spec (`docs/specs/2026-12-07-mqdframework-design.md`) lists these deviations in its "Deviations from this
design" section: the overlay is not resizable, <xref:MQDFramework.UI.StyleManager> values are fixed, and there is no module-toggle UI
(<xref:MQDFramework.HarmonyModule> does not use `SafePatch`).
