# Changelog

All notable changes to this project are documented here. The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

## [0.4.0] - 2026-12-10

Run in a game (MageQuit, 2026-12-10): manual checks M12, M14, M15 and M16 passed (the modules panel, the resize handle and the style settings work). Not run in a game: the other plugin fixes (`FrameworkPlugin`, `SafePatch`, `LayoutGuard` and similar) are covered by unit tests of the Core logic only, and the bundle steps of M13 are `NOT RUN`.

### Added

- `FrameworkSettings.FontSize` (default `0`, meaning the GUI default) and `FrameworkSettings.AccentColor` (default `#FFD740`) with `Normalize` rules, for the `[Style]` config section.
- `ModuleToggleQueue` (queue module load/unload requests and apply them later with `Drain`), `WindowResize.Apply` (size arithmetic for dragging the window corner), `WindowResize.ResolveMaxHeight` (which maximum height to keep after a drag), `WindowResize.MinExtent` (the smallest window size, 200) and `ColorParser.TryParseHex` (`#RRGGBB` parsing) in Core.
- `HarmonyModule.ApplyPatchClasses(Harmony, params Type[])`: applies patch classes through `SafePatch` with the module's log and returns the `PatchReport`.
- `LogRingBuffer.Revision`: a counter that grows on every added entry and every `Clear`, to tell whether the buffer changed.
- `ModuleManager.IsDetached`: `true` once `ModManager.UnregisterMod` or `ModManager.RegisterOrReplace` removed the manager from the registry.
- Overlay: a "MQDFramework Modules" entry (`ModulesPanel`, with the public `ModulesPanel.Register` and `ModulesPanel.ModName`) with one check box per module of every registered mod; clicks go through `ModuleToggleQueue` and are applied in the plugin's next `Update`.
- Overlay: a resize handle in the bottom-right corner; the new size is written to `WindowWidth` and `MaxWindowHeight` and saved like the position.
- Overlay: the `[Style]` config section with `FontSize` and `AccentColor`, and `StyleManager.Accent` (headings and highlights in the overlay use it instead of `Gold`, which is unchanged). An invalid `AccentColor` logs one warning and falls back to `#FFD740`.
- Manual checks M14 (module toggle), M15 (resize and persistence) and M16 (style settings), all `PASS` on MageQuit.
- Unit tests for `ConfigBinder` against a real BepInEx `ConfigFile` (the test project links `ConfigBinder.cs` and references `BepInEx.Core`), and for the new Core types.

### Fixed

- `SafePatch`: a rollback continues past a method that cannot be unpatched and lists the failures; the "not annotated" error message now reads `the class has no class-level [HarmonyPatch] attribute, so Harmony found nothing to apply` (the text changed; the failure itself is the same).
- `FrameworkPlugin`: the registries and settings are published only after `Awake` succeeded (a failed start leaves them all `null`), and `OnDestroy` clears `Mods`, `UIRegistry`, `Content`, `LogBuffer`, `Settings`, `Instance` and `Log`.
- Overlay: an `ExitGUIException` thrown by a draw callback is rethrown (after the layout is restored) instead of shown as an error row; the framework's error-limiter keys no longer collide with a mod named `Log` or `MQDFramework.Overlay`; the layout-recovery warning says whether recovery is unsupported or gave up at the group cap; the overlay object is `HideFlags.HideAndDontSave` and draws at `GUI.depth = -1000`; `LogPanel` rebuilds its lines only when the log or the level filter changes.
- `ObjectFinder.FindByPath` compares the path against each object's names, leaf first, instead of building a path string per scanned object; the result is the same as before (path matching is unchanged).
- The warning for using `Modules` before `RegisterMod` now says to call `RegisterMod` first.
- `ReflectionDumper.Dump` no longer throws when inspecting the target fails (for example a `TypeLoadException`); it returns `(dump failed: ExceptionType: message)`.
- `SceneNodeFormatter` escapes `\n` and `\r` in node names in the text dump, and `OmittedNodes = int.MaxValue` no longer overflows the omitted count (the shown count is clamped to `int.MaxValue`).
- `ModUIRegistry.GetAllMods` reflects a changed `ModUIEntry.Priority` or `ModName` instead of returning the stale cached order.
- A detached `ModuleManager` refuses `RegisterModule` and `LoadModule` with a logged warning (`LoadModule` returns `false`); `UnloadModule`, `UnloadAll` and `Clear` keep working, so hot-reload cleanup is unaffected.

### Changed

- `NuGet.config` maps packages to sources (`packageSourceMapping`): `BepInEx.*` and `UnityEngine.*` come from the BepInEx feed, everything else from nuget.org.
- `release.yml`: re-running a tag release updates the existing GitHub release instead of failing (`allowUpdates`, `omitBodyDuringUpdate`).
- `docs.yml`: read-only workflow permissions (`pages: write` on the `build` and `deploy` jobs, `id-token: write` only on `deploy`), the `pages` concurrency group only on `deploy`, and `Directory.Build.props` and `NuGet.config` in the path filters.
- `scripts/package.sh` picks `python3` or `python` by running it, so the Windows Store stub is skipped.
- The `DeployToGame` build target also copies `MQDFramework.dll` and `MQDFramework.Core.dll` into `BepInEx/core` when that folder exists next to `DeployDir` or `BepInExCoreDir` is set.
- Not yet run on GitHub: the changes to `release.yml`, `docs.yml` and `NuGet.config`.
- Overlay: the window position and size are saved before an unfinished resize drag is released, and the drag is also ended when the overlay is destroyed.

## [0.3.0] - 2026-12-10

### Added

- `ContentRegistry` and `ContentRegistration` (Core): record which mod owns which content id, with per-generation takeover and cleanup; a higher generation takes an entry over and a lower one is refused (`HeldByNewerGeneration`).
- `BundleLoader` (plugin): load asset bundles from a file, a stream or an embedded resource, load assets from them, and unload them again; an older build's bundle is taken over by a newer build of the same mod. Not yet run in a game.
- `ReloadableMod.RegisterContent` and `ReloadableMod.Bundles`: the content ids and bundles of a build are removed on cleanup.
- How-tos "Load asset bundles" and "Use the content registry".
- Manual check M13 (asset bundle and content registry), `NOT RUN` until it is run in a game.
- `SampleMod` demonstrates content registration and an optional `SampleMod.bundle`.

## [0.2.0] - 2026-12-10

### Added

- NuGet package `MQDModding.MQDFramework` (compile-time reference only: `ref/net472` DLLs and XML docs, no dependencies); `release.yml` packs it, checks it and pushes it through NuGet trusted publishing when `NUGET_USER` is set.
- Scripts `check-nuget-package.sh` and `check-nuget-consumer.sh`.

## [0.1.2] - 2026-12-08

No framework code changed in this release; only the plugin version and the documentation did.

### Added

- Tutorial "Make a mod from the template" and how-to "Set up CI and releases for your mod": make a mod with the `MQDTemplate` project template, and build, package and release it on GitHub.

### Changed

- The documentation is reorganised for mod makers first: the landing pages lead with the template, and each section index separates pages for mod makers from pages for framework contributors.
- The Nexus how-to covers publishing a mod as well as the framework.
- The hot reload how-to covers mods made from the template, names the ScriptEngine release file and config file, and says to remove an earlier `plugins` copy of the mod.
- The install how-to names the release zip and shows PowerShell steps; the manual checks page separates preparation with a release from preparation from source.
- Stale "unverified in a running game" notes are replaced by the recorded results on the status page, which now includes the MageQuit run with the template (M1, M2, M8 step 4, M11 and two hot reloads).

## [0.1.1] - 2026-12-08

### Added

- `GameVersion`, `GameVersionChecker`, `GameVersionCheck` and `GameVersionResult`: check the running game build against the version a mod expects, and log the game and Unity version at startup.
- `ModManager.ModRegistered` and `ModManager.ModUnregistered` events; a throwing handler is isolated and logged.
- "Installed Plugins" overlay entry listing the loaded BepInEx plugins, with a Refresh button, built on `PluginSummary` and `PluginListFormatter`.
- How-to: publish a release to Nexus Mods.
- Reference page for post-release gaps: what is blocked until the game ships and what to do then.
- Test coverage run and VS Code tasks for build, test, format and coverage.

## [0.1.0] - 2026-12-08

### Added

- Module system: register mods and modules with duplicate-safe registries and lifecycle management.
- In-game overlay (toggle with F6) with a bounded log panel (default 1000 lines).
- Config schema and binding, with hot-reload support through `ReloadableMod`.
- `ModManager.RegisterOrReplace`: a new build of a mod (same GUID) takes over the registration of an old build that has not been destroyed yet, and every build uses its own Harmony ids, so hot reload is safe in either destroy/add order.
- Helpers: `ObjectFinder`, `SceneDumper`, `ReflectionDumper` and `SafePatch`.
- Documentation site built with DocFX.

### Fixed

- `MQDFramework.Core` now also targets `net472`, and the plugin ships that build: the netstandard2.0 build could not load in a Unity 2018.4 game without `netstandard.dll`.
- The sample's `ScriptsDeployDir` deploy copies `SampleMod.pdb` too; ScriptEngine 11.2 refuses a DLL without a symbol file.
- Hot-reload docs: the framework DLLs must also be copied to `BepInEx/core` so ScriptEngine can resolve `ReloadableMod`.
