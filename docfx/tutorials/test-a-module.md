---
title: Unit-test a module without a game
---

# Unit-test a module without a game

In this tutorial you create an xUnit project that references only `MQDFramework.Core.dll`, copy the two test fakes, and write one test of a module whose load fails. You finish with `dotnet test` reporting the test as passed. No game, Unity, BepInEx or Harmony is involved.

You need the .NET SDK and a copy of the MQDFramework source folder (see [Install BepInEx and the framework](../how-to/install-framework.md) for how to get it, and [Compatibility](../reference/compatibility.md) for supported versions). The paths and commands in this tutorial assume Windows, where `dotnet test` runs the project on the .NET Framework runtime. The module types are described in [Modules and mods](../reference/modules-and-mods.md).

## 1. Build the framework

In the MQDFramework source folder, run:

```
dotnet build MQDFramework.sln -c Release
```

The output contains `Build succeeded.` and `0 Error(s)`. This file now exists, relative to that folder:

- `src/MQDFramework.Core/bin/Release/netstandard2.0/MQDFramework.Core.dll`

Note the full path of the MQDFramework source folder. You use it in the next step.

## 2. Create the test project

Outside the MQDFramework folder, create a folder named `ModuleTests` and open a terminal in it. Create `ModuleTests.csproj` with this content:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net472</TargetFramework>
    <IsPackable>false</IsPackable>
    <MQDFrameworkDir>C:\path\to\MQDFramework</MQDFrameworkDir>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.12.0" />
    <PackageReference Include="xunit" Version="2.9.2" />
    <PackageReference Include="xunit.runner.visualstudio" Version="2.8.2" />
  </ItemGroup>
  <ItemGroup>
    <Reference Include="MQDFramework.Core">
      <HintPath>$(MQDFrameworkDir)\src\MQDFramework.Core\bin\Release\netstandard2.0\MQDFramework.Core.dll</HintPath>
    </Reference>
  </ItemGroup>
</Project>
```

Replace `C:\path\to\MQDFramework` with the full path you noted in step 1. Then run:

```
dotnet restore
```

The output contains `Restored` followed by the path of `ModuleTests.csproj`.

## 3. Copy the fakes

Create a folder named `Helpers` inside `ModuleTests`. Create `Helpers/RecordingLog.cs` with this content. It is an <xref:MQDFramework.Logging.ILog> that records what was logged:

[!code-csharp[](../../tests/MQDFramework.Tests/Helpers/RecordingLog.cs)]

Create `Helpers/FakePatchContextFactory.cs` with this content. It is an <xref:MQDFramework.Modding.IPatchContextFactory> that returns inert contexts:

[!code-csharp[](../../tests/MQDFramework.Tests/Helpers/FakePatchContextFactory.cs)]

Run:

```
dotnet build
```

The output contains `0 Error(s)`.

## 4. Add a module that fails to load

Create `LoadFailureTests.cs` in the `ModuleTests` folder with this content. `TestModule` is a small <xref:MQDFramework.Modding.BaseModule> that throws from `OnLoad` when `ThrowOnLoad` is set:

```csharp
using System;
using MQDFramework.Logging;
using MQDFramework.Modding;
using MQDFramework.Tests.Helpers;
using Xunit;

namespace ModuleTests
{
    public class LoadFailureTests
    {
        private sealed class TestModule : BaseModule
        {
            public TestModule(ILog log) : base(log)
            {
            }

            public bool ThrowOnLoad { get; set; }

            public override string ModuleName => "Test";

            protected override void OnLoad(IPatchContext ctx)
            {
                if (ThrowOnLoad)
                {
                    throw new InvalidOperationException("load boom");
                }
            }

            protected override void OnUnload(IPatchContext ctx)
            {
            }
        }

        private static IPatchContext NewContext()
        {
            return new FakePatchContextFactory().Create("test");
        }
    }
}
```

Run `dotnet build`. The output contains `0 Error(s)`.

## 5. Write the test

Paste this test inside the `LoadFailureTests` class, after `NewContext`:

[!code-csharp[](../../tests/MQDFramework.Tests/Modding/BaseModuleTests.cs#failing-load-test)]

Run `dotnet build`. The output contains `0 Error(s)`.

## 6. Run the test

Run:

```
dotnet test
```

The output contains a line like the following, and the exit code is 0:

```
Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1
```

The test passed: the module's exception reached the caller, `IsLoaded` stayed `false`, and the fake log recorded an error. For the rules behind this behaviour see [Mods and modules](../explanation/mods-and-modules.md).
