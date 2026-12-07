# Known issues

Deferred items from the reviews of the first version, grouped by area. Each bullet says how much it matters. Nothing
here is a known crash; most items are edge cases or unverified assumptions. Update this file when an item is fixed or
verified.

## Unverified surface

- **In-game checks not run (high).** M1-M10 and M3b in `docs/manual-test.md` are NOT RUN. Nothing has been exercised in a
  running game: loading, overlay, log capture, hot reload, dumps.
- **Workflows never run (medium).** `ci.yml`, `release.yml` and `docs.yml` have never run because there is no remote.
  Build, tests, format and the docs build are only verified locally.
- **Runtime profile (medium).** Built for Unity 2018.4 Mono and BepInEx 5.4; the game's actual Unity and Mono versions
  are untested.
- **Hot-reload ordering (medium).** `ReloadableMod` handles both orders in which ScriptEngine may swap a plugin (old
  destroyed first, or new added first), but neither has been observed in a game (M6, M7). M7 does not cover patch
  survival because the sample applies no patches.
- **`netstandard.dll` presence (medium).** `MQDFramework.Core` targets netstandard2.0, so the game's `Managed` folder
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

- `ReflectionDumper` prints the items of `IEnumerable` objects instead of their members (a `Transform` shows its
  children, not its position) (low).
- `ReflectionDumper` has no outer try/catch; the Tools panel wraps it, but direct callers can see a
  `TypeLoadException` (low).
- Scene names containing newlines are not escaped in the text dump (low).
- `ModUIRegistry` and `ModuleManager` are main-thread only and their entries are mutable (changing `Priority` or
  `ModName` on an entry bypasses the sort cache) (low).
- A `ModuleManager` detached by `UnregisterMod` or `RegisterOrReplace` stays usable (low).
- `SceneNodeFormatter`'s `omitted` counter can overflow with `OmittedNodes = int.MaxValue` (low).

## Plugin

- `LogPanel` rebuilds its lines on every layout pass while the Log section is open (low; allocations).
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
- `ObjectFinder.FindByPath` allocates per scanned object (low).
- `SafePatch` (low): the "not annotated" message wording; the pre-patch snapshot is not guarded separately; rollback
  stops at the first failing `Unpatch`; a class with only reverse patches gets a spurious warning.
- `FrameworkPlugin`: a partial `Awake` failure leaves some statics null, and `OnDestroy` leaves `Mods` and `UIRegistry`
  alive (low).
- `ConfigBinder` has no unit tests (Unity/BepInEx types; covered only by M1) (low).

## Spec drift

The design spec (`docs/specs/2026-12-07-mqdframework-design.md`) lists these deviations in its "Deviations from this
design" section: the overlay is not resizable, `StyleManager` values are fixed, and there is no module-toggle UI
(`HarmonyModule` does not use `SafePatch`).
