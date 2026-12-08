---
title: Status and known issues
---

# Status and known issues

This page records what has and has not been verified, and lists the known limitations and deferred items from the reviews of the first version. Each known-issue bullet says how much it matters. Nothing listed is a known crash; most items are edge cases or unverified assumptions. The page is updated when an item is fixed or verified.

## Verification status

**Verified locally:** the build, the unit tests, the format check and the docs build (see Documentation build in [Repository layout](repository-layout.md)).

**Never run:** the three workflows `ci.yml`, `release.yml` and `docs.yml` in `.github/workflows/` exist, but none of them has run, because the repository has no remote. The CI artifact round trip, the release packaging in the workflow and the Pages deployment are therefore unverified.

**Not run in a game:** the in-game checks are pending a session on a local test bed. Nothing in the framework has been exercised in a running game: loading, the overlay, log capture, hot reload, scene and reflection dumps, and <xref:MQDFramework.Patching.SafePatch>. Behaviour described elsewhere in this documentation follows from the code, not from observation in a game.

### In-game check results

The checks and their steps are in [Run the manual in-game checks](../how-to/run-manual-checks.md). The result of each is `PASS`, `FAIL` with notes, or `NOT RUN`.

| Check | Result |
| --- | --- |
| M1 | `NOT RUN` |
| M2 | `NOT RUN` |
| M3 | `NOT RUN` |
| M3b | `NOT RUN` |
| M4 | `NOT RUN` |
| M5 | `NOT RUN` |
| M6 | `NOT RUN` |
| M7 | `NOT RUN` |
| M8 | `NOT RUN` |
| M9 | `NOT RUN` |
| M10 | `NOT RUN` |

## Unverified surface

- **In-game checks not run (high).** M1-M10 and M3b (see [Run the manual in-game checks](../how-to/run-manual-checks.md))
  have no result yet, as the table above shows.
- **Workflows never run (medium).** `ci.yml`, `release.yml` and `docs.yml` have never run because there is no remote.
  Build, tests, format and the docs build are only verified locally.
- **Runtime profile (medium).** Built for Unity 2018.4 Mono and BepInEx 5.4; the game's actual Unity and Mono versions
  are untested.
- **Hot-reload ordering (medium).** <xref:MQDFramework.Reload.ReloadableMod> handles both orders in which ScriptEngine may swap a plugin (old
  destroyed first, or new added first), but neither has been observed in a game (M6, M7). M7 does not cover patch
  survival because the sample applies no patches.
- **`netstandard.dll` presence (medium).** `MQDFramework.Core` targets netstandard2.0 (see [Compatibility](compatibility.md)), so the game's `Managed` folder
  must contain `netstandard.dll`. If it does not, BepInEx fails with
  `Could not load file or assembly 'netstandard, Version=2.0.0.0'`. Fallback: set
  `<TargetFrameworks>netstandard2.0;net472</TargetFrameworks>` in `MQDFramework.Core.csproj` so the plugin consumes a
  net472 Core build (not set up or tested).

## Build and CI

- No NuGet `packageSourceMapping` in `NuGet.config` (low; dependency-confusion hardening).
- Unverified until a remote exists: the CI artifact round trip, the `DeployToGame` target and the lint job (medium).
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
