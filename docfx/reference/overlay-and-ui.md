---
title: Overlay and UI
---

# Overlay and UI

The overlay is one draggable IMGUI window, created by <xref:MQDFramework.FrameworkPlugin> as an <xref:MQDFramework.UI.OverlayWindow> component on a `DontDestroyOnLoad` object that is hidden from the hierarchy (`HideFlags.HideAndDontSave`). The overlay draws at `GUI.depth = -1000`, in front of the game's own IMGUI code. It lists one section per registered mod and ends with a built-in "Log" section. The window, the log panel and error isolation were run in one game (checks M2 to M5); see [Status and known issues](status-and-known-issues.md).

## The window

- The toggle key is the `ToggleKey` setting (see [Settings](settings.md)).
- The window is dragged by the title bar (the top 20 pixels). At least 60 pixels of the window always stay on screen.
- The width is `WindowWidth`. The height follows the content up to `MaxWindowHeight`; beyond that the content scrolls inside the window.
- A small `//` box in the bottom-right corner resizes the window: drag it and the window follows the mouse, limited to 200 pixels at least and the screen size at most (<xref:MQDFramework.UI.WindowResize>). The width becomes `WindowWidth` and the height becomes `MaxWindowHeight`; a window whose content is shorter than that height still sizes itself to the content, and dragging such a window sideways, or downwards within `MaxWindowHeight`, leaves it unchanged; dragging it downwards past `MaxWindowHeight` raises it, and it is lowered only when you pull the window below its current height.
- Its position and size are rounded and written to the `WindowX`, `WindowY`, `WindowWidth` and `MaxWindowHeight` config entries, only when they changed; when this happens is in [Settings](settings.md).

Each section has a header button: `[+] Name` when collapsed, `[-] Name` when expanded. A section starts collapsed. A section whose `IsEnabled` is `false` shows `(disabled)` after its name and draws nothing.

## The registry and ordering

Mods add sections through <xref:MQDFramework.UI.ModUIRegistry>. The `RegisterMod` method of <xref:MQDFramework.Reload.ReloadableMod> calls it; the plugin's instance is the `UIRegistry` property of `FrameworkPlugin`.

```csharp
public void RegisterMod(string modName, string description, Action draw, int priority = 100)
```

| Rule | Behaviour |
| --- | --- |
| Order | Sections are sorted by `priority` ascending, then by name using ordinal comparison. The default priority is 100. |
| Built-in entries | The Modules entry has priority 880, the Installed Plugins entry 890, the Tools panel 900 and the self-test entries 1000 to 1002. The Log section is always drawn last. |
| Duplicate name | `modName` must be unique. Registering an existing name updates its description, draw callback and priority in place and keeps `IsExpanded` and `IsEnabled`. |
| Invalid arguments | A `null` or empty name throws `ArgumentException`; a `null` draw callback throws `ArgumentNullException`. |
| Other members | `UnregisterMod(name)`, `TryGetMod(name, out entry)`, `GetAllMods()` (a sorted snapshot) and `Clear()`. |

The returned <xref:MQDFramework.UI.ModUIEntry> exposes `IsExpanded`, `IsEnabled`, `Priority`, `Description` and `Draw`.

## Widgets

A section's draw callback runs on every IMGUI event (layout, repaint and input events) while the overlay is open and the section is expanded and enabled. It is not called while the overlay is hidden or the section is collapsed or disabled.

All widgets are static methods of <xref:MQDFramework.UI.UIComponents> and are valid only inside a draw callback.

| Signature | Behaviour |
| --- | --- |
| `bool Button(string label, float width = 0, Color? color = null)` | A button. A `width` of 0 or less lets the layout decide; `color` tints the background. Returns `true` in the frame it was clicked. |
| `bool Toggle(string label, bool value)` | A check box. Returns the new state. |
| `float Slider(string label, float value, float min, float max)` | A labelled horizontal slider with the current value shown next to it (formatted `0.##`, invariant culture). Returns the new value. |
| `void Label(string text, Color? color = null)` | A word-wrapping text label with an optional text colour. |
| `void Section(string title, Action body)` | A titled box (title in the accent colour) that runs `body` inside it. The box is closed even if `body` throws; `body` may be `null`. |
| `void Space(float height = 8)` | Vertical space in pixels. |

## Colours

<xref:MQDFramework.UI.StyleManager> holds the shared colours, which `Label` and `Button` accept:

| Field | Use |
| --- | --- |
| `StyleManager.Gold` | The default accent colour (`#FFD740`); a fixed value that does not follow the `AccentColor` setting |
| `StyleManager.Accent` | Accent colour for headings and highlighted buttons; follows the `AccentColor` setting (default `#FFD740`) |
| `StyleManager.Green` | Positive or enabled state |
| `StyleManager.Red` | Errors |
| `StyleManager.Grey` | Secondary or de-emphasised text |

The overlay itself uses `Accent`. The `FontSize` setting (0 keeps the default) sets the font size of the labels and section headers drawn through `UIComponents.Label` and the section header buttons; other controls keep the GUI skin's size. Both settings are read once at startup; see [Settings](settings.md). The log panel colours warning lines with `Accent`, so a red or grey accent makes warning lines hard to tell apart from errors or debug lines.

## Modules entry

The "MQDFramework Modules" entry (<xref:MQDFramework.UI.ModulesPanel>, priority 880) is always registered; the entry is named `ModulesPanel.ModName`, and a mod that registers its own section under that name replaces it. For every mod registered with the framework's <xref:MQDFramework.Modding.ModManager> it shows the mod name and one check box per module, ticked while the module is loaded. Clicking a check box does not load or unload anything inside the IMGUI event: it queues a request in a <xref:MQDFramework.Modding.ModuleToggleQueue>, and the plugin applies the queue in its next `Update`, so a click takes effect on the next frame. A request for a mod that was unregistered meanwhile, for an unknown module or one that already is in the requested state is logged once (a warning, or an error for an unknown module to load) and skipped; a module that throws is logged as an error. The module list is read once per frame (on the layout event) so the number of controls stays the same for the whole frame. Toggle states are not saved across restarts.

## The log panel

The "Log" section is collapsed until opened. It shows the log lines captured from BepInEx's logging (every source, not only the framework's) with these controls:

| Control | Behaviour |
| --- | --- |
| `Debug`, `Info`, `Warning`, `Error` | Show only lines at that level or above. The active level is tinted in the accent colour. The initial level is the `MinLogLevel` setting; clicking a button changes it for the current session only. |
| `Clear` | Empties the buffer. Lines logged afterwards appear normally. |
| `Auto-scroll` | On by default. Jumps to the newest line when new lines arrive. |

The built lines are cached and rebuilt only when the buffer changes (its `Revision`) or the level filter changes, so an idle panel does no per-frame formatting.

Lines are formatted `[HH:mm:ss] [Source] message` in local time and coloured by level (red errors, accent-coloured warnings, grey debug, white otherwise). A line longer than 1000 characters is cut and ends with `...`. The panel shows at most the latest 200 lines that pass the filter, in a scroll area of fixed height; an empty view says `(no log lines)`.

The captured lines are kept in a <xref:MQDFramework.Logging.LogRingBuffer> sized by `LogBufferSize`. When it is full, each new line replaces the oldest. The buffer starts listening during the framework's `Awake`, so it holds the lines logged from then on, including the framework's own `loaded` line. It is attached after the config is bound, so the warning about an invalid `ToggleKey` is written only to `LogOutput.log`.

## Errors in a draw callback

A draw callback that throws does not take the overlay down:

- The section shows a red row `<name> UI error: <message>` (the message is cut at 200 characters).
- The exception is logged at Error level as `<name> UI draw failed: <exception>`, at most once per second per mod name (an <xref:MQDFramework.Diagnostics.ErrorRateLimiter> keyed by the name; the framework's own keys, for the Log section and the overlay itself, start with a control character so a mod with a similar name never shares a slot with them).
- Layout groups that the callback opened and did not close (for example `GUILayout.BeginVertical` followed by a throw) are closed again so the rest of the window stays aligned. This reads Unity's internal layout state through reflection. If that is not available on the game's Unity version, one warning is logged ("Mod layout recovery is unavailable on this Unity version...") and a throw inside an open group can disturb the rest of the window. If a callback leaves more than 64 groups open, recovery gives up and a different warning says so ("A mod UI left more than 64 layout groups open...").
- An `ExitGUIException` (Unity's way of abandoning the current `OnGUI` call, for example after opening a modal dialog from inside a callback) is not shown as an error. The layout is restored and the exception is rethrown, as Unity expects.

### Limitations of the error isolation

- Only the vertical and scroll groups that `GUILayout` keeps on its layout stack are closed again. Groups opened with `GUILayout.BeginArea` or `GUI.BeginGroup` are not repaired, and neither is a callback that closes more groups than it opened. Close them in a `try`/`finally` in your callback.
- A draw callback must not throw only in some IMGUI passes. If it throws during the layout pass but not the repaint pass (or the other way round), the two passes draw a different number of controls and IMGUI may log errors for that frame. Make the callback's control flow independent of the event type: do not branch on `Event.current.type` in a way that can throw.

## Self-test entries

Setting `EnableSelfTest` to `true` ([Settings](settings.md)) registers three entries that exercise the overlay:

| Entry | Priority | What it does |
| --- | --- | --- |
| "MQDFramework Self-Test" | 1000 | A button with a click counter, a toggle and a slider (0 to 1). |
| "Self-Test (throws)" | 1001 | Always throws; it shows a red error row and about one log line per second. |
| "Self-Test (throws in group)" | 1002 | Opens two layout groups and then throws; the rest of the window keeps working. |

## The Tools panel

The "MQDFramework Tools" entry (<xref:MQDFramework.UI.ToolsPanel>, priority 900) is always registered. It has three buttons:

| Button | Effect |
| --- | --- |
| Dump scene (text) | Writes a text scene dump to a file and logs `Scene dump written to <path>`. |
| Dump scene (JSON) | The same, as JSON. |
| Dump overlay settings | Logs the framework's own settings (the `Settings` property of `FrameworkPlugin`), formatted by <xref:MQDFramework.Diagnostics.ReflectionDumper>. |

The panel runs only those three actions; it does not point `ReflectionDumper` at game objects. The file locations and dump formats are in [Diagnostics formats](diagnostics-formats.md).

## Installed Plugins entry

The "Installed Plugins" entry (<xref:MQDFramework.UI.PluginsPanel>, priority 890) is always registered. It lists every BepInEx plugin that is loaded, one line per plugin in the form `Name vVersion (guid)`, sorted by name ignoring case (the formatting is done by <xref:MQDFramework.Diagnostics.PluginListFormatter>). The framework appears in the list like any other plugin.

- The list comes from `Chainloader.PluginInfos`, so it contains plugins only: preloader patchers are not included.
- The list is built the first time the entry is drawn and then cached. The Refresh button discards the cache and reads `Chainloader.PluginInfos` again. Every plugin that BepInEx loaded at startup appears. A plugin loaded later (for example by ScriptEngine) appears after Refresh only if it is registered in `Chainloader.PluginInfos`; whether ScriptEngine does that has not been verified (see M12 in [Run the manual in-game checks](../how-to/run-manual-checks.md)).
- If the list cannot be built, the entry shows `Could not list the plugins; see the log.` and the exception is logged at Error level. The entry never throws into the overlay.
