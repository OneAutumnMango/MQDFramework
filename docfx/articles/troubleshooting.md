---
title: Troubleshooting
---

# Troubleshooting

Start with the log: `BepInEx/LogOutput.log` in the game folder. See [Where to look](#where-to-look).

> [!NOTE]
> The in-game behaviour below is derived from the code. The manual in-game checks have not been run yet (see [Testing](testing.md#manual-in-game-checks)), so treat the symptoms and fixes as expected behaviour rather than verified reports.

## The framework does not load

Symptom: no `MQDFramework <version> loaded` line in `LogOutput.log`, and F6 does nothing.

- **BepInEx is not running.** If `LogOutput.log` does not exist or was not updated, BepInEx did not start. Check that BepInEx was extracted next to the game executable and matches the game's architecture. If the game folder contains `doorstop_config.ini.stop` instead of `doorstop_config.ini`, BepInEx has been switched off by renaming the file; rename it back to enable BepInEx (and rename it again to switch it off).
- **Wrong place.** `MQDFramework.dll` must be under `BepInEx/plugins` (a subfolder such as `BepInEx/plugins/MQDFramework/` is fine).
- **`MQDFramework.Core.dll` is missing.** The plugin depends on it, and it must sit next to or alongside `MQDFramework.dll` in `plugins`. Expect an error in the log about loading the plugin or a missing assembly.
- **Initialization failed.** If the log shows `MQDFramework failed to initialize: ...`, the exception follows. The overlay and registries are then unavailable; the `Mods`, `UIRegistry`, `Settings` and `LogBuffer` properties of <xref:MQDFramework.FrameworkPlugin> may be `null`, and mods that depend on them log that the framework did not initialize.
- **Mods do not show up.** A mod needs `[BepInDependency("com.mqdframework.core")]`, and its own DLL must be loaded too.
- **IL2CPP game.** Not supported; see [Getting started](getting-started.md#prerequisites).
- **`Could not load file or assembly 'netstandard, Version=2.0.0.0'`.** `MQDFramework.Core.dll` targets netstandard2.0, so the game's `<Game>_Data/Managed` folder must contain `netstandard.dll`. Check whether your game ships it before the first in-game test; if it does not, the fallback is to build Core for net472 as well (`<TargetFrameworks>netstandard2.0;net472</TargetFrameworks>` in `MQDFramework.Core.csproj`) so the plugin uses a net472 Core build. This fallback is not set up or tested yet; it is listed in `docs/known-issues.md` in the repository.

## The overlay key does nothing

- **Key conflict.** Another plugin may use the same key. ScriptEngine's `ReloadKey` defaults to `F6`, the same as the framework's `ToggleKey`; change either one ([Hot reload](hot-reload.md#setting-up-scriptengine)). Set the framework's key in `BepInEx/config/com.mqdframework.core.cfg` ([Configuration](configuration.md)).
- **Invalid key name.** A value that is not a `UnityEngine.KeyCode` name, or `None`, logs `Invalid ToggleKey '...'; falling back to F6.` and `F6` is used. That warning appears only in `LogOutput.log`: it is written before the overlay's log capture starts, so the Log panel does not show it.
- **The overlay disappears without an error.** Some games destroy BepInEx's manager game object, which also removes the framework plugin and its overlay. The usual remedy (untested here) is `HideManagerGameObject = true` in the `[Chainloader]` section of `BepInEx/config/BepInEx.cfg`.
- **The window is off screen.** The overlay keeps at least 60 pixels of itself visible, so after a resolution change it can sit near an edge; drag it back. Delete the `WindowX` and `WindowY` entries (or set them to `20`) to reset it.

## The log panel is empty

- **The level filter hides the lines.** The panel starts at `MinLogLevel` (default `Info`), so `Debug` lines are hidden; use the level buttons at the top of the panel.
- **It was cleared.** `Clear` empties the buffer.
- **Only recent lines.** The buffer keeps the last `LogBufferSize` lines (default 1000) and the panel shows the latest 200 of those. Lines from before the framework loaded are not in it.
- **The Log section is collapsed.** Click its header.
- **"Log buffer is not available."** The framework failed to initialize; see above.

## Hot reload shows duplicates or an already-registered error

Hot reload is documented but not verified in a game yet; see [Hot reload](hot-reload.md#reload-order).

- **The DLL is loaded twice.** A mod DLL present in both `BepInEx/plugins` and `BepInEx/scripts` is loaded by BepInEx and again by ScriptEngine. Keep a hot-reloaded mod only in `scripts`.
- **`mod name already registered by another mod`.** Another loaded mod (with a different plugin GUID) uses the same name. An older build of your own mod does not cause it: a new build with the same GUID takes the name over (see [Hot reload](hot-reload.md#reload-order)). If it appears after a reload anyway, check that the GUID in `[BepInPlugin]` did not change between builds, and note the order of the log lines when reporting it.
- **Stale behaviour after a reload.** Event subscriptions, statics and objects not created through `CreateOwnedObject` are not cleaned up; follow the checklist in [Hot reload](hot-reload.md#reload-safe-checklist).
- **Nothing reloads.** ScriptEngine must be installed in `plugins`, `LoadOnStart` or the file watcher enabled, and its `ReloadKey` must not collide with another key.

## UnityEngine version mismatch

Mods and the framework are compiled against `UnityEngine.Modules` 2018.4.0 by default (`UnityVersion` in `Directory.Build.props`). If the game uses a Unity version where a method or type has been moved or changed, you may see `MissingMethodException`, `TypeLoadException` or `MissingFieldException` in the log.

- Set `UnityVersion` to the game's Unity version and rebuild.
- If the Unity internals that the overlay's layout recovery reads are not available, the log shows one warning, "Mod layout recovery is unavailable on this Unity version", and a draw callback that throws inside open layout groups can disturb the window ([Overlay and UI](overlay-and-ui.md#errors-in-a-draw-callback)). Everything else keeps working.

## Where to look

| What | Where |
| --- | --- |
| BepInEx log (rewritten on every launch) | `BepInEx/LogOutput.log` |
| In-game log view | Overlay, "Log" section |
| Framework config | `BepInEx/config/com.mqdframework.core.cfg` |
| Scene dump files | `BepInEx/MQDFramework/dumps/` |
| BepInEx console window | Enable it in BepInEx's own config (`BepInEx/config/BepInEx.cfg`) |

When you ask for help, include the relevant part of `LogOutput.log` and the framework version.

Known limitations and deferred items are listed in `docs/known-issues.md` in the repository (not part of this site).
