---
title: Install BepInEx and the framework
---

# Install BepInEx and the framework

Follow these steps to get BepInEx 5 and MQDFramework running in a Unity game and to see the overlay.

## Prerequisites

- A Unity game that uses the Mono scripting backend. BepInEx 5.4.x is installed below; the supported versions are in [Compatibility](../reference/compatibility.md).
- To build the framework from source: the .NET SDK version listed in Compatibility.

## Install BepInEx

If the game already has BepInEx 5 (a `BepInEx` folder next to the game's executable), do not install it again. Check that the game folder holds `doorstop_config.ini`: BepInEx can be present but switched off by the file name `doorstop_config.ini.stop`. Rename it to `doorstop_config.ini` to switch BepInEx on (rename it back to switch it off), then go on to "Install the framework from a release".

1. Download the [BepInEx 5.4.x release](https://github.com/BepInEx/BepInEx/releases) that matches the game (x64 or x86).
2. Extract it into the game folder, next to the game's executable. For example, with the game in `C:\Games\MyGame` (replace the zip file name with the one you downloaded):

   ```powershell
   Expand-Archive -Path ".\BepInEx-zip-you-downloaded.zip" -DestinationPath "C:\Games\MyGame"
   ```

3. Start the game once and quit.
4. Check that `BepInEx/LogOutput.log` exists in the game folder. If it does not, BepInEx is not running; see [Troubleshoot problems](troubleshoot.md).

## Install the framework from a release

1. Download `MQDFramework-0.2.0-BepInEx.zip` from the [0.2.0 release](https://github.com/OneAutumnMango/MQDFramework/releases/tag/0.2.0) (the latest release has the same file name with its own version). The zip holds `BepInEx/plugins/MQDFramework/` with `MQDFramework.dll`, `MQDFramework.Core.dll` and `LICENSE`, and no game files. The other release files are listed in the `scripts/package.sh` row of [Repository layout](../reference/repository-layout.md).
2. Extract the zip into the game folder. For example, with the game in `C:\Games\MyGame`:

   ```powershell
   Expand-Archive -Path .\MQDFramework-0.2.0-BepInEx.zip -DestinationPath "C:\Games\MyGame"
   ```

3. Check that both `MQDFramework.dll` and `MQDFramework.Core.dll` are in `BepInEx/plugins/MQDFramework/`. Both must be present; the plugin cannot start without the Core library.

## Compile a mod against the framework

The release zip installs the framework in the game. To compile your own mod against it, add `<PackageReference Include="MQDModding.MQDFramework" Version="0.2.0" />` to the mod project (see [Reference the framework from NuGet](reference-the-framework-from-nuget.md)), or reference the loose DLLs from the release.

## Build the framework from source

Use this instead of a release.

1. Get the MQDFramework source folder, for example by cloning the repository, and open a terminal in its root.
2. Run `dotnet build MQDFramework.sln -c Release`.
3. Copy `MQDFramework.dll` and `MQDFramework.Core.dll` from `src/MQDFramework/bin/Release/net472/` into the game's `BepInEx/plugins` folder (or a subfolder of it). Copy both; the plugin cannot start without the Core library.

To copy the files on every build instead, see [Deploy the framework automatically](deploy-automatically.md).

## Confirm that it loads

1. Start the game.
2. Open `BepInEx/LogOutput.log` in the game folder. It is rewritten on every launch.
3. Look for the line `MQDFramework <version> loaded`, where `<version>` is the plugin version. If the line `MQDFramework failed to initialize` appears instead, the message after it names the failure; see [Troubleshoot problems](troubleshoot.md). The loaded line shows that `Awake` finished; the framework loaded in at least one Unity 2018.4 Mono game (check M1) and has not been tried in other games, see [Status and known issues](../reference/status-and-known-issues.md).
4. Check that the config file exists. Its location is in [Settings](../reference/settings.md).

## Open the overlay

1. Press the overlay key in the running game (`ToggleKey`; its default is in [Settings](../reference/settings.md)). The "MQDFramework" window appears.
2. Drag the window by its title bar.
3. Press the key again to hide it.

To use another key, change `ToggleKey` as described in [Work with settings](work-with-settings.md).

## Next steps

- Add your own mod: [Add a section and widgets to the overlay](add-an-overlay-section.md).
- Learn how the window and its sections are laid out: [Overlay and UI](../reference/overlay-and-ui.md).
