---
title: Compatibility
---

# Compatibility

MQDFramework is a BepInEx 5 plugin plus libraries for Unity games that use the Mono scripting backend. Whether it loads in a particular game is unverified in-game; see [Status and known issues](status-and-known-issues.md).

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
| Plugin, game layer, sample and test target | `net472`, set by the `UnityTargetFramework` property in `Directory.Build.props` (the only place it is defined). |
| `UnityEngine.Modules` package version | `2018.4.0`, set by the `UnityVersion` property in `Directory.Build.props` (the only place it is defined). The framework and the sample are compiled against this version. |
| `MQDFramework.Core` targets | `netstandard2.0` and `net472` (`UnityTargetFramework`). The `netstandard2.0` build keeps Core free of Unity, BepInEx and Harmony references at compile time; the `net472` build is the one the plugin and the tests use and the one the release ships. |

## Runtime requirement

The shipped `MQDFramework.Core.dll` is the `net472` build and references only `mscorlib`, `System` and `System.Core`, so the game does not need `netstandard.dll`. (A game may lack it: the first in-game run was on a Unity 2018.4 game with no `netstandard.dll`, where a netstandard2.0 Core could not load.) If you reference the Core project from your own mod, build against the `net472` output (`MQDFramework.Core/bin/Release/net472`), not the `netstandard2.0` one.
