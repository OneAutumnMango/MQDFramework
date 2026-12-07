---
title: Getting started
---

# Getting started

MQDFramework is a BepInEx 5 plugin plus a pair of libraries that other mods build on. It runs inside a Unity Mono game and provides an in-game overlay (toggle with `F6` by default) with a log panel and one section per mod, module and patch management, hot-reloadable mods, and debugging helpers. See [Concepts](concepts.md) for how the pieces fit together.

> [!NOTE]
> The in-game behaviour described in these articles comes from reading the code and from unit tests of the Unity-free Core library. The manual in-game checklist has not been run yet; see [Testing](testing.md#manual-in-game-checks).

## Prerequisites

- A Unity game that uses the Mono scripting backend. A game with a `Managed/Assembly-CSharp.dll` is Mono; an IL2CPP game (`GameAssembly.dll` and no `Assembly-CSharp.dll`) is not supported.
- [BepInEx 5.4.x](https://github.com/BepInEx/BepInEx/releases) (not BepInEx 6). The framework is built against BepInEx 5.4.21.
- To build from source or write mods: the .NET SDK. CI uses 9.0.x; the projects target `net472` (the plugin and mods) and `netstandard2.0` (Core).

## Install BepInEx

1. Download the BepInEx 5.4.x build that matches the game (x64 or x86) and extract it into the game folder, next to the game's executable.
2. Start the game once and quit. BepInEx creates its `BepInEx/` folders (`plugins`, `config`, ...) and writes `BepInEx/LogOutput.log`.
3. If the log file is not created, BepInEx is not running. See [Troubleshooting](troubleshooting.md#the-framework-does-not-load).

## Install the framework from a release

Each release publishes a zip named `MQDFramework-<version>-BepInEx.zip` plus the loose `MQDFramework.dll`, `MQDFramework.Core.dll` and their XML documentation files.

1. Extract the zip into the game folder. It contains a ready-made `BepInEx/plugins/MQDFramework/` folder.
2. Check that both DLLs ended up in `BepInEx/plugins/MQDFramework/`:
   - `MQDFramework.dll`: the BepInEx plugin (GUID `com.mqdframework.core`)
   - `MQDFramework.Core.dll`: the Unity-free library the plugin and mods depend on

Both files must be present; the plugin cannot start without the Core library.

## Build from source

```
dotnet build MQDFramework.sln -c Release
```

The plugin and Core DLLs are written to `src/MQDFramework/bin/Release/net472/`. Copy `MQDFramework.dll` and `MQDFramework.Core.dll` into the game's `BepInEx/plugins` folder (or into a subfolder of it).

### Deploy automatically with DeployDir

To copy the build into the game on every build:

1. Copy `Directory.Build.props.user.example` to `Directory.Build.props.user` (the copy is gitignored).
2. Set `DeployDir` in it to the game's `BepInEx/plugins` folder.

From then on a normal build copies `MQDFramework.dll` and `MQDFramework.Core.dll` into that folder, provided the folder exists; if it does not, the copy is skipped silently. Do not keep a second copy of the framework from a release zip in another `plugins` subfolder, or BepInEx will see the same plugin twice.

The same file has an optional `ScriptsDeployDir` for hot-reloading the sample mod; see [Hot reload](hot-reload.md).

## Confirm it loads

Start the game and open `BepInEx/LogOutput.log` in the game folder (it is rewritten on every launch). Look for:

```
[Info   :MQDFramework] MQDFramework <version> loaded
```

The prefix is BepInEx's own formatting; the message is `MQDFramework <version> loaded`, where `<version>` is the plugin version from `[BepInPlugin]` (for example `MQDFramework 0.1.0 loaded`). If you see `MQDFramework failed to initialize` instead, the message that follows names the failure. The loaded line does not mean the in-game checks passed; it only means `Awake` finished.

Also, the config file `BepInEx/config/com.mqdframework.core.cfg` should now exist; see [Configuration](configuration.md).

## Open the overlay

Press `F6` in the running game. A window titled "MQDFramework" appears with:

- a "MQDFramework Tools" section (scene and settings dumps, see [Debugging helpers](debugging-helpers.md)),
- one collapsed section for each installed mod,
- a "Log" section that shows recent log lines (see [Overlay and UI](overlay-and-ui.md)).

Drag the window by its title bar. Press `F6` again to hide it; the window position is saved to the config file. To use another key, change `ToggleKey` ([Configuration](configuration.md)).

## Next steps

- Write your first mod: [Writing a mod](writing-a-mod.md).
- Starting on a new game for the first time: [First day with a real build](first-day-with-a-real-build.md).
- Something not working: [Troubleshooting](troubleshooting.md).
