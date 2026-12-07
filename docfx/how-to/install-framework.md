---
title: Install BepInEx and the framework
---

# Install BepInEx and the framework

Follow these steps to get BepInEx 5 and MQDFramework running in a Unity game and to see the overlay.

## Prerequisites

- A Unity game that uses the Mono scripting backend, with a BepInEx and .NET combination listed in [Compatibility](../reference/compatibility.md).
- To build the framework from source: the .NET SDK version listed in Compatibility.

## Install BepInEx

1. Download the [BepInEx 5.4.x release](https://github.com/BepInEx/BepInEx/releases) that matches the game (x64 or x86).
2. Extract it into the game folder, next to the game's executable.
3. Start the game once and quit.
4. Check that `BepInEx/LogOutput.log` exists in the game folder. If it does not, BepInEx is not running; see [Troubleshoot problems](troubleshoot.md).

## Install the framework from a release

1. Download the BepInEx zip from the project's releases. The release file names are in the `scripts/package.sh` row of [Repository layout](../reference/repository-layout.md).
2. Extract the zip into the game folder. It contains a ready-made `BepInEx/plugins/MQDFramework/` folder.
3. Check that both `MQDFramework.dll` and `MQDFramework.Core.dll` are in `BepInEx/plugins/MQDFramework/`. Both must be present; the plugin cannot start without the Core library.

## Build the framework from source

Use this instead of a release.

1. Get the MQDFramework source folder, for example by cloning the repository, and open a terminal in its root.
2. Run `dotnet build MQDFramework.sln -c Release`.
3. Copy `MQDFramework.dll` and `MQDFramework.Core.dll` from `src/MQDFramework/bin/Release/net472/` into the game's `BepInEx/plugins` folder (or a subfolder of it). Copy both; the plugin cannot start without the Core library.

To copy the files on every build instead, see [Deploy the framework automatically](deploy-automatically.md).

## Confirm that it loads

1. Start the game.
2. Open `BepInEx/LogOutput.log` in the game folder. It is rewritten on every launch.
3. Look for the line `MQDFramework <version> loaded`, where `<version>` is the plugin version. If the line `MQDFramework failed to initialize` appears instead, the message after it names the failure; see [Troubleshoot problems](troubleshoot.md). The loaded line shows that `Awake` finished; whether the framework loads in a given game is unverified, see [Status and known issues](../reference/status-and-known-issues.md).
4. Check that the config file exists. Its location is in [Settings](../reference/settings.md).

## Open the overlay

1. Press the overlay key in the running game (`ToggleKey`; its default is in [Settings](../reference/settings.md)). The "MQDFramework" window appears.
2. Drag the window by its title bar.
3. Press the key again to hide it. The window position is saved to the config file.

To use another key, change `ToggleKey` as described in [Work with settings](work-with-settings.md).

## Next steps

- Add your own mod: [Add a section and widgets to the overlay](add-an-overlay-section.md).
- Learn how the window and its sections are laid out: [Overlay and UI](../reference/overlay-and-ui.md).
