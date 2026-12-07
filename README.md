# MQDFramework

Game-agnostic modding framework for a Unity Mono game (BepInEx 5 + Harmony). Spec: [docs/specs/](docs/specs/). Progress: [PROGRESS.md](PROGRESS.md).

**Documentation:** the articles and API reference are in [docfx/](docfx/) and are built into a site with DocFX (see below); start with [Getting started](docfx/articles/getting-started.md).

## What is built

- `MQDFramework.Core` (netstandard2.0, no Unity/BepInEx/Harmony references): module lifecycle, managers and registries, config schema, log ring buffer, `ReflectionDumper`.
- `MQDFramework` (the BepInEx plugin, GUID `com.mqdframework.core`): IMGUI overlay (toggle key `F6`) with UI components and a log panel, config binding, hot-reload support via `ReloadableMod`, and helpers `SafePatch`, `ObjectFinder`, `SceneDumper` plus a Tools panel.
- `samples/SampleMod`: an example mod.
- `MQDFramework.Game`: empty placeholder (`IGameBridge`/`GameBridge` have no members); see [first-day-with-a-real-build.md](docfx/articles/first-day-with-a-real-build.md).
- Release and docs workflows (`.github/workflows/release.yml`, `docs.yml`), packaging scripts in `scripts/`, and a DocFX documentation site (`docfx/`) with articles for every feature.

## Build, test, deploy

```
dotnet build MQDFramework.sln -c Release
dotnet test tests/MQDFramework.Tests -c Release
dotnet format MQDFramework.sln --verify-no-changes --severity warn
```

Tests cover Core only. To copy the build into a game, copy `Directory.Build.props.user.example` to `Directory.Build.props.user` and set `DeployDir` (the game's `BepInEx/plugins` folder). After that, a normal build copies `MQDFramework.dll` and `MQDFramework.Core.dll` there automatically, as long as the folder exists.

## Documentation

Build the site locally (DocFX 2.78.4: `dotnet tool install -g docfx --version 2.78.4`):

```
dotnet restore MQDFramework.sln
docfx metadata docfx/docfx.json
docfx build docfx/docfx.json --warningsAsErrors
```

The output is in `docfx/_site` (gitignored). See [docfx/README.md](docfx/README.md) and the [Contributing](docfx/articles/contributing.md) article.

## Status of verification

The three workflows (`ci.yml`, `release.yml`, `docs.yml` in `.github/workflows/`) exist but none of them has run: there is no remote yet. Build, unit tests, formatting and the docs build (`docfx metadata` and `docfx build --warningsAsErrors`) are verified locally. The in-game checks in [docs/manual-test.md](docs/manual-test.md) are NOT RUN pending a session on a local test bed, so nothing here is verified in a running game. Known limitations and deferred items are listed in [docs/known-issues.md](docs/known-issues.md).
