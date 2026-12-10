---
title: Write your first mod from scratch
---

# Write your first mod from scratch

> [!TIP]
> Most mod makers should start from the template: [Make a mod from the template](mod-from-template.md) gives a project with the framework already referenced and CI set up. This tutorial builds the same kind of mod by hand, which is useful to see how each piece is written.

In this tutorial you build a small mod, `SampleMod`, from an empty folder. It has one overlay section and one module. You finish with `SampleMod.dll` compiled in `bin/Release/net472`.

You need the .NET SDK and the two framework DLLs from the [0.2.0 release](https://github.com/OneAutumnMango/MQDFramework/releases/tag/0.2.0), the version this tutorial's code is written for (see [Compatibility](../reference/compatibility.md) for supported versions). The code you write is the code in `samples/SampleMod`, shown here from the compiled project. For how the pieces relate, see [Architecture](../explanation/architecture.md) and [Mods and modules](../explanation/mods-and-modules.md). The paths and commands in this tutorial assume Windows.

## 1. Get the framework

Choose how you get the framework DLLs. Either way you end up with `MQDFramework.dll` and `MQDFramework.Core.dll` from release 0.2.0, both built for `net472`, which is what your mod compiles against.

# [With the template (recommended)](#tab/template)

Do not download anything by hand. The template pins the framework version in its project file (`MQDFrameworkVersion`) and references the `MQDModding.MQDFramework` NuGet package, which is restored on the first build (it needs internet access or a local feed).

1. Follow steps 1 to 3 of [Make a mod from the template](mod-from-template.md), using `SampleMod` as the name:

   ```powershell
   dotnet new mqd-mod --name SampleMod --guid com.yourname.samplemod --modDescription "My first mod."
   ```

2. The scaffold already contains the plugin, an overlay section and an example module, so steps 2 to 6 below are already done for you. Read them to see how the pieces are written, then continue at [step 7](#7-build-the-mod).

# [Without the template](#tab/manual)

Create a folder named `SampleMod` and, inside it, a folder named `lib`. Download these two files from the [0.2.0 release](https://github.com/OneAutumnMango/MQDFramework/releases/tag/0.2.0) into `lib`:

- `MQDFramework.dll`
- `MQDFramework.Core.dll`

```powershell
New-Item -ItemType Directory -Force lib | Out-Null
$release = "https://github.com/OneAutumnMango/MQDFramework/releases/download/0.2.0"
Invoke-WebRequest "$release/MQDFramework.dll" -OutFile lib\MQDFramework.dll
Invoke-WebRequest "$release/MQDFramework.Core.dll" -OutFile lib\MQDFramework.Core.dll
```

They are attached to the release as separate files (the same two files are inside the release zip, under `BepInEx/plugins/MQDFramework/`). To use a newer framework release, change `0.2.0` in the address and check the [changelog](https://github.com/OneAutumnMango/MQDFramework/blob/main/CHANGELOG.md) for changes that affect the code below. Continue with step 2.

***

## 2. Create the project

Skip steps 2 to 6 if you chose the template: it already contains their result.

Open a terminal in the `SampleMod` folder. Create `NuGet.config` there with this content:

```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
    <add key="bepinex" value="https://nuget.bepinex.dev/v3/index.json" />
  </packageSources>
</configuration>
```

Create `SampleMod.csproj` with this content:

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
    <Reference Include="MQDFramework">
      <HintPath>lib\MQDFramework.dll</HintPath>
      <Private>false</Private>
    </Reference>
    <Reference Include="MQDFramework.Core">
      <HintPath>lib\MQDFramework.Core.dll</HintPath>
      <Private>false</Private>
    </Reference>
  </ItemGroup>
</Project>
```

Then run:

```powershell
dotnet restore
```

The output contains `Restored` followed by the path of `SampleMod.csproj`.

## 3. Declare the plugin

Create `SampleModPlugin.cs` with this content:

```csharp
using System;
using BepInEx;
using HarmonyLib;
using MQDFramework;
using MQDFramework.Logging;
using MQDFramework.Reload;
using MQDFramework.UI;

namespace SampleMod
{
    [BepInPlugin("com.mqdframework.samplemod", "Sample Mod", "1.0.0")]
    [BepInDependency("com.mqdframework.core")]
    public class SampleModPlugin : ReloadableMod
    {
    }
}
```

The class derives from <xref:MQDFramework.Reload.ReloadableMod>. Run:

```powershell
dotnet build -c Release
```

The output contains `0 Error(s)`.

## 4. Add the module

Paste this class inside the `SampleMod` namespace, above the `SampleModPlugin` class. It derives from <xref:MQDFramework.HarmonyModule> and applies no patches:

[!code-csharp[](../../samples/SampleMod/SampleModPlugin.cs#harmony-module)]

Run `dotnet build -c Release`. The output contains `0 Error(s)`.

## 5. Draw the overlay section

Paste this method inside the `SampleModPlugin` class. It uses the widgets of <xref:MQDFramework.UI.UIComponents>:

[!code-csharp[](../../samples/SampleMod/SampleModPlugin.cs#draw-ui)]

Run `dotnet build -c Release`. The output contains `0 Error(s)`.

## 6. Register the mod

Paste this method inside the `SampleModPlugin` class, next to `DrawUI`. It registers the mod and loads the module:

[!code-csharp[](../../samples/SampleMod/SampleModPlugin.cs#register-mod)]

Run `dotnet build -c Release`. The output contains `0 Error(s)`.

## 7. Build the mod

Run:

```powershell
dotnet build -c Release
```

The build output contains `0 Error(s)` and the line `SampleMod -> ` followed by a path that ends in `bin\Release\net472\SampleMod.dll`. That file is your compiled mod.

To see the section in the overlay, follow [Add a section and widgets to the overlay](../how-to/add-an-overlay-section.md); what has and has not been verified in a running game is listed in [Status and known issues](../reference/status-and-known-issues.md).
