---
title: Deploy the framework automatically
---

# Deploy the framework automatically

Set `DeployDir` so that every build of the framework copies `MQDFramework.dll` and `MQDFramework.Core.dll` into the game.

## Prerequisites

- The framework source and the .NET SDK (see [Compatibility](../reference/compatibility.md)).
- BepInEx installed in the game (see [Install BepInEx and the framework](install-framework.md)), so the game has a `BepInEx/plugins` folder.

## Steps

1. In the repository root, copy `Directory.Build.props.user.example` to `Directory.Build.props.user`. The copy is gitignored.
2. In `Directory.Build.props.user`, set `DeployDir` to the game's `BepInEx/plugins` folder.
3. Delete any other copy of the framework that you installed from a release into another `plugins` subfolder, or BepInEx sees the same plugin twice.
4. Build with `dotnet build MQDFramework.sln -c Release`.
5. Check the game's `BepInEx/plugins` folder: both DLLs are there with the time of the build.

If the folder does not exist, the copy is skipped silently, so create it first. If `BepInEx/core` exists next to `DeployDir`, the build copies both DLLs there too, because ScriptEngine resolves the framework base class from that folder; to use another folder, set `BepInExCoreDir` in `Directory.Build.props.user`. The copy behaviour is described under Commands in [Repository layout](../reference/repository-layout.md).

To deploy a hot-reloadable mod as well, see [Set up hot reload](set-up-hot-reload.md).

## Next steps

- Build, deploy and see the result in the game: [Install BepInEx and the framework](install-framework.md).
- Deploy a hot-reloadable mod: [Set up hot reload](set-up-hot-reload.md).
