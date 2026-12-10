---
title: Run the unit tests and the lint check
---

# Run the unit tests and the lint check

Run the automated tests of the Unity-free Core library and the formatting check before you commit a change. The tests need no game or Unity.

## Prerequisites

- The framework source and the .NET SDK (see [Compatibility](../reference/compatibility.md)).
- On Windows nothing else: `dotnet test` runs the test project (xUnit, target `net472`) on the .NET Framework runtime. On any other system, install Mono first, because that is what runs a `net472` test project there.

## Steps

1. From the repository root, run `dotnet test tests/MQDFramework.Tests -c Release`. It builds the test project and `MQDFramework.Core` first.
2. Read the summary. A failing test names the test class and the assertion.
3. To run the tests against a build you already made, add `--no-build`. CI does this in its `test` job, against the artifact from the `build` job, so the tests run against exactly what was built.
4. Run the lint check (the "Lint check" command in [Repository layout](../reference/repository-layout.md)). It exits with a non-zero code and lists the files that need changes if the code does not match `.editorconfig`.
5. If the lint check fails, run the "Lint fix" command from the same table, then run the lint check again.

## What the tests cover

| Area | Test classes |
| --- | --- |
| Logging | `LogRingBufferTests`: capacity, overwrite, snapshot filtering, clear, total count |
| Modules and mods | `BaseModuleTests`, `ModuleManagerTests`, `ModManagerTests`: lifecycle, duplicate handling, throwing load and unload, patch context reuse |
| Overlay registry | `ModUIRegistryTests`: ordering, upsert, argument validation |
| Settings | `FrameworkSettingsTests`: defaults and clamping in `Normalize` |
| Config binding | `ConfigBinderTests`: <xref:MQDFramework.ConfigBinder> against a real BepInEx config file on a temp path: defaults, values read, normalization and the documented keys written |
| Diagnostics | `ReflectionDumperTests`, `SceneNodeFormatterTests`, `PatchReportTests`, `ErrorRateLimiterTests`: limits, cycles, formats, rate limiting |
| Documentation | `ConfigurationDocsTests`: every <xref:MQDFramework.Config.FrameworkSettings> member has a row in the table in [Settings](../reference/settings.md) and the documented default equals the code's default |

The unit tests do not cover the overlay, the UI components, the log panel, <xref:MQDFramework.Reload.ReloadableMod>, <xref:MQDFramework.Helpers.ObjectFinder> or <xref:MQDFramework.Helpers.SceneDumper>, because those need Unity in a running game. Check them with [Run the manual in-game checks](run-manual-checks.md).

## Notes for adding a test

- <xref:MQDFramework.Diagnostics.ErrorRateLimiter> takes a clock function, so a test can check rate limiting without sleeping.
- Test projects set `<NoWarn>$(NoWarn);1591</NoWarn>`, so a test class needs no doc comments. The missing-doc-comment rule applies only to `src/`.
- A test must not use language features that are unavailable on `net472`; the list is under Code style in [Repository layout](../reference/repository-layout.md).
- To write a first test of a module with the two test fakes, follow [Unit-test a module without a game](../tutorials/test-a-module.md).

## Measure code coverage

Coverage is informational only: no CI job or gate uses it, and the framework sets no minimum.

1. Delete the `TestResults/` folder if it exists. Each run adds a new subfolder named with a GUID, and the report glob in step 4 merges them all, so old runs would be counted too.
2. Restore the report tool once with `dotnet tool restore` (it is pinned in `.config/dotnet-tools.json`).
3. Collect coverage: `dotnet test tests/MQDFramework.Tests -c Release --collect "XPlat Code Coverage" --results-directory TestResults`. A `coverage.cobertura.xml` appears under `TestResults`.
4. Build the report: `dotnet tool run reportgenerator -reports:"TestResults/**/coverage.cobertura.xml" -targetdir:coverage-report -reporttypes:Html`.
5. Open `coverage-report/index.html`. Both `TestResults/` and `coverage-report/` are gitignored.

In VS Code, run the tasks `Coverage` and then `Coverage report` (Terminal > Run Task). The same file, `.vscode/tasks.json`, also has `Build`, `Test`, `Format check` and `Format fix`.
