---
title: Make a mod from the template
---

# Make a mod from the template

In this tutorial you create a mod called `CoolMod` from the `MQDTemplate` project template, build it and install it in a game. The template is the fastest way to start a mod: it gives you a project that already references the framework, with a hot-reload-ready plugin class, an overlay section and one example module.

At the end you have `CoolMod.dll` built in `CoolMod\CoolMod\bin\Release\net472`, installed in the game's `BepInEx\plugins` folder, and a log line from the running mod. To write the same mod by hand instead, see [Write your first mod from scratch](first-mod.md). The paths and commands in this tutorial assume Windows and PowerShell.

## Prerequisites

- The .NET SDK 9.0 or later (`dotnet --version` prints the version).
- git, only if you install the template from a clone (the fallback in step 1).
- Internet access: step 1 installs the template from NuGet and the first build restores the framework from NuGet (or a local feed, see [Reference the framework from NuGet](../how-to/reference-the-framework-from-nuget.md#use-a-local-feed-offline)).
- A Unity game with the Mono scripting backend, with BepInEx 5 and the framework installed. Follow [Install BepInEx and the framework](../how-to/install-framework.md) if you have not done this.

## 1. Install the template

Install the template from NuGet, where it is published as the package `MQDModding.MQDTemplate`:

```powershell
dotnet new install MQDModding.MQDTemplate
```

Check: the output of `dotnet new install` lists `MQDFramework Mod` with the short name `mqd-mod`. `dotnet new list mqd-mod` shows one row. Installing a specific version, updating and uninstalling are in [Install the template from NuGet](../how-to/install-the-template-from-nuget.md). Without access to nuget.org, or if `dotnet new list mqd-mod` shows two rows, see [Install the template from NuGet](../how-to/install-the-template-from-nuget.md#install-from-a-clone).

## 2. Create the mod

Run this in the folder where you keep your projects:

```powershell
dotnet new mqd-mod --name CoolMod --guid com.yourname.coolmod --modDescription "Adds cool things to the game."
cd CoolMod
```

| Parameter | Replaces |
| --- | --- |
| `--name` | The placeholder name `MyMod` everywhere: folder, solution, project, namespace, plugin class (`CoolModPlugin`), assembly and mod name. Required. It must be a valid C# identifier: letters, digits and underscores, not starting with a digit. A name such as `3dMod` or `Cool-Mod` scaffolds a project that does not build. |
| `--guid` | The BepInEx plugin GUID in `Plugin.cs`. Make it unique, in reverse-domain form. |
| `--modDescription` | The description shown in the overlay entry. |
| `--no-tutorial` | Optional switch. Leaves the explanatory comments out of the generated project files and example code. |
| `--library` | Optional switch. Adds NuGet package metadata to the mod project so it can be packed as a library. Nothing is packed or published automatically. |
| `--publicize` | Optional switch. Publicizes `Assembly-CSharp` so internal game members can be used. It takes effect only when the build finds the game's `Managed` folder through `GameDir`. |

If the command fails with the "conflicting" error, see [Fix a short-name clash](../how-to/install-the-template-from-nuget.md#fix-a-short-name-clash).

Check: the `CoolMod` folder holds `CoolMod.sln`, a `CoolMod` project folder with `CoolMod.csproj`, `Plugin.cs` and `Patches\ExampleModule.cs`, and a `scripts` folder. No file contains the text `MyMod`.

## 3. Build

Run this in the `CoolMod` folder:

```powershell
dotnet build -c Release
```

The first build restores the `MQDModding.MQDFramework` package (the version set by `MQDFrameworkVersion` in `CoolMod.csproj`) from NuGet into your NuGet package cache. It is used only to compile: nothing from it is copied into your output. Later builds do not download it again.

Check: the output contains `0 Error(s)` and a line `CoolMod -> ` followed by a path that ends in `CoolMod\CoolMod\bin\Release\net472\CoolMod.dll` (the project folder inside the solution folder). If the restore fails with `NU1101: Unable to find package MQDModding.MQDFramework`, see [Set up CI and releases for your mod](../how-to/set-up-ci-for-your-mod.md#framework-package-restore-fails) for the local feed and the `MQDLibsDir` (loose DLLs) workaround.

## 4. Deploy to the game

Build again with `PluginsDeployDir` set to the game's existing `BepInEx\plugins` folder (the copy is skipped when the folder does not exist). Replace the path with your own:

```powershell
dotnet build -c Release -p:PluginsDeployDir="C:\Games\MyGame\BepInEx\plugins"
```

The build copies `CoolMod.dll` to `BepInEx\plugins\CoolMod\CoolMod.dll`. Check: the build output contains `[CoolMod] Deployed to` followed by that folder.

Start the game, then open `BepInEx\LogOutput.log` in the game folder. Check: the log contains the line `CoolMod v1.0.0 ready.`. If it does not, see [Troubleshoot problems](../how-to/troubleshoot.md).

To put the folder in a file instead of the command line, copy `Config.Build.user.props.template` to `Config.Build.user.props` (gitignored) in the `CoolMod` folder (next to `CoolMod.sln`) and set `PluginsDeployDir` there. Set only one of `ScriptsDeployDir` and `PluginsDeployDir`; see [Mod template reference](../reference/mod-template.md#run-it-in-a-game). The template's file ships `ScriptsDeployDir` active and `PluginsDeployDir` commented out, so for a normal install comment out the first and enable the second.

## 5. Open the overlay

Press `F6` in the running game, which is the default overlay key (see [Settings](../reference/settings.md) to change it). The overlay window lists mods by name; the template registers one overlay entry named after your mod, `CoolMod`, with the description you passed in step 2.

Check: the overlay shows a `CoolMod` section. Expanded, it shows the description, a `CoolMod v1.0.0` label and a "Log a message" button.

## 6. Set the game version check (optional)

The template can warn when the running game build is not the one you built the mod for. The check is off while `ExpectedGameVersion` in `Plugin.cs` is empty. To turn it on, copy the value from the `Game version <x>` line in `BepInEx\LogOutput.log` (the line `Game version 1.0.0.42, Unity 2018.4.0f1` gives `1.0.0.42`) into `ExpectedGameVersion`, rebuild and deploy. Use the logged value, not the version the game shows in its menu: they can differ. On the game this was run on, the log said `1.0.0.42` and the menu said `2.4.7`.

Check: after a start with a matching value the log has no warning. A value that does not match logs one warning, `Mod 'CoolMod' expects game version '<expected>' but the running build is '<x>'; it may not work on this build.`, and the mod keeps running.

## 7. Next steps

- Replace the example module with your own: [Write a module](../how-to/write-a-module.md).
- Rebuild without restarting the game, using the template's `ScriptsDeployDir` property: [Set up hot reload](../how-to/set-up-hot-reload.md).
- Build and package the mod on GitHub, and publish a release on a tag: [Set up CI and releases for your mod](../how-to/set-up-ci-for-your-mod.md).
- Upload the packaged mod: [Publish to Nexus Mods](../how-to/publish-to-nexus.md).
- Look up the scaffold parameters, deploy folders, `GameDir` and `ManagedDir` handling, the generated CI workflows and the framework version places: [Mod template reference](../reference/mod-template.md).
- Keep the plugin GUID and mod name the same between builds, and release what the mod creates: [Make a mod reload-safe](../how-to/make-a-mod-reload-safe.md).
