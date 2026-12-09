---
_layout: landing
title: MQDFramework
---

# MQDFramework

MQDFramework is a game-agnostic modding framework for Unity Mono games, built on BepInEx 5 and Harmony. It gives mods a shared in-game overlay with a log panel, module and settings management, support for rebuilding a mod while the game runs, and helpers for finding objects, dumping scenes and inspecting types.

## Make a mod

Start from the [MQDTemplate](https://github.com/OneAutumnMango/MQDTemplate) project template. It needs the .NET SDK 9.0 or later and internet access. Install it from NuGet (once the package is published; to install from a clone instead, see [Install the template from NuGet](how-to/install-the-template-from-nuget.md#install-from-a-clone)):

```powershell
dotnet new install MQDModding.MQDTemplate
dotnet new mqd-mod --name CoolMod --guid com.yourname.coolmod --modDescription "Adds cool things to the game."
```

Then follow [Make a mod from the template](tutorials/mod-from-template.md). The scaffolded mod includes GitHub workflows that build it and package the Nexus zip; see [Set up CI and releases for your mod](how-to/set-up-ci-for-your-mod.md).

Verified in a Unity 2018.4 Mono game on 2026-12-08 (checks M1-M11; M12 not run); see [Status and known issues](reference/status-and-known-issues.md).

## Learn the framework

- [Tutorials](tutorials/index.md): learn by doing. Each walks one fixed path, to a mod made from the template, a mod written from scratch, or a module test that passes.
- [How-to guides](how-to/index.md): get a task done, such as installing the framework, adding an overlay section or setting up CI for a mod.
- [Reference](reference/index.md): look a fact up, such as settings, defaults, formats, commands and known issues. See also the [API reference](xref:MQDFramework.Modding) for every public type and member.
- [Explanation](explanation/index.md): understand why. It covers what the framework is, how its three projects fit together and the reasoning behind error handling and hot reload.

## Contribute to the framework

```powershell
dotnet build MQDFramework.sln -c Release
dotnet test tests/MQDFramework.Tests -c Release
dotnet format MQDFramework.sln --verify-no-changes --severity warn
```

See [Repository layout](reference/repository-layout.md) for the directories, scripts and workflows, and [Release a new version](how-to/release.md) for the release steps.
