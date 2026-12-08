# Changelog

All notable changes to this project are documented here. The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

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
