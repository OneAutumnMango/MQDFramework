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
