---
title: Compatibility
---

# Compatibility

MQDFramework is a BepInEx 5 plugin plus libraries for Unity games that use the Mono scripting backend. It loaded in at least one Unity 2018.4 Mono game (check M1; MageQuit is the only game named in the record); other games are untested. See [Status and known issues](status-and-known-issues.md).

## Supported platforms

| Component | Supported | Not supported |
| --- | --- | --- |
| Scripting backend | Mono. A game with `Managed/Assembly-CSharp.dll` is Mono. | IL2CPP. A game with `GameAssembly.dll` and no `Assembly-CSharp.dll` is IL2CPP. |
| BepInEx | 5.4.x. The framework is built against 5.4.21. | BepInEx 6. |
| Game architecture | The BepInEx 5.4.x build that matches the game, x64 or x86. | |

## Build requirements

| Item | Value |
| --- | --- |
| .NET SDK | 9.0.x (the version CI uses). |
| Plugin, game layer, sample and test target | `net472`, set by the `UnityTargetFramework` property in `Directory.Build.props` (the only place the framework defines it). |
| `UnityEngine.Modules` package version | `2018.4.0`, set by the `UnityVersion` property in `Directory.Build.props` (the only place the framework defines it; a mod made from the template sets its own `UnityVersion` in its `.csproj`). The framework and the sample are compiled against this version. |
| `MQDFramework.Core` targets | `netstandard2.0` and `net472` (`UnityTargetFramework`). The `netstandard2.0` build keeps Core free of Unity, BepInEx and Harmony references at compile time; the `net472` build is the one the plugin and the tests use and the one the release ships. |

## Runtime requirement

The shipped `MQDFramework.Core.dll` is the `net472` build and references only `mscorlib`, `System` and `System.Core`, so the game does not need `netstandard.dll`. (A game may lack it: the first in-game run was on a Unity 2018.4 game with no `netstandard.dll`, where a netstandard2.0 Core could not load.) If you reference the Core project from your own mod, build against the `net472` output (`MQDFramework.Core/bin/Release/net472`), not the `netstandard2.0` one.

## Game build check

A mod can check that the game build it was made for is the one that is running. <xref:MQDFramework.Helpers.GameVersion> gives access to the build and does the check:

| Member | Behaviour |
| --- | --- |
| `GameVersion.Current` | The running build (`Application.version`), or `null` when it cannot be read. |
| `GameVersion.Unity` | The Unity engine version (`Application.unityVersion`), or `null` when it cannot be read. |
| `GameVersion.Check(modName, expected)` | Compares `expected` with `Current` and returns a <xref:MQDFramework.Modding.GameVersionResult>: `Match`, `Mismatch` or `Unknown`. |

The framework logs the build at startup, after the loaded line: `Game version <Current>, Unity <Unity>`.

How `Check` behaves:

- The comparison is exact and ordinal: `expected` and `Current` must be the same string, and case matters. The framework does not parse versions, because the version format of a game is not known in advance.
- The result is `Unknown` when `Current` is `null` or empty. An `expected` that is `null` or empty is invalid input: `Check` does not throw; it logs an Error line (`Game version check for '<name>' failed: <exception>`) and returns `Unknown`.
- When the framework has not initialised (its logger is not available), `Check` returns `Unknown` without logging anything.
- A `Mismatch` or `Unknown` result is logged as one warning for each mod name and expected value: `Mod '<name>' expects game version '<expected>' but the running build is '<current>'; it may not work on this build.` (`(unknown)` stands for an unreadable build). Calling `Check` again with the same pair logs nothing.
- It never blocks a mod: it only reports, and it never throws.

```csharp
private void Awake()
{
    GameVersion.Check("My Mod", "1.2.3");
    RegisterMod("My Mod", "Example mod.", DrawUI);
}
```

The comparison itself is <xref:MQDFramework.Modding.GameVersionCheck>, which is in Core and has unit tests; the warn-once logic is <xref:MQDFramework.Modding.GameVersionChecker>. The in-game check is M11 in [Run the manual in-game checks](../how-to/run-manual-checks.md).
