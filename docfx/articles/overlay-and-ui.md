---
title: Overlay and UI
---

# Overlay and UI

The overlay is one draggable IMGUI window, created by <xref:MQDFramework.FrameworkPlugin> as an <xref:MQDFramework.UI.OverlayWindow> component on a `DontDestroyOnLoad` object. It lists one section per registered mod and ends with a built-in "Log" section.

## The window

- Toggle it with the key from `ToggleKey` (default `F6`, see [Configuration](configuration.md)).
- Drag it by the title bar (the top 20 pixels). At least 60 pixels of the window always stay on screen, so it cannot be lost off the edge.
- The width is `WindowWidth`. The height follows the content up to `MaxWindowHeight`; beyond that the content scrolls inside the window.
- When you close the overlay (and when the game quits), its position is rounded and written to the `WindowX` and `WindowY` config entries, so it reopens in the same place on the next launch.

Each section has a header button: `[+] Name` when collapsed, `[-] Name` when expanded. A section starts collapsed. A section whose `IsEnabled` is `false` shows `(disabled)` after its name and draws nothing.

## The registry and ordering

Mods add sections through <xref:MQDFramework.UI.ModUIRegistry> (normally through the `RegisterMod` method of <xref:MQDFramework.Reload.ReloadableMod>, which calls it for you; the plugin's instance is the `UIRegistry` property of `FrameworkPlugin`):

```csharp
public void RegisterMod(string modName, string description, Action draw, int priority = 100)
```

- Sections are sorted by `priority` ascending, then by name using ordinal comparison. Lower priority values are listed first; the default is 100.
- The built-in entries use higher numbers so mods come first: the Tools panel is 900 and the self-test entries are 1000 to 1002. The Log section is always drawn last.
- `modName` must be unique. Registering an existing name updates its description, draw callback and priority in place and keeps `IsExpanded` and `IsEnabled`, so a re-registration (for example after a hot reload) does not collapse the section.
- A `null` or empty name throws `ArgumentException` and a `null` draw callback throws `ArgumentNullException`.
- `UnregisterMod(name)`, `TryGetMod(name, out entry)`, `GetAllMods()` (sorted snapshot) and `Clear()` complete the API. The returned <xref:MQDFramework.UI.ModUIEntry> exposes `IsExpanded`, `IsEnabled`, `Priority`, `Description` and `Draw`.

## Widgets

All widgets are static methods of <xref:MQDFramework.UI.UIComponents>. Call them only from inside a draw callback.

| Signature | Purpose |
| --- | --- |
| `bool Button(string label, float width = 0, Color? color = null)` | A button. `width` of 0 or less lets the layout decide; `color` tints the background. Returns `true` in the frame it was clicked. |
| `bool Toggle(string label, bool value)` | A check box. Returns the new state; assign it back to your field. |
| `float Slider(string label, float value, float min, float max)` | A labelled horizontal slider with the current value shown next to it (formatted `0.##`, invariant culture). Returns the new value. |
| `void Label(string text, Color? color = null)` | A word-wrapping text label with an optional text colour. |
| `void Section(string title, Action body)` | A titled box (title in gold) that runs `body` inside it. The box is closed even if `body` throws; `body` may be `null`. |
| `void Space(float height = 8)` | Vertical space in pixels. |

Widgets that return a value follow the IMGUI pattern: keep the state in a field, pass it in and store what comes back.

```csharp
_enabled = UIComponents.Toggle("Enabled", _enabled);
_speed = UIComponents.Slider("Speed", _speed, 0f, 10f);
if (UIComponents.Button("Reset"))
{
    _speed = 1f;
}
```

## Colours

<xref:MQDFramework.UI.StyleManager> holds the shared colours, which you can pass to `Label` and `Button`:

| Field | Use |
| --- | --- |
| `StyleManager.Gold` | Accent colour for headings and highlighted buttons |
| `StyleManager.Green` | Positive or enabled state |
| `StyleManager.Red` | Errors |
| `StyleManager.Grey` | Secondary or de-emphasised text |

## The log panel

The "Log" section is collapsed until you open it. It shows the log lines captured from BepInEx's logging (every source, not only the framework's) with these controls:

- Level buttons `Debug`, `Info`, `Warning` and `Error`: only lines at that level or above are shown. The active level is tinted gold. The initial level is the `MinLogLevel` setting; clicking a button changes it for the current session only.
- `Clear` empties the buffer. Lines logged afterwards appear normally.
- `Auto-scroll` (on by default) jumps to the newest line when new lines arrive.

Lines are formatted `[HH:mm:ss] [Source] message` in local time and coloured by level (red errors, gold warnings, grey debug, white otherwise). A line longer than 1000 characters is cut and ends with `...`. The panel shows at most the latest 200 lines that pass the filter, in a scroll area of fixed height; an empty view says `(no log lines)`.

The captured lines are kept in a <xref:MQDFramework.Logging.LogRingBuffer> sized by `LogBufferSize` (default 1000). When it is full, each new line replaces the oldest, so memory stays bounded however much the game logs. The buffer starts listening during the framework's `Awake`, so it holds the lines logged from then on, including the framework's own `loaded` line. It is attached after the config is bound, so the warning about an invalid `ToggleKey` is written only to `LogOutput.log` and does not appear in the Log section.

## Errors in a draw callback

A draw callback that throws never takes the overlay down:

- The section shows a red row `<name> UI error: <message>` (the message is cut at 200 characters).
- The exception is logged at Error level as `<name> UI draw failed: <exception>`, at most once per second per mod name (an <xref:MQDFramework.Diagnostics.ErrorRateLimiter> keyed by the name). Without that limit a draw that throws every frame would flood the log.
- Layout groups that the callback opened and did not close (for example `GUILayout.BeginVertical` followed by a throw) are closed again so the rest of the window stays aligned. This reads Unity's internal layout state through reflection. If that is not available on the game's Unity version, one warning is logged ("Mod layout recovery is unavailable on this Unity version...") and a throw inside an open group can then disturb the rest of the window.

Prefer `UIComponents.Section`, which always closes its box, over raw `GUILayout.Begin*` calls.

## Self-test entries

Setting `EnableSelfTest` to `true` ([Configuration](configuration.md)) registers three entries that exercise the overlay:

| Entry | Priority | What it does |
| --- | --- | --- |
| "MQDFramework Self-Test" | 1000 | A button with a click counter, a toggle and a slider (0 to 1). |
| "Self-Test (throws)" | 1001 | Always throws; it should show a red error row and about one log line per second. |
| "Self-Test (throws in group)" | 1002 | Opens two layout groups and then throws; the rest of the window should keep working. |

The in-game checks for these (M3 and M3b in `docs/manual-test.md`) have not been run yet.

## The Tools panel

The "MQDFramework Tools" entry (priority 900, <xref:MQDFramework.UI.ToolsPanel>) is always registered. Its buttons write scene dumps to files and print the overlay settings to the log. See [Debugging helpers](debugging-helpers.md).
