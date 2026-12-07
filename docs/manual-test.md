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

## Checklist

### M1: plugin loads

- Launch the game; `LogOutput.log` contains `MQDFramework 0.1.0 loaded` and no `[Error` lines from `MQDFramework`.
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

