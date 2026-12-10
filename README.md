# MQDFramework

Game-agnostic modding framework for a Unity Mono game (BepInEx 5 + Harmony): a shared in-game overlay with a log panel, module and settings management, hot-reloadable mods, and helpers for finding objects, dumping scenes and inspecting types.

Verified in a Unity 2018.4 Mono game on 2026-12-08 (checks M1-M11; M12 not run); see [Status and known issues](https://oneautumnmango.github.io/MQDFramework/reference/status-and-known-issues.html). Progress: [PROGRESS.md](https://github.com/OneAutumnMango/MQDFramework/blob/main/PROGRESS.md).

## Make a mod

Start from the [MQDTemplate](https://github.com/OneAutumnMango/MQDTemplate) project template. It needs the .NET SDK 9.0 or later. Install it from NuGet and create a mod:

```powershell
dotnet new install MQDModding.MQDTemplate
dotnet new mqd-mod --name CoolMod --guid com.yourname.coolmod --modDescription "Adds cool things to the game."
```

If the install reports that the package was not found, it has not been published yet: install from a clone instead (this needs git):

```powershell
git clone https://github.com/OneAutumnMango/MQDTemplate.git
dotnet new install .\MQDTemplate
```

Then follow [Make a mod from the template](https://oneautumnmango.github.io/MQDFramework/tutorials/mod-from-template.html). The scaffolded mod includes GitHub workflows that build it and package the Nexus zip; see [Set up CI and releases for your mod](https://oneautumnmango.github.io/MQDFramework/how-to/set-up-ci-for-your-mod.html).

## NuGet package

To compile a hand-written mod against the framework, reference the `MQDModding.MQDFramework` package (the package ID differs from the assembly name: the DLLs are still `MQDFramework.dll` and `MQDFramework.Core.dll`). It is a compile-time reference only (compile-time assets under `ref/net472`, no dependencies), not a runtime dependency: the framework itself is installed in the game, see [Install BepInEx and the framework](https://oneautumnmango.github.io/MQDFramework/how-to/install-framework.html).

```xml
<PackageReference Include="MQDModding.MQDFramework" Version="0.2.0" PrivateAssets="all" />
```

`PrivateAssets="all"` keeps the framework out of the dependencies of a mod you pack as a library. See [Reference the framework from NuGet](https://oneautumnmango.github.io/MQDFramework/how-to/reference-the-framework-from-nuget.html).

## Learn the framework

- [Tutorials](https://oneautumnmango.github.io/MQDFramework/tutorials/index.html): learn by making a mod from the template or from scratch, and by testing a module.
- [How-to guides](https://oneautumnmango.github.io/MQDFramework/how-to/index.html): steps for a specific goal.
- [Reference](https://oneautumnmango.github.io/MQDFramework/reference/index.html): settings, formats, commands and the API.
- [Explanation](https://oneautumnmango.github.io/MQDFramework/explanation/index.html): what the framework is and why it is built this way.

## Contribute to the framework

```powershell
dotnet build MQDFramework.sln -c Release
dotnet test tests/MQDFramework.Tests -c Release
dotnet format MQDFramework.sln --verify-no-changes --severity warn
```

See [Repository layout](https://oneautumnmango.github.io/MQDFramework/reference/repository-layout.html) for the directories, scripts and workflows, and [Release a new version](https://oneautumnmango.github.io/MQDFramework/how-to/release.html) for the release steps.
