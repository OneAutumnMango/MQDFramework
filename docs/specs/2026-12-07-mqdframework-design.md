# MQDFramework — Design

Date: 2026-12-07
Status: approved (design), pending spec review

## Purpose

A game-agnostic modding framework for an unreleased Unity **Mono** game, built on **BepInEx 5** and Harmony. The generic shell (overlay, config, logging, hot-reload, helpers) is built now and verified against another Mono Unity game. Game-specific code is deferred until a build exists to decompile.

Derived from an earlier framework for a different game (`MageQuitModFramework`), keeping its module/registry/UI ideas and dropping everything game-specific (Photon RPC, spells, damage, hitboxes, wizards).

## Scope

In scope (v0):
- Module lifecycle system and mod/UI registries
- IMGUI overlay with log panel
- Config layer
- Hot-reload support (via BepInEx ScriptEngine)
- Generic helpers: object finder, scene dumper, reflection dumper, safe Harmony patching
- Unit tests for Core, CI workflow
- Placeholder `MQDFramework.Game` project with no invented game API

Non-goals:
- Game-class wrappers, hooks, cheats (need a build to decompile)
- Anti-cheat / DRM / obfuscation handling
- IL2CPP and BepInEx 6 support
- Publishing to mod sites (Nexus, Thunderstore) and pushing to a GitHub remote (the workflows are written but unrun until a remote exists)
- A second test game
- Hot-reloading the framework DLL itself

## Test bed

MageQuit (Unity 2018.4.0f1, Mono, BepInEx 5.4) is installed locally and used only for manual in-game verification. No MageQuit code, DLLs or names enter the repo. It already has the old framework in `BepInEx/plugins` (overlay on F5), so the default toggle key here is F6 and plugin GUIDs differ. ScriptEngine is not installed there; hot-reload testing requires installing it (documented, not committed).

## Architecture

Three projects plus tests.

| Project | Target | Responsibility |
|---|---|---|
| `MQDFramework.Core` | netstandard2.0, no Unity refs | `IModule`, `BaseModule`, `ModuleManager`, `ModManager`, UI/mod registry data model, config schema types, `ILog` abstraction, `PatchReport` types, `LogRingBuffer`, `ErrorRateLimiter`, `ReflectionDumper`, `SceneNode`/`SceneNodeFormatter` |
| `MQDFramework` | net472 | BepInEx plugin `FrameworkPlugin`, IMGUI overlay, log panel, config binding, `ReloadableMod`, helpers (`ObjectFinder`, `SceneDumper`, `SafePatch`) |
| `MQDFramework.Game` | net472 | Placeholder: `IGameBridge` marker interface (no members) and a README listing what belongs here. References nothing game-specific yet. |
| `MQDFramework.Tests` | net472 | xUnit tests for Core (and any Unity-free logic) |

Dependency direction: `Game` → `MQDFramework` → `Core`. Core never references Unity or BepInEx; Harmony types needed by modules are abstracted so Core stays testable (module `Load/Unload` receives an opaque patch context supplied by the Unity layer).

Dependencies come from NuGet only: `BepInEx.Core` 5.x, `HarmonyX`, `UnityEngine.Modules` 2018.4.x. A `NuGet.config` adds the nuget.bepinex.dev feed because nuget.org only carries UnityEngine.Modules 2021.3.33. A fresh clone builds with no game files. Game assemblies, when needed, are referenced by the Game project from a gitignored `lib/` folder.

`TargetFramework` and the Unity package version are single properties in `Directory.Build.props`, so changing them after the real game's Unity version is known is a one-line edit.

## Components

### Modules (Core)
- `IModule { Name; IsLoaded; Load(ctx); Unload(ctx) }`, `BaseModule` with `OnLoad/OnUnload`, error logging, double-load/unload guards.
- `ModuleManager`: per-mod register/load/unload/query. `ModManager`: global mod registry, cross-mod "is module loaded" queries.
- Behaviour carried over from the reference: failed `Load` leaves `IsLoaded=false` and rethrows after logging; `Unload` is attempted even if a patch is already gone.

### Overlay (framework)
- IMGUI window toggled by a configurable key (default F6), draggable, resizable, scrollable only when content exceeds a configurable max height.
- `ModUIRegistry`: mods register `(name, description, draw callback, priority)`; expandable sections sorted by priority.
- `UIComponents` (button, toggle, slider, label, section, space) and `StyleManager` (colours/styles), all values configurable.
- **Log panel:** captures BepInEx log events into a ring buffer (default 1000 lines), level filter, clear, auto-scroll toggle.
- A draw callback that throws is caught, logged at most once per second per mod, and its section shows an error row instead of breaking the window.

### Config
- Thin wrapper over BepInEx `ConfigFile`: typed entries for toggle key, window size/position, max height, log buffer size, log level. Core holds the schema types; the Unity layer binds them.

### Hot-reload
- `ReloadableMod : BaseUnityPlugin` base class. `OnDestroy` unpatches its Harmony instance, destroys owned GameObjects, unregisters from `ModManager` and `ModUIRegistry`, and unloads its modules.
- Works with BepInEx ScriptEngine (reload on file change, `BepInEx/scripts/`). The framework DLL stays in `plugins/` and is a dependency of reloadable mods.

### Helpers (framework)
- `ObjectFinder`: find by type / name / hierarchy path across loaded scenes, including inactive objects.
- `SceneDumper`: dump hierarchy with components to text or JSON, depth-limited, written to a file under the BepInEx directory.
- `ReflectionDumper`: dump fields and properties of an object/type (public and non-public, with value truncation and cycle protection).
- `SafePatch`: apply Harmony patches individually, catch per-patch failures, return a `PatchReport` (applied/failed + reason), and surface it in the log panel.

### Game placeholder
- `IGameBridge` empty marker interface and `GameBridge` stub. Real members are designed after the first decompile of the target game, not guessed now.

## Data flow

1. BepInEx loads `FrameworkPlugin` → binds config, creates the overlay GameObject (`DontDestroyOnLoad`), hooks log capture.
2. Mods (separate plugins depending on the framework GUID) call `ModManager.RegisterMod` and `ModUIRegistry.RegisterMod`.
3. User toggles the overlay → registry entries drawn; module toggles call `ModuleManager.LoadModule/UnloadModule` → `SafePatch` applies/removes patches → results appear in the log panel.
4. Hot-reload: ScriptEngine destroys the mod plugin → `ReloadableMod.OnDestroy` cleans up → new DLL loads and re-registers.

## Error handling

- No exception escapes a Unity callback (`Awake`, `Update`, `OnGUI`) from framework code; failures are logged with context.
- Registration of a duplicate name warns and returns the existing entry (reference behaviour).
- `SafePatch` failures never abort other patches in the same group.
- Log buffer and dump helpers are bounded (lines, depth, value length) so they can't stall the game.

## Testing

- xUnit for Core: module lifecycle (load/unload/double-load/failure), manager queries, registry ordering and duplicate handling, config schema defaults, log ring-buffer bounds.
- Unity-dependent code (overlay, helpers, hot-reload) is verified manually on the test bed; a manual checklist lives in `docs/manual-test.md`.
- CI (GitHub Actions workflow files, not pushed anywhere yet): `ci.yml` with `lint` (`dotnet format --verify-no-changes` using `.editorconfig`), `build` (uploads `build-output`) and `test` (downloads `build-output`, runs `dotnet test --no-build`) jobs on Windows, also callable via `workflow_call`; `release.yml` packages tagged releases; `docs.yml` builds and deploys the DocFX site.

## Repo layout

```
MQDFramework/
  CLAUDE.md  PROGRESS.md  README.md  LICENSE (MIT)  .gitignore
  Directory.Build.props  Directory.Build.props.user.example (DeployDir)
  MQDFramework.sln
  src/MQDFramework.Core/
  src/MQDFramework/
  src/MQDFramework.Game/
  samples/SampleMod/       (reloadable sample for hot-reload verification)
  tests/MQDFramework.Tests/
  docs/specs/  docs/manual-test.md
  .editorconfig  CHANGELOG.md  scripts/  docfx/
  .github/workflows/{ci,release,docs}.yml
```

Post-build deploy copies the framework DLL to `DeployDir` (from the gitignored `Directory.Build.props.user`) when set; no hardcoded game paths.

## Release

Tag (no `v` prefix) must equal the `[BepInPlugin]` version. Assets are `MQDFramework-<version>-BepInEx.zip` (`BepInEx/plugins/MQDFramework/` containing `MQDFramework.dll`, `MQDFramework.Core.dll`, `LICENSE`) plus the loose DLLs and XML docs for mod developers.

## Documentation

DocFX site in `docfx/` combining generated API reference (from XML comments; missing comments fail the build) with handwritten articles; code samples are included from compiled sample files; published to GitHub Pages by `docs.yml`.

## Risks and accepted limitations

- The real game may use a different Unity version or runtime profile (net35). Mitigation: single-property retarget; recheck when the demo ships.
- Shell is proven against one game only; IMGUI quirks may differ. Mitigation: all sizes/keys/styles configurable.
- The game bridge is deliberately empty; its API is designed after decompiling a real build.
- A framework may go unused if the game's modding scene never forms; scope is kept small to limit the cost.
- Only use publicly released builds of the game; leaked pre-release builds are out of bounds.

## Deviations from this design

The first version differs from the sections above in these points (see also `docs/known-issues.md`):

- **Core targets.** `MQDFramework.Core` targets `netstandard2.0;net472`, not netstandard2.0 alone. The first in-game run found a Unity 2018.4 game with no `netstandard.dll`; the plugin and tests use the net472 build, and the netstandard2.0 build stays as the compile-time guard that Core references no Unity, BepInEx or Harmony.
- **Overlay size.** The overlay is draggable and scrolls past `MaxWindowHeight`, but it is not resizable: its width is fixed by the `WindowWidth` config value.
- **Styles.** `StyleManager` colours and styles are fixed in code, not configurable. The configurable values are the toggle key, window position, width, maximum height, log buffer size, initial log level and the self-test switch.
- **Module toggles.** There is no module-toggle UI. Modules are loaded and unloaded from mod code through `ModuleManager.LoadModule`/`UnloadModule`, and `HarmonyModule` applies its patches directly with its Harmony instance rather than through `SafePatch`; `SafePatch` is a separate helper a module can call itself.

## Milestones (tracked in PROGRESS.md)

1. Repo scaffold: solution, props, CI, docs, empty projects build.
2. Core: modules, managers, registries, config schema, ring buffer + tests.
3. Overlay + UI components + log panel; verified on test bed.
4. Config binding + hot-reload (`ReloadableMod`); verified with ScriptEngine.
5. Helpers: ObjectFinder, SceneDumper, ReflectionDumper, SafePatch.
6. Game placeholder + docs for "first day with a real build" (decompile checklist, retarget steps).
7. Release workflow.
8. Docs pipeline (DocFX).
9. Thorough docs.
