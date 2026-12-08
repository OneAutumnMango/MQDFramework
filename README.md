# MQDFramework

Game-agnostic modding framework for a Unity Mono game (BepInEx 5 + Harmony): a shared in-game overlay with a log panel, module and settings management, hot-reloadable mods, and helpers for finding objects, dumping scenes and inspecting types.

Verified in a Unity 2018.4 Mono game on 2026-12-08 (checks M1-M11; M12 not run); see [Status and known issues](docfx/reference/status-and-known-issues.md). Progress: [PROGRESS.md](PROGRESS.md).

## Make a mod

Start from the [MQDTemplate](https://github.com/OneAutumnMango/MQDTemplate) project template. It needs the .NET SDK 9.0 or later, git and access to clone the template repository:

```powershell
git clone https://github.com/OneAutumnMango/MQDTemplate.git
dotnet new install .\MQDTemplate
dotnet new mqd-mod --name CoolMod --guid com.yourname.coolmod --modDescription "Adds cool things to the game."
```

Then follow [Make a mod from the template](docfx/tutorials/mod-from-template.md). The scaffolded mod includes GitHub workflows that build it and package the Nexus zip; see [Set up CI and releases for your mod](docfx/how-to/set-up-ci-for-your-mod.md).

## Learn the framework

- [Tutorials](docfx/tutorials/index.md): learn by making a mod from the template or from scratch, and by testing a module.
- [How-to guides](docfx/how-to/index.md): steps for a specific goal.
- [Reference](docfx/reference/index.md): settings, formats, commands and the API.
- [Explanation](docfx/explanation/index.md): what the framework is and why it is built this way.

## Contribute to the framework

```powershell
dotnet build MQDFramework.sln -c Release
dotnet test tests/MQDFramework.Tests -c Release
dotnet format MQDFramework.sln --verify-no-changes --severity warn
```

See [Repository layout](docfx/reference/repository-layout.md) for the directories, scripts and workflows, and [Release a new version](docfx/how-to/release.md) for the release steps.
