# Changelog

All notable changes to this project are documented here. The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

### Added

- Module system: register mods and modules with duplicate-safe registries and lifecycle management.
- In-game overlay (toggle with F6) with a bounded log panel (default 1000 lines).
- Config schema and binding, with hot-reload support through `ReloadableMod`.
- `ModManager.RegisterOrReplace`: a new build of a mod (same GUID) takes over the registration of an old build that has not been destroyed yet, and every build uses its own Harmony ids, so hot reload is safe in either destroy/add order.
- Helpers: `ObjectFinder`, `SceneDumper`, `ReflectionDumper` and `SafePatch`.
- Documentation site built with DocFX.
