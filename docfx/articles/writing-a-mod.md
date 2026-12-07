---
title: Writing a mod
---

# Writing a mod

This article builds a minimal mod from nothing, using `samples/SampleMod` in the repository as the reference. All code shown from the sample is included from the compiled project, so it is exactly what builds.

## 1. Create the project

A mod is a class library that targets `net472` (the framework's plugin and the Unity 2018-era Mono runtime). The sample's project file uses these package references; copy them and adjust the versions to match your game:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net472</TargetFramework>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="BepInEx.Core" Version="5.4.21" PrivateAssets="all" ExcludeAssets="runtime" />
    <PackageReference Include="HarmonyX" Version="2.7.0" PrivateAssets="all" ExcludeAssets="runtime" />
    <PackageReference Include="UnityEngine.Modules" Version="2018.4.0" PrivateAssets="all" ExcludeAssets="runtime" />
  </ItemGroup>
  <ItemGroup>
    <Reference Include="MQDFramework"><HintPath>path\to\MQDFramework.dll</HintPath><Private>false</Private></Reference>
    <Reference Include="MQDFramework.Core"><HintPath>path\to\MQDFramework.Core.dll</HintPath><Private>false</Private></Reference>
  </ItemGroup>
</Project>
```

- `UnityEngine.Modules` should match the game's Unity version. The repository defines `UnityVersion` once in `Directory.Build.props` (currently `2018.4.0`).
- The framework is not published as a NuGet package. Reference the two DLLs from a release (the loose `MQDFramework.dll` and `MQDFramework.Core.dll` assets) or from your own build. `Private=false` keeps them from being copied next to your mod, because the copies in `BepInEx/plugins/MQDFramework/` are the ones that run.
- If you work inside this repository instead, add a `ProjectReference` to `src/MQDFramework/MQDFramework.csproj`, as the sample does.

## 2. Declare the plugin

A mod is a BepInEx plugin. Derive from <xref:MQDFramework.Reload.ReloadableMod> (a `BaseUnityPlugin` that can be hot-reloaded) and depend on the framework's GUID so BepInEx loads the framework first:

```csharp
[BepInPlugin("com.mqdframework.samplemod", "Sample Mod", "1.0.0")]
[BepInDependency("com.mqdframework.core")]
public class SampleModPlugin : ReloadableMod
```

The GUID must be unique. The framework itself uses `com.mqdframework.core`.

## 3. Register the mod

In `Awake`, register the mod with <xref:MQDFramework.Reload.ReloadableMod> and then register modules:

[!code-csharp[](../../samples/SampleMod/SampleModPlugin.cs#register-mod)]

`RegisterMod` adds the mod to the framework's <xref:MQDFramework.Modding.ModManager> (using the plugin GUID) and to the overlay registry in one call. It never throws; problems are logged. Its parameters are the display name, a short description, the draw callback and an optional sort priority (lower first, default 100). Calling it twice in one plugin logs a warning and ignores the second call, and a name already used by another mod is rejected with an error. A name still held by an older build of the same plugin (same GUID) during a hot reload is taken over instead, see [Hot reload](hot-reload.md).

`Modules` is this mod's <xref:MQDFramework.Modding.ModuleManager>. The sample registers one module and loads it right away, catching the exception a failing module load throws so that nothing escapes `Awake`; [Modules](modules.md) explains the lifecycle.

## 4. Draw the overlay section

The draw callback runs every IMGUI event while the overlay is open and your section is expanded. Use the widgets from <xref:MQDFramework.UI.UIComponents>:

[!code-csharp[](../../samples/SampleMod/SampleModPlugin.cs#draw-ui)]

Keep the callback fast and free of side effects other than reacting to input. If it throws, the framework shows a red error row instead and logs the exception at most once per second. See [Overlay and UI](overlay-and-ui.md) for all widgets.

## 5. Build and deploy

- Set `DeployDir` for the framework if you build it from source ([Getting started](getting-started.md#deploy-automatically-with-deploydir)).
- For your own mod, copy the built DLL into `BepInEx/plugins` (a subfolder is fine). For quick iteration use hot reload instead: set up ScriptEngine and put the DLL in `BepInEx/scripts` ([Hot reload](hot-reload.md)).

## 6. See it in the overlay

Start the game, press `F6`, and expand "Sample Mod". You should see the label and the button; clicking the button logs "Sample button clicked" to `LogOutput.log` and the Log section. Because the sample loads its module in `Awake`, the log also shows "Sample Module loaded".

## Without ReloadableMod

A plain `BaseUnityPlugin` can use the registries directly through the static properties of <xref:MQDFramework.FrameworkPlugin>:

- `FrameworkPlugin.Mods` (<xref:MQDFramework.Modding.ModManager>)
- `FrameworkPlugin.UIRegistry` (<xref:MQDFramework.UI.ModUIRegistry>)

Both are `null` if the framework failed to initialize, so check before use. `ModUIRegistry.RegisterMod` throws `ArgumentException` for an empty name and `ArgumentNullException` for a null draw callback, so call it inside a `try`/`catch` and log the result; an exception escaping `Awake` is an unhandled error in your plugin. You are then responsible for unregistering everything yourself, which `ReloadableMod` does automatically (see [Hot reload](hot-reload.md)).
