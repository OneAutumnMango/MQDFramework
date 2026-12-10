---
title: Add a section and widgets to the overlay
---

# Add a section and widgets to the overlay

Register a mod with the framework so that it gets its own section in the in-game overlay, and draw controls in it.

## Prerequisites

- The framework installed in the game (see [Install BepInEx and the framework](install-framework.md)).
- A mod project that compiles against the framework (see [Write your first mod from scratch](../tutorials/first-mod.md) for the project file). The code on this page is `samples/SampleMod`, included from the compiled project.
- The .NET SDK and a Unity Mono game, as listed in [Compatibility](../reference/compatibility.md).

## Set up the project references

1. Set the `UnityEngine.Modules` package version in your project file to the game's Unity version.
2. Reference the `MQDModding.MQDFramework` package (see [Reference the framework from NuGet](reference-the-framework-from-nuget.md)). Offline, or without the package: reference `MQDFramework.dll` and `MQDFramework.Core.dll` from a release or from your own build as assembly references with `Private` set to `false`. Inside this repository, use a `ProjectReference` to `src/MQDFramework/MQDFramework.csproj` instead.

## Declare the plugin

1. Derive your plugin class from <xref:MQDFramework.Reload.ReloadableMod>.
2. Add a `[BepInPlugin]` attribute with a GUID that no other plugin uses. The framework's own GUID is in [Repository layout](../reference/repository-layout.md); do not reuse it.
3. Add `[BepInDependency]` with the framework's GUID so BepInEx loads the framework first.

## Register the overlay section

1. In `Awake`, call `RegisterMod` with the display name, a short description and your draw callback. An optional fourth argument sets the sort priority; lower values are listed first.
2. Make the display name unique among all mods.

[!code-csharp[](../../samples/SampleMod/SampleModPlugin.cs#register-mod)]

The sample also registers a module in `Awake`; see [Write a module](write-a-module.md). If you register without `ReloadableMod`, see [Set up hot reload](set-up-hot-reload.md).

## Draw widgets

1. Write the draw callback as a method with no parameters and no return value.
2. Draw with the static widgets of <xref:MQDFramework.UI.UIComponents>. The signatures are in [Overlay and UI](../reference/overlay-and-ui.md).
3. For `Toggle` and `Slider`, keep the state in a field, pass it in and assign the returned value back to the field.
4. For `Button`, test the returned `bool` in an `if`, because it is `true` only in the frame of the click.
5. Group controls with `UIComponents.Section` instead of raw `GUILayout.Begin*` calls.
6. Keep the callback fast and free of side effects other than reacting to input. When it runs is in [Overlay and UI](../reference/overlay-and-ui.md).

[!code-csharp[](../../samples/SampleMod/SampleModPlugin.cs#draw-ui)]

## Build and deploy the mod

1. Build the project.
2. Copy the built mod DLL into the game's `BepInEx/plugins` folder (a subfolder is fine).
3. To skip the copy while you iterate, set up hot reload instead: [Set up hot reload](set-up-hot-reload.md).

## Check the result

1. Start the game and press the overlay key.
2. Expand your section in the overlay. For `SampleMod` it is "Sample Mod": the button logs "Sample button clicked" and the log shows "Sample Module loaded" (checks M6 and M7 observed the "Sample Mod" section and the "Sample Module loaded" line in one game; clicking the sample button was not a separate check, see [Status and known issues](../reference/status-and-known-issues.md)).
3. If the section is missing, see [Troubleshoot problems](troubleshoot.md).
4. Drag the `//` box in the window's bottom-right corner to resize the overlay; the size is saved with the position. The "MQDFramework Modules" entry lists your mod's modules with a check box each, which loads or unloads a module on the next frame. Both are described in [Overlay and UI](../reference/overlay-and-ui.md).
