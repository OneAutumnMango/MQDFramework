# Manual in-game checks

These checks need a real game with BepInEx 5 installed, so CI cannot run them.
Record the result next to each item (`PASS`, `FAIL` with notes, or `NOT RUN`).

## Setup

1. Copy `Directory.Build.props.user.example` to `Directory.Build.props.user` and set
   `DeployDir` to the game's `BepInEx/plugins` folder (the folder must already exist).
   Each build then copies `MQDFramework.dll` and `MQDFramework.Core.dll` there.
2. The local test bed (MageQuit) ships with BepInEx disabled: `doorstop_config.ini.stop`
   has to be renamed to `doorstop_config.ini` to enable BepInEx. Ask the user before
   renaming it, and rename it back when the session ends.
3. The BepInEx log is `BepInEx/LogOutput.log` in the game folder. It is rewritten on every launch.
4. The old framework (`com.magequit.modframework`) is bound to F5 and can be loaded at the
   same time; MQDFramework uses F6 by default and a different plugin GUID, so they do not clash.

## Hot-reload setup

Needed for M6 and M7 (ask the user before installing anything in the game folder):

1. Download ScriptEngine from the BepInEx.Debug releases (`ScriptEngine.dll`) and put it in `BepInEx/plugins`.
2. Put `SampleMod.dll` (built from `samples/SampleMod`) in `BepInEx/scripts`, not in `plugins`.
   To have each build copy it there, set `ScriptsDeployDir` in `Directory.Build.props.user`
   (see `Directory.Build.props.user.example`); only `SampleMod.dll` is copied.
3. Launch the game once so ScriptEngine writes its config file (believed to be
   `BepInEx/config/com.bepis.bepinex.scriptengine.cfg`; unconfirmed until it is installed), then exit and edit it:
   - `[General] LoadOnStart = true` (default `false`; otherwise the sample is loaded only on the first reload).
   - `[AutoReload] EnableFileSystemWatcher = true` (default `false`). `AutoReloadDelay` defaults to 3 s, so a
     rebuilt DLL is applied about 3 s after the file changes.
   - ScriptEngine's `ReloadKey` defaults to F6, which is also MQDFramework's default overlay toggle. Change one of
     them first (for example set ScriptEngine's `ReloadKey` to F7, or MQDFramework's `ToggleKey`).
4. `MQDFramework.dll` and `MQDFramework.Core.dll` stay in `plugins` and are not reloaded.

## Checklist

### M1: plugin loads

- Launch the game; `LogOutput.log` contains `MQDFramework <version> loaded` (the version from `[BepInPlugin]` in `FrameworkPlugin.cs`, for example `MQDFramework 0.1.0 loaded`) and no `[Error` lines from `MQDFramework`.
- Status: `NOT RUN`

### M2: overlay toggle, drag and position

- F6 toggles the overlay; the window is draggable; closing and reopening in a later session restores the position.
- Status: `NOT RUN`

### M3: self-test entries and error isolation

- With `EnableSelfTest = true`: the self-test widgets (button, toggle, slider) work; "Self-Test (throws)" shows a red error row, the rest of the window keeps working, and `LogOutput.log` has about one error per second for it, not one per frame.
- Status: `NOT RUN`

### M3b: throwing inside open layout groups

- With `EnableSelfTest = true`: "Self-Test (throws in group)" shows a red error row; the rest of the window and the other mods keep working; `LogOutput.log` has no Unity layout errors ("EndLayoutGroup: BeginLayoutGroup must be called first" / "Invalid GUILayout state") beyond the rate-limited MQDFramework error line, and no "layout recovery is unavailable" warning.
- Status: `NOT RUN`

### M4: log panel

- The log panel shows the MQDFramework startup lines; the level filter hides lower levels; Clear empties it; the panel keeps working after the game logs 2000+ lines (buffer capped at 1000).
- Status: `NOT RUN`

### M5: scrolling with many entries

- With many registered entries the window scrolls at 800 px height instead of growing off-screen.
- Status: `NOT RUN`

### M6: hot reload picks up a new build

- Edit the label in `samples/SampleMod/SampleModPlugin.cs` to `Sample build 2` and rebuild (output copied to `BepInEx/scripts`) without restarting the game: the overlay shows `Sample build 2` and `LogOutput.log` shows exactly one "Sample Module loaded" per reload.
- Both orders in which ScriptEngine may swap the plugin are handled (old instance destroyed first, or new instance added
  first and the old one's deferred `OnDestroy` running later; see `docfx/articles/hot-reload.md`, "Reload order"). Note
  which one happened: a line `'Sample Mod' took over the registration of an earlier build of this plugin` means the new
  instance was added first; its absence means the old one was destroyed first.
- Status: `NOT RUN`

### M7: repeated reloads leave no stale entries

- Reload 5 times: the overlay still lists exactly one "Sample Mod" section (present, not missing, and no duplicate
  sections), and the log shows "Sample Module unloaded" then "Sample Module loaded" exactly once each per reload (no
  duplicates, no stale entries), in either reload order. No `already registered by another mod` error appears in the log
  after the 5 reloads.
- SampleMod applies no Harmony patches, so this check does not cover patch survival across reloads (that a new build's
  patches stay applied after the old build's cleanup). That is covered only by code review of the per-generation
  Harmony ids.
- Status: `NOT RUN`

### M8: scene dump files

- Open the "MQDFramework Tools" entry and click "Dump scene (text)": a `scene-<yyyyMMdd-HHmmss>.txt` file appears under `BepInEx/MQDFramework/dumps` and its path is logged. It contains inactive objects marked `[inactive]` and `DontDestroyOnLoad` objects (for example `MQDFrameworkOverlay`). Click "Dump scene (JSON)": the `.json` file parses with any JSON validator. Click "Dump overlay settings": the log shows the settings values.
- Status: `NOT RUN`

### M9: large scenes are bounded

- In a scene with more than 20000 objects (or with `MaxNodes` lowered to 50 temporarily in `ToolsPanel`), the dump ends with `(truncated: N nodes omitted)` and the game does not freeze noticeably.
- Status: `NOT RUN`

### M10: SafePatch isolates a bad patch

- Temporarily (do not commit) add a Harmony patch class to `SampleMod` that targets a method that does not exist, for example `[HarmonyPatch(typeof(UnityEngine.GameObject), "NoSuchMethod")]` with a prefix, and apply it together with a valid patch via `SafePatch.Apply(harmony, new[] { typeof(BadPatch), typeof(GoodPatch) }, log)` from `SampleModule.ApplyPatches`. The log shows one Error line for the bad patch and an `Applied 1/2 patches, 1 failed` summary, and the good patch still applies.
- Status: `NOT RUN`
