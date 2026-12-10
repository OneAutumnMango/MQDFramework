---
title: Mod template reference
---

# Mod template reference

Facts about the `MQDTemplate` project template and the mod it scaffolds: the scaffold parameters, the build, deploy and game-reference properties, the framework package, the generated CI workflows and the files you change to make the mod yours. To create a mod step by step, follow [Make a mod from the template](../tutorials/mod-from-template.md); to install the template, see [Install the template from NuGet](../how-to/install-the-template-from-nuget.md). The template's own repository is at <https://github.com/OneAutumnMango/MQDTemplate>; its maintainer documentation (structure, tests, releasing) is in its [CONTRIBUTING.md](https://github.com/OneAutumnMango/MQDTemplate/blob/main/CONTRIBUTING.md).

## Scaffold parameters

Created with `dotnet new mqd-mod`, for example:

```powershell
dotnet new mqd-mod --name CoolMod --guid com.yourname.coolmod --modDescription "Adds cool things to the game."
```

| Parameter | Default | Replaces |
| --- | --- | --- |
| `--name` | _(required)_ | `MyMod` everywhere: folder, solution, project, namespace, class (`MyModPlugin`), assembly and plugin name. It must be a valid C# identifier (letters, digits, underscores, not starting with a digit): `3dMod` or `Cool-Mod` scaffold a project that does not build |
| `--guid` | `com.author.mymod` | the plugin GUID in `Plugin.cs` |
| `--modDescription` | `A short description of your mod.` | the overlay description in `Plugin.cs` |
| `--no-tutorial` | `false` | when given, leaves the explanatory comments out of the generated project files and example code (XML doc comments are kept) |
| `--library` | `false` | when given, adds NuGet package metadata to the mod project so it can be packed as a library (`IsPackable`, `PackageId`, licence and README; fill in `Authors`, `Description` and `RepositoryUrl`). The build does not pack or publish anything |
| `--publicize` | `false` | when given, publicizes `Assembly-CSharp` so internal game members can be used. It takes effect only when a game folder resolves, see [Reference the real game](#reference-the-real-game) |

The three flags are switches: add them to the command to turn them on, for example
`dotnet new mqd-mod --name CoolMod --guid com.yourname.coolmod --modDescription "Adds cool things." --no-tutorial --library`.

## Build output

Build the scaffold with `dotnet build CoolMod.sln -c Release` in the `CoolMod` folder. Output: `CoolMod\bin\Release\net472\CoolMod.dll` (inside the scaffolded folder). The project targets `net472` because a Unity 2018.4 game may
ship no `netstandard.dll`. When the real game's Unity version and runtime profile are known, edit `UnityVersion`
and `TargetFramework` in `CoolMod/CoolMod.csproj`.

## Run it in a game

Install BepInEx 5 and the framework first ([Install BepInEx and the framework](../how-to/install-framework.md)),
then set up reload-while-running ([Set up hot reload](../how-to/set-up-hot-reload.md)).
For a guided walk through the whole loop with this template, follow the
[Make a mod from the template](../tutorials/mod-from-template.md) tutorial.

Deploy folders are specific to this template. Point the build at the game, and every build is copied there:

- **Hot reload (recommended while developing).** Copies `CoolMod.dll` and its `.pdb` into the game's
  `BepInEx\scripts` folder, where ScriptEngine reloads it (`ScriptsDeployDir`).
- **Normal plugin install.** Copies `CoolMod.dll` to `BepInEx\plugins\CoolMod\` (`PluginsDeployDir`).

Each copy happens only when its folder exists. To set the folders once per machine, copy
`Config.Build.user.props.template` in the root of your mod to `Config.Build.user.props` (the copy is gitignored)
and edit the paths:

```powershell
Copy-Item Config.Build.user.props.template Config.Build.user.props
```

```xml
<Project>
  <PropertyGroup>
    <GameDir>C:\...\MQD</GameDir>
    <ScriptsDeployDir>C:\...\MQD\BepInEx\scripts</ScriptsDeployDir>
    <!-- Use ScriptsDeployDir or PluginsDeployDir, not both.
    <PluginsDeployDir>C:\...\MQD\BepInEx\plugins</PluginsDeployDir>
    -->
  </PropertyGroup>
</Project>
```

Set only one of the two deploy folders. With both set, the mod is installed in `BepInEx\scripts` and in
`BepInEx\plugins\CoolMod\`, BepInEx loads it twice, and the build warns about it. Keep `ScriptsDeployDir` while
developing and use `PluginsDeployDir` for a normal install.

All properties are optional (`GameDir` is explained in [Reference the real game](#reference-the-real-game);
`ManagedDir` can be added there as well). You can also pass any of them for a single build:

```powershell
dotnet build -p:ScriptsDeployDir="C:\...\MQD\BepInEx\scripts"
dotnet build -p:PluginsDeployDir="C:\...\MQD\BepInEx\plugins"
```

The log (`BepInEx\LogOutput.log`) shows `CoolMod v1.0.0 ready.`; press F6 in the game to open the overlay and find
the "CoolMod" section.

## Reference the real game

By default the mod compiles against the `UnityEngine.Modules` stub package, which needs no game files. To compile
against the game's own DLLs (for example to call game code after decompiling it), set `GameDir` to the game's install
folder, in `Config.Build.user.props` or with `-p:GameDir="C:\...\MQD"`:

- When `ManagedDir` holds a `UnityEngine.dll`, the build references the DLLs in it in place with `Private=false`, so they are never
  copied to your output or into the release zip, and the stubs are dropped. Runtime and framework assemblies
  (`Mono*`, `System*`, `mscorlib`, `netstandard`) are skipped.
- `ManagedDir` defaults to the `*_Data\Managed` folder under `GameDir`, found when there is exactly one `*_Data` folder.
  Set `ManagedDir` yourself (with or without a trailing slash) to override that.
- When no `ManagedDir` resolves, the build uses the stubs and says why with a warning. It never fails because of this:
  - `GameDir is set but no *_Data/Managed folder was found under it; building against the UnityEngine.Modules stubs.`
  - `GameDir contains more than one *_Data/Managed folder; set ManagedDir explicitly. Building against the UnityEngine.Modules stubs.`
  - `ManagedDir is set but the folder does not exist; building against the UnityEngine.Modules stubs.`
  - `ManagedDir exists but contains no UnityEngine.dll; building against the UnityEngine.Modules stubs.` (the folder is not the game's `*_Data\Managed` folder)
- A scaffold made with `--publicize` publicizes `Assembly-CSharp` (through `BepInEx.AssemblyPublicizer.MSBuild`) when a
  game folder resolves, so its internal members compile. Without a resolved `ManagedDir` the flag has no effect.

The game's DLLs are never part of this repository or of a release zip.

## Framework package

The mod compiles against `MQDFramework.dll` and `MQDFramework.Core.dll`, which come from the
[MQDModding.MQDFramework NuGet package](https://www.nuget.org/packages/MQDModding.MQDFramework) through a `PackageReference` with
`ExcludeAssets="runtime"`: compile-time only, so nothing is copied into your output (BepInEx loads the runtime copy from
`BepInEx/plugins/MQDFramework/`). The XML docs ship in the package for IntelliSense. Nothing to install by hand.

To use loose DLLs instead (for example your own build of the framework), set `MQDLibsDir` to a folder holding both
DLLs, on the command line or in `Config.Build.user.props`, for example
`dotnet build -p:MQDLibsDir=C:\src\MQDFramework\src\MQDFramework\bin\Release\net472\` (the trailing backslash is
required: the project appends the file name directly). With `MQDLibsDir` set the package is not referenced.
`MQDLibsDir` is empty by default, and `libs/` stays gitignored for a folder you keep in the repository.
To change the framework version, see [Update the framework version](#update-the-framework-version).

## Make it yours

| Item | File | Action |
| --- | --- | --- |
| `ExpectedGameVersion` | `Plugin.cs` | Set to the game's `Application.version` once known (empty = no check). Copy it from the `Game version <x>` line in `BepInEx/LogOutput.log`; it may differ from the version the game displays (MageQuit logs 1.0.0.42 while its menu shows 2.4.7) |
| `ExampleModule`, `ExamplePatch`, `ExampleTarget` | `Patches/ExampleModule.cs` | Replace the stub target with a real game method after decompiling the game, or delete the file and `LoadExampleModule` |
| Overlay UI | `DrawUI` in `Plugin.cs` | Add widgets with `UIComponents` |
| Page text | `CoolMod/README.md` | Fill in the placeholders (used for the Nexus page) |
| Version | `PluginVersion` in `Plugin.cs` | Bump before each release |

Keep the plugin GUID and the mod name the same between builds, and release resources in `OnBeforeCleanup`. See
[Make a mod reload-safe](../how-to/make-a-mod-reload-safe.md).

## Continuous integration

The scaffold includes two GitHub Actions workflows in `.github/workflows/`. They use only the default
`GITHUB_TOKEN`; no secrets are needed. On GitHub, the template's CI ran for the first time on 2026-12-10 in pull request 1 (`build`, `snapshots` and `scaffold` on Ubuntu and Windows, and `package`) and found two Linux-only defects, both fixed before the release (see [Status and known issues](status-and-known-issues.md)). The template was then published as `MQDModding.MQDTemplate` 0.1.0 by `publish.yml`. The scaffold's `release.yml` has not yet published a GitHub release for a real mod tag.

- **`ci.yml`** runs on every push to `main` or `master`, every pull request and on demand. It checks the code format
  with CSharpier (`dotnet tool restore` then `dotnet csharpier check .`), builds the solution in Release,
  packages it with `scripts/package.sh` and uploads the zip as the `package` workflow artifact.
- **`release.yml`** runs when you push a version tag (`X.Y.Z`; a tag such as `1.0` starts nothing). It first checks that the tag equals `PluginVersion` in `Plugin.cs`,
  then runs `ci.yml`, then publishes the zip as a GitHub release with generated notes. Run by hand
  (`workflow_dispatch`), even from a tag, it only builds and uploads the `package` artifact and publishes nothing.
  Re-running a tag's workflow updates the existing release instead of failing.

Release steps. Tags are exactly `X.Y.Z` with no `v` prefix:

1. Bump `PluginVersion` in `CoolMod/Plugin.cs` (for example `"1.0.1"`).
2. Commit the change.
3. Tag and push:

   ```powershell
   git tag 1.0.1
   git push origin 1.0.1
   ```

The zip, `CoolMod-1.0.1-BepInEx.zip`, appears under the repository's **Releases** page. It holds
`BepInEx/plugins/CoolMod/CoolMod.dll` (plus `LICENSE` when the repository has one) and no game files. Download it from
there to upload to Nexus Mods by hand (Nexus has no publishing command-line tool), and list BepInEx 5 and MQDFramework
as requirements.

To package locally without GitHub, run this in Git Bash (the scripts are bash scripts and need Python 3 for the zip):

```bash
dotnet build CoolMod.sln -c Release
bash scripts/package.sh 1.0.0 dist
```

`scripts/plugin-version.sh` prints the current `PluginVersion`, and `scripts/check-tag-version.sh <tag>` is the tag
check the release workflow runs. `package.sh` ends by running `scripts/check-package.sh`, which fails when the zip
holds anything other than `BepInEx/plugins/<Name>/<Name>.dll` and `LICENSE`. The generated CI runs on `ubuntu-latest`; to build on Windows instead, change the
`runs-on` line of `ci.yml` to `windows-latest`. See
[Set up CI for your mod](../how-to/set-up-ci-for-your-mod.md) for details.

## Formatting and the SDK pin

The scaffold pins the .NET SDK in `global.json` (SDK 9, rolling forward to a later major version) and the formatter
in `.config/dotnet-tools.json` (CSharpier 1.3.0). CI fails on badly formatted code. Check and fix locally from the
root of your mod:

```powershell
dotnet tool restore
dotnet csharpier check .
dotnet csharpier format .
```

## Update the framework version

Change the version in three places, all to the same number:

1. `MQDFrameworkVersion` in `CoolMod/CoolMod.csproj`. The next restore fetches that package version from NuGet.
2. The version in `[BepInDependency("com.mqdframework.core", "0.2.0")]` in `CoolMod/Plugin.cs`. BepInEx refuses to
   load the mod when an older framework is installed.
3. The `MQDFramework ... or later` requirement line in `CoolMod/README.md`.
