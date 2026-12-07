---
title: Configuration
---

# Configuration

The framework binds its settings to a BepInEx config file when the plugin starts. The binding is done by the `Bind` method of <xref:MQDFramework.ConfigBinder> in the plugin assembly, and the values live in a <xref:MQDFramework.Config.FrameworkSettings> object that exists in the Unity-free Core library.

## Where the file lives

BepInEx names a plugin's config file after the plugin GUID, so the framework's settings are in:

```
BepInEx/config/com.mqdframework.core.cfg
```

The file is created the first time the game runs with the framework installed. Every entry has a short comment (defined in `ConfigBinder`). Edit the file while the game is not running: the values are read once, during the plugin's `Awake`, and changes made later are not picked up until the next launch.

## Settings

| Key | Default | Section | Meaning |
| --- | --- | --- | --- |
| `ToggleKey` | `F6` | Overlay | Name of the `UnityEngine.KeyCode` that shows or hides the overlay. The name is matched case-insensitively. |
| `WindowX` | `20` | Overlay | Overlay window X position in pixels. Updated automatically each time the overlay is closed and when the game quits. |
| `WindowY` | `20` | Overlay | Overlay window Y position in pixels. Updated automatically each time the overlay is closed and when the game quits. |
| `WindowWidth` | `500` | Overlay | Overlay window width in pixels. Values below 200 are raised to 200. |
| `MaxWindowHeight` | `800` | Overlay | Maximum overlay window height in pixels. Content beyond this scrolls. Values below 200 are raised to 200. |
| `LogBufferSize` | `1000` | Logging | Number of log lines kept for the log panel. Clamped to 1 through 100000. |
| `MinLogLevel` | `Info` | Logging | Level the log panel filters on when it first opens: `Debug`, `Info`, `Warning` or `Error`. |
| `EnableSelfTest` | `false` | Debug | Registers the self-test entries in the overlay (see [Overlay and UI](overlay-and-ui.md#self-test-entries)). |

The `Default` column is checked against `new FrameworkSettings()` by a unit test (`ConfigurationDocsTests`), so it cannot drift from the code. Floating point values are written without a decimal part (`20`, not `20.0`).

## Normalization

After binding, the plugin calls <xref:MQDFramework.Config.FrameworkSettings.Normalize*>, which clamps numeric values into the supported range:

- `LogBufferSize` is limited to 1 through 100000.
- `WindowWidth` and `MaxWindowHeight` are raised to at least 200 pixels.
- `WindowX`, `WindowY`, `WindowWidth` and `MaxWindowHeight` values that are not finite numbers (`NaN`, `Infinity`, `-Infinity`) are replaced by their defaults (`20`, `20`, `500`, `800`).
- Other `WindowX` and `WindowY` values, `MinLogLevel` and `EnableSelfTest` are not changed. The overlay keeps at least 60 pixels of its window on screen at runtime, so a saved position that is off screen cannot lose the window.

Normalization changes only the values the framework uses; it does not rewrite the config file.

## Invalid ToggleKey

`Normalize` does not look at `ToggleKey`. The plugin parses it separately: a name that is not a defined `UnityEngine.KeyCode` (for example `F66` or a typo), or `None` (which can never be pressed), is replaced by `F6` and one warning is written to `LogOutput.log`:

```
Invalid ToggleKey 'F66'; falling back to F6.
```

The warning is logged before the log panel starts capturing, so it appears only in `LogOutput.log` and not in the overlay's Log section. The overlay still works; only your chosen key is ignored. If another mod or tool already uses `F6`, change `ToggleKey` (for example to `F7`) instead of leaving the clash in place. See [Troubleshooting](troubleshooting.md#the-overlay-key-does-nothing).

## Reading settings from code

The bound, normalized settings are available as the static `Settings` property of <xref:MQDFramework.FrameworkPlugin>. It may be `null` if the framework failed to initialize, so check before use. The overlay's "Dump overlay settings" button in the Tools panel prints them, see [Debugging helpers](debugging-helpers.md).
