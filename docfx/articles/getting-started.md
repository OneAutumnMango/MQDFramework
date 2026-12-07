# Getting started

MQDFramework is a BepInEx 5 plugin plus a set of libraries that other mods build on. It runs inside a Unity Mono game and provides:

- an in-game overlay (toggle with `F6` by default) with a log panel and per-mod panels
- a module manager (`MQDFramework.Modding.ModuleManager`) for registering and enabling mod modules
- config binding and hot-reload of mods through `ReloadableMod`
- helpers for finding objects, dumping the scene and reflecting on types, plus a safe Harmony patching wrapper

## Build and deploy

Build the solution with the .NET SDK:

```
dotnet build MQDFramework.sln -c Release
```

To copy the built plugin into a game's `BepInEx/plugins` folder after each build, copy `Directory.Build.props.user.example` to `Directory.Build.props.user` and set `DeployDir`.

The full set of articles is still being written. In the meantime, the [API reference](xref:MQDFramework.Modding) documents every public type.
