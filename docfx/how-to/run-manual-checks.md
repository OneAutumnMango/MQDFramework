---
title: Run the manual in-game checks
---

# Run the manual in-game checks

Run the checklist M1 to M16 (and M3b) against a real game with BepInEx 5 installed, then record each result. These checks cover what the unit tests cannot (see [Run the unit tests and the lint check](run-unit-tests.md)): the overlay, UI components, log panel, hot reload, scene dumps, <xref:MQDFramework.Patching.SafePatch>, asset bundle loading and the config binding. CI cannot run them either, because they need a game.

| Check | What it verifies |
| --- | --- |
| M1 | The plugin loads (`MQDFramework <version> loaded`, no errors in the log) |
| M2 | Overlay toggle, drag, and position persistence |
| M3 | Self-test entries and error isolation |
| M3b | A throw inside open layout groups |
| M4 | Log panel: level filter, clear, bounded buffer |
| M5 | Scrolling with many entries |
| M6 | Hot reload picks up a new build |
| M7 | Repeated reloads leave no stale entries |
| M8 | Scene dump files |
| M9 | Dumps stay bounded in large scenes |
| M10 | `SafePatch` isolates a bad patch |
| M11 | Startup logs the game and Unity version; `GameVersion.Check` warns once on mismatch |
| M12 | The Installed Plugins entry lists plugins and Refresh rebuilds the list without error |
| M13 | A bundle loads, and it and its content entry are released on hot reload |
| M14 | The MQDFramework Modules entry toggles a module on and off |
| M15 | The overlay window resizes by its corner handle and keeps its size after a restart |
| M16 | `FontSize` and `AccentColor` change the overlay look; an invalid colour falls back with one warning |

## Prerequisites

- A game you may modify, with BepInEx 5 installed (see [Install BepInEx and the framework](install-framework.md)).
- The framework: either a release zip (see [Install BepInEx and the framework](install-framework.md)) or the framework source (see [Compatibility](../reference/compatibility.md) for the tool versions).
- For M6, M7 and M13 only: ScriptEngine and the sample mod set up as described in [Set up hot reload](set-up-hot-reload.md), including the framework DLLs in `BepInEx/core` and the `.pdb` next to the sample.
- For M13 only: a small asset bundle built in the game's Unity version (see [Load asset bundles](load-asset-bundles.md#build-a-bundle-in-the-unity-editor)) that contains at least one asset, saved as `SampleMod.bundle` next to `SampleMod.dll` in `BepInEx/scripts`.

## Prepare the game

1. If the game folder contains `doorstop_config.ini.stop`, BepInEx is switched off; rename it to `doorstop_config.ini` for the session and rename it back afterwards.
2. Note where the BepInEx log is: `BepInEx/LogOutput.log` in the game folder. It is rewritten on every launch.
3. If another plugin already uses the overlay key, change the `ToggleKey` setting (see [Settings](../reference/settings.md)).

### With a release

Use this for M1, M2, M11 and M12, and for any check that does not need the sample mod.

1. Install the release zip as described in [Install BepInEx and the framework](install-framework.md) and launch the game.

### From source

Use this for all checks, including the ones that use `samples/SampleMod` (M6, M7, M10 and M13).

1. Copy `Directory.Build.props.user.example` to `Directory.Build.props.user` and set `DeployDir` to the game's `BepInEx/plugins` folder (the folder must already exist). Each build then copies `MQDFramework.dll` and `MQDFramework.Core.dll` there. See [Deploy the framework automatically](deploy-automatically.md).
2. For M6, M7 and M13, follow [Set up hot reload](set-up-hot-reload.md) and deploy `samples/SampleMod` to `BepInEx/scripts` with `ScriptsDeployDir`. If ScriptEngine's `ReloadKey` clashes with the overlay key (`ToggleKey`, see [Settings](../reference/settings.md)), change one of them first. How long ScriptEngine waits before applying a rebuilt DLL is in [Set up hot reload](set-up-hot-reload.md).
3. Build with `dotnet build MQDFramework.sln -c Release` and launch the game.

## Run the checks

For each check, follow the steps, compare with the expected result, and then [record the result](#record-the-results).

### M1: plugin loads

1. Launch the game.
2. Open `LogOutput.log`. It contains `MQDFramework <version> loaded`, where `<version>` is the one in `[BepInPlugin]` in `FrameworkPlugin.cs`, and no `[Error` lines from `MQDFramework`.

### M2: overlay toggle, drag and position

1. Press the overlay key (the `ToggleKey` setting, see [Settings](../reference/settings.md)) to toggle the overlay.
2. Drag the window to a new position.
3. Quit the game from its own menu (do not kill the process) and start it again. The window is back at the position you left it. The position is saved when the overlay is hidden or when the game quits normally; a killed process loses a position that was not saved yet.

### M3: self-test entries and error isolation

1. Set `EnableSelfTest` to `true` in the config file ([Settings](../reference/settings.md)) and launch the game.
2. Use the self-test widgets (button, toggle, slider). They work.
3. Look at "Self-Test (throws)". It shows a red error row, and the rest of the window keeps working.
4. In `LogOutput.log`, the entry has about one error per second, not one per frame.

### M3b: throwing inside open layout groups

1. With `EnableSelfTest = true`, look at "Self-Test (throws in group)". It shows a red error row.
2. The rest of the window and the other mods keep working.
3. `LogOutput.log` has no Unity layout errors ("EndLayoutGroup: BeginLayoutGroup must be called first" or "Invalid GUILayout state") beyond the rate-limited MQDFramework error line, and no "layout recovery is unavailable" warning.

### M4: log panel

1. Open the log panel. It shows the MQDFramework startup lines.
2. Raise the level filter. Lower levels disappear.
3. Click Clear. The panel empties.
4. Make the game log more lines than the buffer holds (`LogBufferSize`, see [Settings](../reference/settings.md)). The panel keeps working and drops the oldest lines.

### M5: scrolling with many entries

1. Register many overlay entries.
2. The window scrolls at its maximum height (`MaxWindowHeight`, see [Settings](../reference/settings.md)) instead of growing off-screen.

### M6: hot reload picks up a new build

1. Edit the label in `samples/SampleMod/SampleModPlugin.cs` to `Sample build 2`.
2. Rebuild without restarting the game, with the output copied to `BepInEx/scripts`.
3. The overlay shows `Sample build 2`, and `LogOutput.log` shows exactly one "Sample Module loaded" per reload.
4. Note which reload order happened, since both are meant to work (see [Hot reload](../explanation/hot-reload.md)). The line `'Sample Mod' took over the registration of an earlier build of this plugin` means the new instance was added first; its absence means the old one was destroyed first.

### M7: repeated reloads leave no stale entries

1. Reload five times.
2. The overlay still lists exactly one "Sample Mod" section: present, not missing, and no duplicate sections.
3. The log shows "Sample Module unloaded" and then "Sample Module loaded" exactly once each per reload, in either reload order.
4. No `already registered by another mod` error appears in the log after the five reloads.

`SampleMod` applies no Harmony patches, so this check does not show that a new build's patches stay applied after the old build's cleanup. That is covered only by code review of the per-generation Harmony ids.

### M8: scene dump files

1. Open the "MQDFramework Tools" entry and click "Dump scene (text)".
2. A `scene-<yyyyMMdd-HHmmss>.txt` file appears under `BepInEx/MQDFramework/dumps` and its path is logged. It contains inactive objects marked `[inactive]` and `DontDestroyOnLoad` objects (for example `MQDFrameworkOverlay`).
3. Click "Dump scene (JSON)". The `.json` file parses with any JSON validator.
4. Click "Dump overlay settings". The log shows the settings values. (This runs `ReflectionDumper` on the framework's own settings. On MageQuit this step logged every settings value; see [Status and known issues](../reference/status-and-known-issues.md).)

### M9: large scenes are bounded

1. Open a scene with more objects than `MaxNodes` (see [Diagnostics formats](../reference/diagnostics-formats.md)), or temporarily lower `MaxNodes` to 50 in `ToolsPanel`.
2. Dump the scene. The dump ends with `(truncated: N nodes omitted)` and the game does not freeze noticeably.

### M10: SafePatch isolates a bad patch

1. Temporarily (do not commit) add a Harmony patch class to `SampleMod` that targets a method that does not exist, for example `[HarmonyPatch(typeof(UnityEngine.GameObject), "NoSuchMethod")]` with a prefix.
2. Apply it together with a valid patch from `SampleModule.ApplyPatches`: `SafePatch.Apply(harmony, new[] { typeof(BadPatch), typeof(GoodPatch) }, log)`.
3. The log shows one Error line for the bad patch and the summary line (both in [Diagnostics formats](../reference/diagnostics-formats.md)), and the good patch still applies.
4. Remove the temporary patch class.

### M11: game and Unity version, and the build check

1. Start the game. After the `MQDFramework <version> loaded` line, `LogOutput.log` contains `Game version <x>, Unity <y>` with the real values of the running game.
2. From a test mod, call `GameVersion.Check("Test", "0.0.0-nomatch")` twice (see [Compatibility](../reference/compatibility.md#game-build-check)). A mod made from the template can instead set `ExpectedGameVersion` in `Plugin.cs` to `0.0.0-nomatch`; the template calls `Check` once, so add a second `GameVersion.Check` call for the "second call logs nothing" part.
3. Exactly one warning appears: `Mod 'Test' expects game version '0.0.0-nomatch' but the running build is '<x>'; it may not work on this build.` The second call logs nothing, and the mod keeps running.

### M12: Installed Plugins entry

1. Open the overlay. The "Installed Plugins" section lists `MQDFramework` with its version and GUID (`MQDFramework vX.Y.Z (guid)`), plus every other installed plugin, sorted by name.
2. Press Refresh. No error row appears in the section, the log has no `Could not build the plugin list` line, and the list is still shown.
3. Optional observation: load a plugin after startup, for example by reloading a mod with ScriptEngine (see [Set up hot reload](set-up-hot-reload.md)), then press Refresh again and note whether that plugin appears. Record the answer (appeared or did not appear) with the result. It is not a pass criterion: the list shows what is in `Chainloader.PluginInfos`, so a plugin loaded later appears only if BepInEx registered it there (see [Overlay and UI](../reference/overlay-and-ui.md#installed-plugins-entry)).

### M13: asset bundle and content registry

The sample mod demonstrates the content registry and the bundle loader (<xref:MQDFramework.Assets.BundleLoader>) from `OnEnable` so that the Awake snippet in the documentation stays unchanged; real mods register from `Awake`. Neither has an in-game result yet, so this check is `NOT RUN` until you record it. Use the prerequisites above: `SampleMod.bundle` next to `SampleMod.dll`, containing at least one asset.

1. Start the game. `LogOutput.log` contains `Sample bundle loaded: <n> assets` and `Content 'sample:thing' owner: <the plugin GUID>` (`com.mqdframework.samplemod`), once each.
2. Reload by rebuilding SampleMod (see [Set up hot reload](set-up-hot-reload.md)). The log contains exactly one new `Sample bundle loaded` line, and Unity logs no error about a bundle that is already loaded. Note which reload order happened. The line `Asset bundle '<path>' of an earlier build (generation <n>) of this plugin was unloaded; generation <m> took it over.` appears only if the new build loaded the bundle before the old build was destroyed (ScriptEngine adds the new plugin, so its `Awake` and `OnEnable` run, while the old plugin's `Destroy` is deferred). Its absence is not a failure; it means the old build was destroyed first. Record which order you saw.
3. Repeat the reload five times. The log shows no error, each reload adds exactly one `Sample bundle loaded` line, and the `Content 'sample:thing' owner:` line is the same every time.
4. Observation: while the game runs, rebuild SampleMod with a changed `SampleMod.bundle` (replace the file as part of the build or by hand) and note whether Unity keeps the bundle file locked, so that the copy fails or the old bundle stays in use. This is not a pass criterion; record what you saw.
5. Remove `SampleMod.bundle` from `BepInEx/scripts` and reload. The log contains `No SampleMod.bundle next to the plugin; skipping the bundle demo`, and Unity's log shows no leaked-bundle error (for example, a message that an asset bundle was not unloaded).

Record `PASS`, `FAIL` with notes, or `NOT RUN`, and the reload order seen in step 2.

### M14: module toggle

Needs a mod that registers at least one module, for example `samples/SampleMod` (see [Run from source](#from-source)). This check is `NOT RUN` until you record it.

1. Open the overlay and expand the "MQDFramework Modules" entry. Each registered mod is listed with one check box per module; a check box is ticked when the module is loaded.
2. Untick a loaded module. Within a frame the box stays unticked, and the log contains no error. If the module's `OnUnload` logs something, that line appears.
3. Tick it again. The box stays ticked and the module's `OnLoad` runs (a log line from it, if it writes one).
4. Click the same box several times quickly. The final box state matches the module's real state (the module log lines alternate load and unload), and there is no `[Error` line from `MQDFramework`.
5. Close and reopen the overlay. The box states are unchanged. The states are not saved: after restarting the game every module has its initial state again.

Record `PASS`, `FAIL` with notes, or `NOT RUN`.

### M15: resize and persistence

The window is only as tall as its content until the content exceeds `MaxWindowHeight`; the height changes you can see happen only while the content scrolls. To see them, open several sections and the Log section first (or set `MaxWindowHeight = 300` in the config file).

1. Open the overlay. A small `//` box is in the bottom-right corner of the window.
2. With enough sections open that the content scrolls, drag the box to the right and down. The window grows with the mouse (height up to the screen size); release the button and it keeps its size.
3. Drag it left and up. The window stops at 200 pixels wide and 200 high, and the content scrolls inside it. Drag it past the screen edge: the window does not grow beyond the screen size.
4. Collapse sections until the window is shorter than `MaxWindowHeight` (no scroll bar). Drag the box sideways only. The width changes, the height stays that of the content, and after step 6 (the config file is written when the overlay is hidden or the game quits) `MaxWindowHeight` in the config file is unchanged from what it was before this step. Then drag the box upwards from the bottom-right handle: `MaxWindowHeight` is lowered at once (read it again after step 6), and the content scrolls once the new maximum is below the content height plus the window chrome.
5. Drag the window by its title bar. It still moves, and the resize box still works afterwards. Press the mouse button on the box and hide the overlay with the toggle key before releasing: after reopening, the window does not follow the mouse and other buttons still respond. Release the button outside the window during a drag: the drag ends.
6. Hide the overlay with the toggle key, then quit the game from its own menu and start it again. `WindowWidth` and `MaxWindowHeight` in `BepInEx/config/com.mqdframework.core.cfg` hold the sizes you left, and the window opens at that width.

Record `PASS`, `FAIL` with notes, or `NOT RUN`.

### M16: style settings

1. Quit the game. In `BepInEx/config/com.mqdframework.core.cfg` set `FontSize = 20` and `AccentColor = #40C0FF` in the `[Style]` section, then start the game.
2. Open the overlay. Section headers and labels use the larger font, and the headings (for example in the Tools entry) and the active log level button are blue instead of gold.
3. Quit, set `FontSize = 0` and `AccentColor = #FFD740`. The overlay looks as it did before the change (default font, gold accent). Observation: record which controls ignore `FontSize` (buttons, check boxes and sliders are expected to keep the default size).
4. Quit, set `AccentColor = blue` and start the game. `LogOutput.log` has exactly one `Invalid AccentColor 'blue'; falling back to #FFD740.` warning, and the accent is gold.
5. Quit, set `FontSize = 99`. The overlay uses a font size of 32 (and `FontSize = 3` gives 8). Restore the defaults afterwards.

Record `PASS`, `FAIL` with notes, or `NOT RUN`.

## Record the results

1. For each check, note `PASS`, `FAIL` with notes, or `NOT RUN`.
2. Record the result in the table in [Status and known issues](../reference/status-and-known-issues.md).
3. Rename `doorstop_config.ini` back to `doorstop_config.ini.stop` if you enabled BepInEx for the session.
