---
title: Settings
---

# Settings

The framework binds its settings to a BepInEx config file when the plugin starts. The binding is done by the `Bind` method of <xref:MQDFramework.ConfigBinder> in the plugin assembly, and the values live in a <xref:MQDFramework.Config.FrameworkSettings> object that exists in the Unity-free Core library.

## Where the file lives

BepInEx names a plugin's config file after the plugin GUID, so the framework's settings are in:

```
BepInEx/config/com.mqdframework.core.cfg
```

The file is created the first time the game runs with the framework installed. Every entry has a short comment (defined in `ConfigBinder`). The values are read once, during the plugin's `Awake`; changes made to the file later take effect at the next launch.

## Settings

| Key | Default | Section | Meaning |
| --- | --- | --- | --- |
| `ToggleKey` | `F6` | Overlay | Name of the `UnityEngine.KeyCode` that shows or hides the overlay. The name is matched case-insensitively. |
| `WindowX` | `20` | Overlay | Overlay window X position in pixels. Saved to the config file when the overlay is hidden, when the game quits and when the overlay is destroyed. |
| `WindowY` | `20` | Overlay | Overlay window Y position in pixels. Saved to the config file when the overlay is hidden, when the game quits and when the overlay is destroyed. |
| `WindowWidth` | `500` | Overlay | Overlay window width in pixels. Updated when you resize the window with its corner handle and saved like the position. Values below 200 are raised to 200. |
| `MaxWindowHeight` | `800` | Overlay | Maximum overlay window height in pixels. Content beyond this scrolls. Updated when you resize the window and saved like the position. Values below 200 are raised to 200. |
| `LogBufferSize` | `1000` | Logging | Number of log lines kept for the log panel. Clamped to 1 through 100000. |
| `MinLogLevel` | `Info` | Logging | Level the log panel filters on when it first opens: `Debug`, `Info`, `Warning` or `Error`. |
| `EnableSelfTest` | `false` | Debug | Registers the self-test entries in the overlay (see [Overlay and UI](overlay-and-ui.md)). |
| `FontSize` | `0` | Style | Overlay font size in pixels, available from 0.4.0. `0` keeps the default GUI font size. Values 1 through 7 are raised to 8, values above 32 are lowered to 32, negative values become `0`. |
| `AccentColor` | `#FFD740` | Style | Overlay accent colour as `#RRGGBB` (case-insensitive), available from 0.4.0. A value that is not in that form is replaced by `#FFD740` and one warning is written to `LogOutput.log`. The log panel colours warning lines with the accent, so a red or grey accent makes them hard to tell apart from errors or debug lines. |

The `Default` column is checked against `new FrameworkSettings()` by a unit test (`ConfigurationDocsTests`). Floating point values are written without a decimal part (`20`, not `20.0`).

The bound, normalized settings are exposed to code through the static `Settings` property of <xref:MQDFramework.FrameworkPlugin>; see [Work with settings](../how-to/work-with-settings.md). When the overlay saves its position and size (when it is hidden, when the game quits and when the overlay is destroyed), it also assigns the rounded values to the `WindowX` and `WindowY` fields of that object and writes `WindowWidth` and `MaxWindowHeight` to the config file when they changed (dragging the resize handle changes the two fields while you drag); no other field changes while the game runs.

## Normalization

After binding, the plugin calls <xref:MQDFramework.Config.FrameworkSettings.Normalize*>, which clamps numeric values into the supported range:

- `LogBufferSize` is limited to 1 through 100000.
- `WindowWidth` and `MaxWindowHeight` are raised to at least 200 pixels.
- `WindowX`, `WindowY`, `WindowWidth` and `MaxWindowHeight` values that are not finite numbers (`NaN`, `Infinity`, `-Infinity`) are replaced by their defaults (`20`, `20`, `500`, `800`).
- `FontSize` stays `0` when it is `0` or negative, is raised to 8 when it is 1 through 7 and is lowered to 32 when it is above 32.
- An `AccentColor` that is not `#RRGGBB` is replaced by the default `#FFD740` (parsed by <xref:MQDFramework.UI.ColorParser.TryParseHex*>).
- Other `WindowX` and `WindowY` values, `MinLogLevel` and `EnableSelfTest` are not changed. The on-screen limit the overlay applies at runtime is in [Overlay and UI](overlay-and-ui.md).

Normalization changes the values the framework uses and does not rewrite the config file by itself. The exception is the four window values: once the overlay has been shown, it writes `WindowX`, `WindowY`, `WindowWidth` and `MaxWindowHeight` back when it is hidden or the game quits, if they differ from the file, so an out-of-range or non-finite value that was normalized (for example `WindowWidth = 50`, now 200) is replaced in the file at that point.

## Invalid ToggleKey

`Normalize` does not look at `ToggleKey`. The plugin parses it separately: a name that is not a defined `UnityEngine.KeyCode` (for example `F66` or a typo), or `None` (which can never be pressed), is replaced by `F6` and one warning is written to `LogOutput.log`:

```
Invalid ToggleKey 'F66'; falling back to F6.
```

The warning is logged before the log panel starts capturing, so it appears only in `LogOutput.log` and not in the overlay's Log section. The overlay still works; only the configured key is ignored.
