# MQDFramework

Game-agnostic modding framework for a Unity Mono game (BepInEx 5 + Harmony). Spec: [docs/specs/](docs/specs/). Progress: [PROGRESS.md](PROGRESS.md).

## What is built

- `MQDFramework.Core` (netstandard2.0, no Unity/BepInEx/Harmony references): module lifecycle, managers and registries, config schema, log ring buffer, `ReflectionDumper`.
- `MQDFramework` (the BepInEx plugin, GUID `com.mqdframework.core`): IMGUI overlay (toggle key `F6`) with UI components and a log panel, config binding, hot-reload support via `ReloadableMod`, and helpers `SafePatch`, `ObjectFinder`, `SceneDumper` plus a Tools panel.
- `samples/SampleMod`: an example mod.
- `MQDFramework.Game`: empty placeholder (`IGameBridge`/`GameBridge` have no members); see [first-day-with-a-real-build.md](docs/first-day-with-a-real-build.md).

Not built yet: release workflow, DocFX docs pipeline, thorough docs (see PROGRESS.md).

## Build, test, deploy

```
dotnet build MQDFramework.sln -c Release
dotnet test tests/MQDFramework.Tests -c Release
dotnet format MQDFramework.sln --verify-no-changes --severity warn
```

Tests cover Core only. To copy the build into a game, copy `Directory.Build.props.user.example` to `Directory.Build.props.user` and set `DeployDir` (the game's `BepInEx/plugins` folder).

## Status of verification

The CI workflow (`.github/workflows/ci.yml`) exists but has not run: there is no remote yet. Build, unit tests and formatting are verified locally. The in-game checks in [docs/manual-test.md](docs/manual-test.md) are NOT RUN pending a session on a local test bed, so nothing here is verified in a running game.
