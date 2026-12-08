---
title: Work with settings
---

# Work with settings

Change the framework's settings in the config file, and read the loaded values from a mod's code.

## Prerequisites

- The framework installed and started at least once, so the config file exists (see [Install BepInEx and the framework](install-framework.md)).
- For reading settings from code: a mod project that references the framework (see [Add a section and widgets to the overlay](add-an-overlay-section.md)).

The keys, defaults and valid values are in [Settings](../reference/settings.md).

## Change a setting in the config file

1. Quit the game. The values are read when the plugin starts, and the overlay position (`WindowX` and `WindowY`) is rewritten when the game quits, so edits made while the game runs are overwritten or ignored.
2. Open the config file named in [Settings](../reference/settings.md) in a text editor.
3. Change the value of the key.
4. Save the file and start the game.

## Change the overlay key when it clashes with another mod

1. Quit the game.
2. In the config file, set `ToggleKey` to the name of an unused `UnityEngine.KeyCode`, for example `F7`.
3. Start the game and press the new key.
4. If the overlay does not appear, check `BepInEx/LogOutput.log` for the invalid-key warning described in [Settings](../reference/settings.md).

## Read the settings from a mod

1. Read the static `Settings` property of <xref:MQDFramework.FrameworkPlugin>. Its type is <xref:MQDFramework.Config.FrameworkSettings>, whose public fields have the names of the keys.
2. Check the value for `null` before use. The property is `null` when the framework failed to initialize.
3. Read the values in or after your plugin's `Awake`. They are loaded and normalized when the framework starts. Only `WindowX` and `WindowY` change afterwards (see [Settings](../reference/settings.md)). Treat the object as read-only: it is shared with the framework, and assigning to a field does not write the config file.
4. Add `[BepInDependency]` on the framework's GUID (see [Repository layout](../reference/repository-layout.md)) so BepInEx starts the framework first.

To print the loaded values in the running game, press the "Dump overlay settings" button in the Tools panel of the overlay ([Overlay and UI](../reference/overlay-and-ui.md)).

## Next steps

- Look up every key and its default: [Settings](../reference/settings.md).
- Add your mod's section to the overlay: [Add a section and widgets to the overlay](add-an-overlay-section.md).
