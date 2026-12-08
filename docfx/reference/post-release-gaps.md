---
title: Post-release gaps
---

# Post-release gaps

This page lists everything that cannot be done until the target game ships (or a real build, a remote or a feed exists), and the action to take when it does. None of these items is a known defect; each one is blocked on something outside the repository.

Keep the page current: when a row is done, delete it and record the outcome on [Status and known issues](status-and-known-issues.md).

| Gap | Blocked on | When the game ships | Lands in |
| --- | --- | --- | --- |
| Unity version and runtime profile unknown | a real build | Read the Unity version, retarget `Directory.Build.props` (one-line edit), check for `netstandard.dll` | `Directory.Build.props` |
| Game version string format | a real build | Read `Application.version`, choose the `expected` value each mod passes to `GameVersion.Check`, confirm exact-match is adequate | mods, `GameVersion` docs |
| Game bridge API | decompiled build | Design `IGameBridge` members from the decompile, not by guess | `MQDFramework.Game` |
| Hooking style | decompiled build | Harmony (`SafePatch`) is the default; decide whether HookGen/MMHOOK-style `On.*` hooks are also wanted | `MQDFramework.Game` |
| In-game verification on the real game | a real build | Re-run M1–M12 (including M11/M12); record results on the status page; recheck ScriptEngine and hot reload | `status-and-known-issues.md` |
| Game-specific API modules (items, characters, skills, localisation, audio, content loading) | decompiled build | Only add what the game has; each is its own sub-project and spec | new projects after `Game` |
| Networking and lobby mod-compatibility check | the game's networking layer | Identify the layer (if any); a missing-mods warning on join is the idea to revisit | `MQDFramework.Game` |
| Mod listing page (Nexus) | the mod and game being listed | Create the page, upload the release zip using [the how-to](../how-to/publish-to-nexus.md) | Nexus, `how-to/publish-to-nexus.md` |
| NuGet package for Core | a feed and mod authors wanting `PackageReference` | Add package metadata and a pack step to the release workflow, if wanted | `.github/workflows/release.yml` |
| Workflows never run | a GitHub remote | Push, run `ci.yml`, `release.yml` (dry run) and `docs.yml`; fix what breaks | `.github/workflows/` |
| Anti-cheat, DRM, obfuscation | a real build | Detect on day one; stay out of scope if present (existing non-goal) | spec risks |
| Public builds only | game release | Use only publicly released builds, never leaked ones (existing risk note) | spec risks |

## Parked ideas from MQDAPI (not planned)

- `NetworkCompatibilityHandler`
- `MQDAPI.Editor` (Unity editor helpers)
- Roslyn analyzer for mod authors
- Per-module changelogs via release-please
- Discord release webhook
- `IModUIProvider`-style pluggable mod-list UI (the overlay replaces it)
