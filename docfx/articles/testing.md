---
title: Testing
---

# Testing

There are two kinds of checks: automated unit tests of the Unity-free Core library, which anyone can run, and a manual checklist that needs a real game.

## Core unit tests

```
dotnet test tests/MQDFramework.Tests -c Release
```

The test project (xUnit, target `net472`) references only `MQDFramework.Core`, so it needs no game, Unity, BepInEx or Harmony. On Windows `dotnet test` runs it on the .NET Framework runtime; elsewhere it needs Mono. CI runs it with `--no-build` against the artifact from the build job.

What the tests cover:

| Area | Test classes |
| --- | --- |
| Logging | `LogRingBufferTests`: capacity, overwrite, snapshot filtering, clear, total count |
| Modules and mods | `BaseModuleTests`, `ModuleManagerTests`, `ModManagerTests`: lifecycle, duplicate handling, throwing load and unload, patch context reuse |
| Overlay registry | `ModUIRegistryTests`: ordering, upsert, argument validation |
| Settings | `FrameworkSettingsTests`: defaults and clamping in `Normalize` |
| Diagnostics | `ReflectionDumperTests`, `SceneNodeFormatterTests`, `PatchReportTests`, `ErrorRateLimiterTests`: limits, cycles, formats, rate limiting |
| Documentation | `ConfigurationDocsTests`: every <xref:MQDFramework.Config.FrameworkSettings> member has a row in [Configuration](configuration.md) and the documented default equals the code's default |

Not covered by unit tests, because they need Unity or Harmony in a running game: the overlay, UI components, log panel, <xref:MQDFramework.Reload.ReloadableMod>, <xref:MQDFramework.Patching.SafePatch>, <xref:MQDFramework.Helpers.ObjectFinder>, <xref:MQDFramework.Helpers.SceneDumper> and the config binding. Those are the subject of the manual checklist.

## Manual in-game checks

`docs/manual-test.md` in the repository is a checklist of ten checks to run against a real game with BepInEx installed:

| Check | What it verifies |
| --- | --- |
| M1 | The plugin loads (`MQDFramework <version> loaded`, no errors in the log) |
| M2 | Overlay toggle, drag, and position persistence |
| M3, M3b | Self-test entries, error isolation, and a throw inside open layout groups |
| M4 | Log panel: level filter, clear, bounded buffer |
| M5 | Scrolling with many entries |
| M6, M7 | Hot reload picks up a new build; repeated reloads leave no stale entries |
| M8, M9 | Scene dump files; dumps stay bounded in large scenes |
| M10 | `SafePatch` isolates a bad patch |

Each item has a status line: record `PASS`, `FAIL` with notes, or `NOT RUN`.

> [!IMPORTANT]
> **All of the in-game checks (M1 to M10, including M3b) are currently NOT RUN.** They are waiting for a session on a test-bed game. Build, unit tests, formatting and the docs build are verified locally; nothing in the overlay, hot-reload or patching code has been verified in a running game, and the CI, release and docs workflows have never run because the repository has no remote yet.

## Writing tests against the fakes

Core talks to the outside world through small interfaces, so tests substitute fakes. The test project has two:

[!code-csharp[](../../tests/MQDFramework.Tests/Helpers/RecordingLog.cs)]

[!code-csharp[](../../tests/MQDFramework.Tests/Helpers/FakePatchContextFactory.cs)]

`RecordingLog` is an <xref:MQDFramework.Logging.ILog> that records what was logged, and `FakePatchContextFactory` is an <xref:MQDFramework.Modding.IPatchContextFactory> that records the ids it was asked to create and returns inert contexts. A test for a module that throws on load looks like this (from `BaseModuleTests`, where `TestModule` is a small <xref:MQDFramework.Modding.BaseModule> subclass with switches for throwing):

[!code-csharp[](../../tests/MQDFramework.Tests/Modding/BaseModuleTests.cs#failing-load-test)]

Guidelines:

- Keep logic that can be tested in Core; put only the engine glue in the plugin.
- Use `ILog` and `IPatchContextFactory` for anything that would otherwise need a game.
- <xref:MQDFramework.Diagnostics.ErrorRateLimiter> takes a clock function, so rate limiting can be tested without sleeping.
- Tests must not use language features unavailable on `net472` (`record`, `init`, ranges).
- Test projects set `<NoWarn>$(NoWarn);1591</NoWarn>`; the missing-doc-comment rule applies only to `src/`.
