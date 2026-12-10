---
title: Reference the framework from NuGet
---

# Reference the framework from NuGet

Compile a mod against the framework with a `PackageReference` instead of loose DLLs.

## When to use it

Use the package when you write a mod project by hand and want NuGet to supply the framework assemblies to the compiler. A mod made from the template already contains this reference (see [Make a mod from the template](../tutorials/mod-from-template.md)); for a hand-written project the package is the alternative to the loose-DLL references in [Write your first mod from scratch](../tutorials/first-mod.md).

The release workflow pushes the package to nuget.org for each version tag; version 0.2.0 was published on 2026-12-10 (see [Status and known issues](../reference/status-and-known-issues.md)). A restore for a version that does not exist, or one that cannot reach nuget.org, fails with `NU1101: Unable to find package MQDModding.MQDFramework`; in that case use the loose DLLs or the local feed described below.

## Add the reference

Add this line to the `ItemGroup` of your mod's project file:

```xml
<PackageReference Include="MQDModding.MQDFramework" Version="0.2.0" PrivateAssets="all" />
```

`PrivateAssets="all"` keeps the framework out of the dependencies of your mod when you pack it as a library, so the people who reference your mod are not made to reference the framework package as well. The mod must target `net472`. Use the version of the framework you want to compile against; the [changelog](https://github.com/OneAutumnMango/MQDFramework/blob/main/CHANGELOG.md) lists what each version changed.

The package ID is `MQDModding.MQDFramework`; only the package ID carries the `MQDModding.` prefix. The assemblies, the plugin, the namespaces and the repository are all still named `MQDFramework`, so a `<Reference Include="MQDFramework">` to a loose DLL does not change.

## Why the package adds nothing to your output

The package holds only `ref/net472/` assets: `MQDFramework.dll`, `MQDFramework.Core.dll` and their XML documentation files. Assemblies under `ref/` are used by the compiler and never copied to your build output, and the package declares no dependencies, so it pulls in no other package. Your mod's output holds only your own DLL.

At run time the framework is not loaded from your output. BepInEx loads `MQDFramework.dll` and `MQDFramework.Core.dll` from `BepInEx/plugins/MQDFramework/`, so the framework must be installed in the game (see [Install BepInEx and the framework](install-framework.md)), and your plugin declares it with `[BepInDependency]`. The package version and the installed framework version should match.

## Use a folder of DLLs instead

A mod made from the template references the package through `MQDFrameworkVersion` (default `0.2.0`) and restores it on the first build, which needs internet access or a local feed. It can skip the download and use loose DLLs by pointing `MQDLibsDir` at a folder that holds `MQDFramework.dll` and `MQDFramework.Core.dll` (the XML documentation files are optional, for IntelliSense), for example:

```powershell
dotnet build -p:MQDLibsDir=C:\src\MQDFramework\src\MQDFramework\bin\Release\net472\
```

The trailing backslash is required. Set it on the command line or in `Config.Build.user.props`; `MQDLibsDir` is empty by default. With it set, the package is not referenced, and the build warns `MQDLibsDir is set but MQDFramework.dll was not found in it.` when the folder has no `MQDFramework.dll`. Get the files from the framework's GitHub release assets (`MQDFramework.dll`, `MQDFramework.Core.dll` and the two XML files), from the `ref/net472` folder of the `.nupkg` (a zip), or from your own build. See [Set up CI and releases for your mod](set-up-ci-for-your-mod.md#framework-package-restore-fails).

## Use a local feed (offline)

To test a package that is not on nuget.org, or to work offline, pack it yourself and add the output folder as an extra restore source.

1. From the framework repository root, build and pack:

   ```powershell
   dotnet build MQDFramework.sln -c Release
   dotnet pack src/MQDFramework.Package -c Release -p:PackageVersion=0.2.0 -o C:\feeds\mqd
   ```

   The pack project does not compile anything; it packs the Release output of the build before it, and stops with an error if that output is missing.

2. In your mod's project file, add the folder as a restore source:

   ```xml
   <PropertyGroup>
     <RestoreAdditionalProjectSources>C:\feeds\mqd</RestoreAdditionalProjectSources>
   </PropertyGroup>
   ```

3. Run `dotnet restore`. NuGet finds `MQDModding.MQDFramework` 0.2.0 in the folder.

To check a package without a mod project of your own, run `bash scripts/check-nuget-package.sh <nupkg> <version>` (the package layout) and `bash scripts/check-nuget-consumer.sh <feed-dir> <version>` (a throwaway project that restores and builds against the package). See [Repository layout](../reference/repository-layout.md).
