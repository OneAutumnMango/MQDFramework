---
title: Troubleshoot problems
---

# Troubleshoot problems

Find the symptom you see and follow the fixes under it. Start with the log: `BepInEx/LogOutput.log` in the game folder (see [Where to look](#where-to-look)).

## Prerequisites

None. Have `BepInEx/LogOutput.log` from the game folder open.

## The framework does not load

Symptom: no `MQDFramework <version> loaded` line in `LogOutput.log`, and the overlay key does nothing.

- **BepInEx is not running.** If `LogOutput.log` does not exist or was not updated, BepInEx did not start. Check that BepInEx was extracted next to the game executable and matches the game's architecture (see [Install BepInEx and the framework](install-framework.md)). If the game folder contains `doorstop_config.ini.stop` instead of `doorstop_config.ini`, BepInEx has been switched off by renaming the file; rename it back to enable BepInEx (and rename it again to switch it off).
- **Wrong place.** `MQDFramework.dll` must be under `BepInEx/plugins` (a subfolder such as `BepInEx/plugins/MQDFramework/` is fine).
- **`MQDFramework.Core.dll` is missing.** The plugin depends on it, and it must sit next to `MQDFramework.dll` in `plugins`. Expect an error in the log about loading the plugin or a missing assembly.
- **Initialization failed.** If the log shows `MQDFramework failed to initialize: ...`, the exception follows. The overlay and registries are then unavailable; the `Mods`, `UIRegistry`, `Settings` and `LogBuffer` properties of <xref:MQDFramework.FrameworkPlugin> may be `null`, and mods that depend on them log that the framework did not initialize.
- **Mods do not show up.** A mod needs `[BepInDependency("com.mqdframework.core")]`, and its own DLL must be loaded too.
- **IL2CPP game.** Not supported; the supported scripting backends are listed in [Compatibility](../reference/compatibility.md).
- **`The script 'MQDFramework.FrameworkPlugin' could not be instantiated!` in Unity's `output_log.txt`, with only `Loading [MQDFramework ...]` in `LogOutput.log`.** A plugin type could not be loaded, usually because an assembly it needs is missing. Check that the `MQDFramework.Core.dll` next to `MQDFramework.dll` is the `net472` build (from `bin/Release/net472` or a release zip): a `netstandard2.0` build needs the game to have `netstandard.dll`, which many Unity 2018.4 games do not (see [Compatibility](../reference/compatibility.md)).

## The overlay key does nothing

- **Key conflict.** Another plugin may use the same key. ScriptEngine's `ReloadKey` can clash with the framework's `ToggleKey` (see [Set up hot reload](set-up-hot-reload.md)); change either one. To change the framework's key, set `ToggleKey` to another key such as `F7` in the framework's config file (see [Work with settings](work-with-settings.md) and [Settings](../reference/settings.md)).
- **Invalid key name.** A value that is not a `UnityEngine.KeyCode` name, or `None`, makes the framework fall back to its default key and log a warning. The warning appears only in `LogOutput.log`; the Log panel does not show it (see [Settings](../reference/settings.md)).
- **The overlay disappears without an error.** Some games destroy BepInEx's manager game object, which also removes the framework plugin and its overlay. The usual remedy (not tried in any recorded in-game check) is `HideManagerGameObject = true` in the `[Chainloader]` section of `BepInEx/config/BepInEx.cfg`.
- **The window is off screen.** The overlay keeps part of itself on screen, so after a resolution change it can sit near an edge; drag it back by its title bar. To reset the position, delete the `WindowX` and `WindowY` entries from the config file while the game is not running (see [Settings](../reference/settings.md)).

## The log panel is empty

- **The level filter hides the lines.** The panel starts at the `MinLogLevel` setting, so lines below that level are hidden; use the level buttons at the top of the panel.
- **It was cleared.** `Clear` empties the buffer.
- **Only recent lines.** The buffer keeps the last `LogBufferSize` lines and the panel shows only the latest part of them. Lines from before the framework loaded are not in it.
- **The Log section is collapsed.** Click its header.
- **"Log buffer is not available."** The framework failed to initialize; see [The framework does not load](#the-framework-does-not-load).

The panel's controls and limits are in [Overlay and UI](../reference/overlay-and-ui.md).

## Hot reload shows duplicates or an already-registered error

- **The DLL is loaded twice.** A mod DLL present in both `BepInEx/plugins` and `BepInEx/scripts` is loaded by BepInEx and again by ScriptEngine. Keep a hot-reloaded mod only in `scripts` (see [Set up hot reload](set-up-hot-reload.md)).
- **`mod name already registered by another mod`.** Another loaded mod (with a different plugin GUID) uses the same name. An older build of your own mod does not cause it: a new build with the same GUID takes the name over. If it appears after a reload anyway, check that the GUID in `[BepInPlugin]` did not change between builds, and note the order of the log lines when reporting it.
- **`mod name already registered by another mod (overlay)`.** The mod name is free in the mod manager, but the overlay entry of that name belongs to another mod. The exact messages and what is registered after each are in [Modules and mods](../reference/modules-and-mods.md); rename your mod.
- **Stale behaviour after a reload.** Event subscriptions, statics and objects not created through `CreateOwnedObject` are not cleaned up; follow [Make a mod reload-safe](make-a-mod-reload-safe.md). For why they are not cleaned up, see [Hot reload](../explanation/hot-reload.md).
- **Nothing reloads.** ScriptEngine must be installed in `plugins`, `LoadOnStart` or the file watcher enabled, and its `ReloadKey` must not collide with another key.
- **`SymbolsNotFoundException: No symbol found for file ...` in `output_log.txt`, and the mod never loads.** ScriptEngine 11.2 needs the `.pdb` next to the mod DLL in `BepInEx/scripts`; copy it along with the DLL.
- **The mod loads once, then a reload throws `NullReferenceException` in `ScriptEngine.ScriptEngine.ReloadPlugins`.** ScriptEngine could not resolve the framework assemblies your mod references, so the plugin's `Info` is `null`. Copy `MQDFramework.dll` and `MQDFramework.Core.dll` into `BepInEx/core` as well (see [Set up hot reload](set-up-hot-reload.md)).

## UnityEngine version mismatch

Mods and the framework are compiled against one `UnityEngine.Modules` version, set by `UnityVersion` in `Directory.Build.props` (see [Compatibility](../reference/compatibility.md)). If the game uses a Unity version where a method or type has been moved or changed, you may see `MissingMethodException`, `TypeLoadException` or `MissingFieldException` in the log.

- Set `UnityVersion` to the game's Unity version and rebuild.
- If the Unity internals that the overlay's layout recovery reads are not available, the log shows one warning ("Mod layout recovery is unavailable on this Unity version") and a draw callback that throws inside open layout groups can disturb the window (see [Overlay and UI](../reference/overlay-and-ui.md)). Everything else keeps working.

## Where to look

| What | Where |
| --- | --- |
| BepInEx log (rewritten on every launch) | `BepInEx/LogOutput.log` |
| In-game log view | Overlay, "Log" section |
| Framework config | See [Settings](../reference/settings.md) |
| Scene dump files | See [Diagnostics formats](../reference/diagnostics-formats.md) |
| BepInEx console window | Enable it in BepInEx's own config (`BepInEx/config/BepInEx.cfg`) |

When you ask for help, include the relevant part of `LogOutput.log` and the framework version.

The `netstandard.dll`, `SymbolsNotFoundException` and `NullReferenceException` entries above were seen in a game (problems 1 to 3 in [Status and known issues](../reference/status-and-known-issues.md)); the other fixes follow from the code and were not reproduced in a game. Known limitations and deferred items are listed in [Status and known issues](../reference/status-and-known-issues.md).

## Next steps

- Install again from the start: [Install BepInEx and the framework](install-framework.md).
- Check what has and has not been verified: [Status and known issues](../reference/status-and-known-issues.md).
