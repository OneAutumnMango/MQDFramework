---
title: Write your first mod
---

# Write your first mod

In this tutorial you build a small mod, `SampleMod`, from an empty folder. It has one overlay section and one module. You finish with `SampleMod.dll` compiled in `bin/Release/net472`.

You need the .NET SDK and a copy of the MQDFramework source folder (see [Install BepInEx and the framework](../how-to/install-framework.md) for how to get it, and [Compatibility](../reference/compatibility.md) for supported versions). The code you write is the code in `samples/SampleMod`, shown here from the compiled project. For how the pieces relate, see [Architecture](../explanation/architecture.md) and [Mods and modules](../explanation/mods-and-modules.md).

## 1. Build the framework

In the MQDFramework source folder, run:

```
dotnet build MQDFramework.sln -c Release
```

The output ends with `Build succeeded.` and `0 Error(s)`. These two files now exist, relative to that folder:

- `src/MQDFramework/bin/Release/net472/MQDFramework.dll`
- `src/MQDFramework.Core/bin/Release/netstandard2.0/MQDFramework.Core.dll`

Note the full path of the MQDFramework source folder. You use it in the next step.

## 2. Create the project

Outside the MQDFramework folder, create a folder named `SampleMod` and open a terminal in it. Create `NuGet.config` with this content, so that the BepInEx packages can be found:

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
    <MQDFrameworkDir>C:\path\to\MQDFramework</MQDFrameworkDir>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="BepInEx.Core" Version="5.4.21" PrivateAssets="all" ExcludeAssets="runtime" />
    <PackageReference Include="HarmonyX" Version="2.7.0" PrivateAssets="all" ExcludeAssets="runtime" />
    <PackageReference Include="UnityEngine.Modules" Version="2018.4.0" PrivateAssets="all" ExcludeAssets="runtime" />
  </ItemGroup>
  <ItemGroup>
    <Reference Include="MQDFramework">
      <HintPath>$(MQDFrameworkDir)\src\MQDFramework\bin\Release\net472\MQDFramework.dll</HintPath>
      <Private>false</Private>
    </Reference>
    <Reference Include="MQDFramework.Core">
      <HintPath>$(MQDFrameworkDir)\src\MQDFramework.Core\bin\Release\netstandard2.0\MQDFramework.Core.dll</HintPath>
      <Private>false</Private>
    </Reference>
  </ItemGroup>
</Project>
```

Replace `C:\path\to\MQDFramework` with the full path you noted in step 1. Then run:

```
dotnet restore
```

The output ends with `Restored` followed by the path of `SampleMod.csproj`.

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

```
dotnet build -c Release
```

The output ends with `0 Error(s)`.

## 4. Add the module

Paste this class inside the `SampleMod` namespace, above the `SampleModPlugin` class. It derives from <xref:MQDFramework.HarmonyModule> and applies no patches:

[!code-csharp[](../../samples/SampleMod/SampleModPlugin.cs#harmony-module)]

Run `dotnet build -c Release`. The output ends with `0 Error(s)`.

## 5. Draw the overlay section

Paste this method inside the `SampleModPlugin` class. It uses the widgets of <xref:MQDFramework.UI.UIComponents>:

[!code-csharp[](../../samples/SampleMod/SampleModPlugin.cs#draw-ui)]

Run `dotnet build -c Release`. The output ends with `0 Error(s)`.

## 6. Register the mod

Paste this method inside the `SampleModPlugin` class, next to `DrawUI`. It registers the mod and its module with the framework's <xref:MQDFramework.Modding.ModuleManager>, exposed as `Modules`:

[!code-csharp[](../../samples/SampleMod/SampleModPlugin.cs#register-mod)]

## 7. Build the mod

Run:

```
dotnet build -c Release
```

The build output ends with `0 Error(s)` and contains the line `SampleMod -> ` followed by a path that ends in `bin\Release\net472\SampleMod.dll`. That file is your compiled mod.

To see the section in the overlay, follow [Add a section and widgets to the overlay](../how-to/add-an-overlay-section.md); what has and has not been verified in a running game is listed in [Status and known issues](../reference/status-and-known-issues.md).
