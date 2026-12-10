---
title: Post-release gaps
---

# Post-release gaps

This page lists everything that cannot be done until the target game ships (or a real build or a feed exists), and the action to take when it does. None of these items is a known defect; each one is blocked on something outside the repository.

Keep the page current: when a row is done, move it to the short Done table below (one line) and record the outcome on [Status and known issues](status-and-known-issues.md).

| Gap | Blocked on | When the game ships | Lands in |
| --- | --- | --- | --- |
| Unity version and runtime profile unknown | a real build | Read the Unity version, retarget `Directory.Build.props` (one-line edit), check for `netstandard.dll` | `Directory.Build.props` |
| Game version string format | a real build | Read `Application.version` from the `Game version <x>` log line (not from the game's menu: on MageQuit the log says `1.0.0.42` and the menu `2.4.7`), choose the `expected` value each mod passes to `GameVersion.Check`, confirm exact-match is adequate. Only the MQD value is open: the check itself passed on MageQuit (M11) | mods, `GameVersion` docs |
| Game bridge API | decompiled build | Design `IGameBridge` members from the decompile, not by guess | `MQDFramework.Game` |
| Hooking style | decompiled build | Harmony (`SafePatch`) is the default; decide whether HookGen/MMHOOK-style `On.*` hooks are also wanted | `MQDFramework.Game` |
| In-game verification on the real game | a real build | Re-run the checks in [Run the manual in-game checks](../how-to/run-manual-checks.md) on the real game; record results on the status page; recheck ScriptEngine and hot reload | `status-and-known-issues.md` |
| Game-specific API modules (items, characters, skills, localisation, audio, content loading) | decompiled build | Only add what the game has; each is its own sub-project and spec | new projects after `Game` |
| Networking and lobby mod-compatibility check | the game's networking layer | Identify the layer (if any); a missing-mods warning on join is the idea to revisit | `MQDFramework.Game` |
| Mod listing page (Nexus) | the mod and game being listed | Create the page, upload the release zip using [Publish to Nexus Mods](../how-to/publish-to-nexus.md) | Nexus, `how-to/publish-to-nexus.md` |
| Anti-cheat, DRM, obfuscation | a real build | Detect on day one; stay out of scope if present (existing non-goal) | non-goals |
| Public builds only | game release | Use only publicly released builds, never leaked ones (existing risk note) | release policy |

## Done

| Gap | Outcome |
| --- | --- |
| NuGet package for Core | Done in 0.2.0: `release.yml` packs, checks and (on a tag, with `NUGET_USER` set) pushes the `MQDModding.MQDFramework` package (compile-time reference only). It ran on GitHub for the tag `0.2.0` on 2026-12-10 and the package is on nuget.org, together with the template package `MQDModding.MQDTemplate` 0.1.0; see [Status and known issues](status-and-known-issues.md) and [Reference the framework from NuGet](../how-to/reference-the-framework-from-nuget.md). |

## Parked ideas from MQDAPI (not planned)

- `NetworkCompatibilityHandler`
- `MQDAPI.Editor` (Unity editor helpers)
- Roslyn analyzer for mod authors
- Per-module changelogs via release-please
- Discord release webhook
- `IModUIProvider`-style pluggable mod-list UI (the overlay replaces it)
