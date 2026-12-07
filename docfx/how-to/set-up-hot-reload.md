---
title: Set up hot reload
---

# Set up hot reload

Rebuild a mod and see the change in the running game without restarting it, by loading the mod through the ScriptEngine plugin.

## Prerequisites

- The framework installed in the game (see [Install BepInEx and the framework](install-framework.md)).
- A mod that derives from <xref:MQDFramework.Reload.ReloadableMod> (see [Add a section and widgets to the overlay](add-an-overlay-section.md)). To hot-reload a mod that does not, see [Use a mod without ReloadableMod](#use-a-mod-without-reloadablemod).
- Whether this setup works in a game is unverified; see [Status and known issues](../reference/status-and-known-issues.md). For what happens during a reload, see [Hot reload](../explanation/hot-reload.md).

## Set up ScriptEngine

1. Download `ScriptEngine.dll` from the [BepInEx.Debug releases](https://github.com/BepInEx/BepInEx.Debug/releases) and put it in `BepInEx/plugins`.
2. Put your mod DLL in `BepInEx/scripts`, not in `plugins`. ScriptEngine loads DLLs from `scripts`; a DLL in `plugins` is loaded once by BepInEx and never reloaded.
3. Launch the game once so ScriptEngine writes its config file under `BepInEx/config/`, then quit. The file name has not been confirmed on a real install.
4. In that file, set `LoadOnStart` to `true` in `[General]` (default `false`; otherwise the scripts are loaded on the first reload).
5. In that file, set `EnableFileSystemWatcher` to `true` in `[AutoReload]` (default `false`). A rebuilt DLL is then applied shortly after the file changes.
6. If ScriptEngine's `ReloadKey` (default `F6`) clashes with the framework's overlay key, change one of them: set `ReloadKey` to another key such as `F7`, or change `ToggleKey` as described in [Work with settings](work-with-settings.md).
7. Keep `MQDFramework.dll` and `MQDFramework.Core.dll` in `plugins`. They are never reloaded; only your mod's DLL is.

## Deploy the sample mod to the scripts folder

1. In `Directory.Build.props.user`, set `ScriptsDeployDir` to the game's `BepInEx/scripts` folder. Create the file as described in [Deploy the framework automatically](deploy-automatically.md).
2. Build `samples/SampleMod`. Each build copies only `SampleMod.dll` there.
3. Start the game and rebuild the sample. The section "Sample Mod" updates without a restart.

To make your own mod survive reloads without leftovers, see [Make a mod reload-safe](make-a-mod-reload-safe.md). If you see duplicates or a "mod name already registered by another mod" error after a reload, see [Troubleshoot problems](troubleshoot.md).

## Use a mod without ReloadableMod

A plain `BaseUnityPlugin` can use the framework's registries directly, but it must unregister everything itself.

1. Read `FrameworkPlugin.Mods` (<xref:MQDFramework.Modding.ModManager>) and `FrameworkPlugin.UIRegistry` (<xref:MQDFramework.UI.ModUIRegistry>), both static properties of <xref:MQDFramework.FrameworkPlugin>.
2. Check both for `null` before use. They are `null` when the framework failed to initialize.
3. Call `UIRegistry.RegisterMod` inside a `try`/`catch` and log the exception. It throws `ArgumentException` for an empty name and `ArgumentNullException` for a null draw callback, and an exception escaping `Awake` is an unhandled error in your plugin.
4. Call `Mods.RegisterMod` with your name and your plugin GUID to get a `ModuleManager` for your modules.
5. In `OnDestroy`, call `UIRegistry.UnregisterMod` and `Mods.UnregisterMod` with your name. `Mods.UnregisterMod` also unloads the modules.
6. Remove everything else the plugin created, as listed in [Make a mod reload-safe](make-a-mod-reload-safe.md).
