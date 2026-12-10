---
title: Status and known issues
---

# Status and known issues

This page records what has and has not been verified, and lists the known limitations and deferred items from the reviews of the first version. Each known-issue bullet says how much it matters. Nothing listed is a known crash; most items are edge cases or unverified assumptions. The page is updated when an item is fixed or verified. Work that is blocked until the game ships is listed in [Post-release gaps](post-release-gaps.md).

## Verification status

**Verified locally:** the build, the unit tests, the format check and the docs build (see Documentation build in [Repository layout](repository-layout.md)).

**Run on GitHub:** the three workflows `ci.yml`, `release.yml` and `docs.yml` in `.github/workflows/` have run on GitHub on 2026-12-08 and passed: CI (the `lint`, `build` and `test` jobs, including the artifact round trip), the release workflow on the tags `0.1.0`, `0.1.1` and `0.1.2` (each published a release with the BepInEx zip and the loose DLLs and XML docs) and the docs workflow (build and Pages deploy). The first docs run failed because the solution was not built before `docfx metadata`; that is fixed. Only the `DeployToGame` build target, which no workflow runs, is still unverified. The `MQDTemplate` workflows ran on GitHub on 2026-12-08 and passed: `ci.yml` built the placeholder mod on `ubuntu-latest`, and `template-test.yml` scaffolded a mod, built it and packaged it on both `ubuntu-latest` and `windows-latest`. On 2026-12-10 the tag `0.2.0` ran the release workflow (run 48445959498) and it succeeded: the jobs `ci`, `nuget`, `package` and `nuget-push` all passed, the GitHub release 0.2.0 was created and the NuGet package was pushed (see NuGet publishing below). The template's own CI also ran on GitHub for the first time that day (see NuGet publishing). Not yet run on GitHub: the `allowUpdates` re-run path of `release.yml` (it was only run step by step locally), `ci.yml` in a mod repository made from the template, a real mod tag through the scaffold's `release.yml` (a GitHub release for a mod), and the switch of the generated CI to `windows-latest` in such a mod repository.

**NuGet publishing:** both packages were published on 2026-12-10, the framework first and then the template, and both show in the nuget.org flat-container index.

- **Framework.** The tag `0.2.0` Release run (run 48445959498) succeeded: the jobs `ci`, `nuget`, `package` and `nuget-push` passed, `MQDModding.MQDFramework 0.2.0` was pushed to nuget.org through trusted publishing (OIDC login with `NuGet/login@v1`, no API key) and the GitHub release 0.2.0 was created. The package ID was renamed from `MQDFramework` to `MQDModding.MQDFramework` before the first publish. A trusted publishing policy for a brand-new package ID worked on the first push; no manual first push was needed.
- **Template.** Pull request 1 ran the template's CI on GitHub for the first time: `build`, `snapshots` and `scaffold` on Ubuntu and Windows, and `package`. It found two Linux-only defects that the local Windows rehearsal had not shown, and both were fixed in commit 72d2c08 before the release: a `/tmp` path in a scaffold comment that the snapshot verifier scrubs on Linux, and a backslash in the pack project's `PackagePath` that produced a package with missing content on Linux. Then the tag `0.1.0` ran `publish.yml` (run 48449505842): the `test`, `pack` and `push` jobs succeeded and `MQDModding.MQDTemplate 0.1.0` was pushed. The scaffold's own `Release` workflow also started on that tag and failed at its tag check (tag 0.1.0 against `PluginVersion` 1.0.0), as documented in [Release a new version](../how-to/release.md); it pushed nothing.
- **Lesson.** A workflow that passes in a local rehearsal on Windows can still fail on its first run on Linux runners; run a new workflow on GitHub before relying on it.
- **Still not verified.** Installing the template on a clean machine from nuget.org (beyond a smoke test on the maintainer's machine); the scaffold's `release.yml` publishing a GitHub release for a real mod tag; the in-game checks (their statuses below are unchanged); and the Phase 1 `release.yml` for a scaffolded mod.
- **Published README wording.** The READMEs packed into the published versions (framework 0.2.0, template 0.1.0) still say the packages are not published yet. A published version cannot change; the next release carries the updated README.

The install commands are in [Install the template from NuGet](../how-to/install-the-template-from-nuget.md) and [Reference the framework from NuGet](../how-to/reference-the-framework-from-nuget.md).

**Run in a game:** on 2026-12-08 two runs were made. The first run covered the in-game checks M1-M10 and M3b on a single Unity 2018.4 Mono game (BepInEx 5.4.23.4, ScriptEngine 11.2; the game is not named in the record), and all passed after three problems found by the first runs were fixed (see the notes below the table). The second run was on MageQuit (Unity 2018.4.0f1, BepInEx 5.4.23.4, ScriptEngine 11.2): it installed framework 0.1.1 from its release zip on a copy of the game folder, made a mod from the template and checked M1, M2, M8 step 4 and M11 and two hot reloads of that mod (see [MageQuit run with the template](#magequit-run-with-the-template)); it passed. That is at least one game, and MageQuit is the only one named; other games, Unity versions and ScriptEngine versions are untested. `ReflectionDumper` on game objects and its limits have no in-game result.

### In-game check results

The checks and their steps are in [Run the manual in-game checks](../how-to/run-manual-checks.md). The result of each is `PASS`, `FAIL` with notes, or `NOT RUN`. All results below are from 2026-12-08.

| Check | Result |
| --- | --- |
| M1 | `PASS` (the first run failed, see problem 1; passed again in the second run with the release zip) |
| M2 | `PASS` (toggle, drag, position restored after a restart; repeated in the second run, which showed that the position is saved only when the overlay is hidden or the game quits normally) |
| M3 | `PASS` (red error row; one log entry per second) |
| M3b | `PASS` (no Unity layout errors) |
| M4 | `PASS` (level filter, clear, a 50-line buffer dropped the oldest lines) |
| M5 | `PASS` (a 250 px `MaxWindowHeight` capped the window and scrolled) |
| M6 | `PASS` (after problems 2 and 3 were fixed) |
| M7 | `PASS` (five reloads, one "Sample Mod" section, no duplicate-registration errors) |
| M8 | `PASS` (text and JSON dumps; inactive and `DontDestroyOnLoad` objects present; the JSON parses). The first run's result does not record step 4, "Dump overlay settings"; the second run did that step, see below |
| M9 | `PASS` (the dump ended with `(truncated: 113 nodes omitted)` in a real scene; `MaxNodes` was not lowered) |
| M10 | `PASS` (one Error line, `Applied 1/2 patches, 1 failed`, the good patch applied) |
| M11 | `PASS` (second run: `Application.version` was `1.0.0.42`; a matching `ExpectedGameVersion` logged no warning; a non-matching one logged exactly one warning naming both values, and a repeated `Check` call logged nothing) |
| M12 | `NOT RUN` (the Installed Plugins entry was seen only collapsed, not expanded or refreshed; when run, record whether a plugin loaded later, for example by ScriptEngine, appears after Refresh as an observation, not a pass criterion) |
| M13 | `NOT RUN` (needs a small asset bundle built in the game's Unity version; when run, record which reload order happened, and whether Unity keeps the bundle file locked while a rebuild copies a new one over it, as an observation, not a pass criterion) |

### MageQuit run with the template

Run on 2026-12-08 on a copy of the MageQuit game folder (Unity 2018.4.0f1, BepInEx 5.4.23.4, ScriptEngine 11.2), with framework 0.1.1 installed from `MQDFramework-0.1.1-BepInEx.zip`. A mod was made with `dotnet new mqd-mod`, built, and deployed with `PluginsDeployDir`, following [Make a mod from the template](../tutorials/mod-from-template.md).

- The log showed `MQDFramework 0.1.1 loaded`, `Game version 1.0.0.42, Unity 2018.4.0f1`, and the mod's `loading.` and `ready.` lines, with no error or warning lines. F6 opened the overlay; the mod's section showed its description, version label and "Log a message" button, and the button wrote a line to the log.
- M11: `Application.version` was `1.0.0.42` (the game's menu shows `2.4.7`). With `ExpectedGameVersion` set to that value the log had no warning. With `0.0.0` and with `0.0.0-nomatch` (the latter with `GameVersion.Check` called twice) the log had exactly one warning naming both values; the repeated call logged nothing.
- M8 step 4, "Dump overlay settings": the log showed every `FrameworkSettings` field (`ReflectionDumper` on the framework's own settings). Game objects and the dump limits were not run. M8 steps 1 to 3 (scene dumps) were not part of this run.
- Hot reload with ScriptEngine 11.2: two rebuilds of the template mod, applied about 3 seconds after each build, left one section for the mod each time and no exception in the log. The five reloads of M7 and the order in which the new instance is added before the old one is destroyed were not run.
- Found and fixed in the docs: a mod left in `BepInEx\plugins` as well as in `BepInEx\scripts` loads twice (the stale copy runs first); the ScriptEngine config file is `BepInEx\config\com.bepis.bepinex.scriptengine.cfg`; two installed templates with the short name `mqd-mod` fail with exit code 103.

**Problems the first runs found, all fixed:**

1. **No `netstandard.dll` in the game.** The game's `Managed` folder had none, so the netstandard2.0 build of `MQDFramework.Core` could not load and Unity reported `The script 'MQDFramework.FrameworkPlugin' could not be instantiated!` (BepInEx logged only `Loading [MQDFramework]`, no error). `MQDFramework.Core` is now built for both `netstandard2.0` and `net472`, and the plugin ships the net472 build (see [Compatibility](compatibility.md)).
2. **ScriptEngine needs a symbol file.** ScriptEngine 11.2 refuses a DLL that has no `.pdb` next to it (`SymbolsNotFoundException`). The sample's deploy target now copies `SampleMod.pdb` as well.
3. **ScriptEngine must be able to resolve the framework DLLs.** ScriptEngine reads the mod with Cecil and looks for referenced assemblies only in `BepInEx/scripts`, the game's `Managed` folder and `BepInEx/core`. With `MQDFramework.dll` only in `BepInEx/plugins` it cannot see the `ReloadableMod` base class, so the plugin's `Info` stays `null`, the first load works, and the next reload throws a `NullReferenceException` inside ScriptEngine. Copying `MQDFramework.dll` and `MQDFramework.Core.dll` to `BepInEx/core` fixes it (see [Set up hot reload](../how-to/set-up-hot-reload.md)).

## Unverified surface

- **One game only (medium).** The in-game checks M1-M10 ran on a single Unity 2018.4 Mono game that is not named in the record, and the template run (M1, M2, M8 step 4, M11, hot reload) on MageQuit. At least one game has run the framework; MageQuit is the only one named. See the table above.
- **Installed Plugins entry (medium).** M12 (the Installed Plugins overlay entry and its Refresh button) is `NOT RUN`; the unit-tested Core parts are verified, but the Unity and BepInEx parts have not run in a game with the entry expanded. M11 (the game version check) passed on MageQuit.
- **Asset bundles and content registry (medium).** <xref:MQDFramework.Assets.BundleLoader>, the content wiring in the cleanup of <xref:MQDFramework.Reload.ReloadableMod> and the bundle takeover are compile-verified and reviewed but have no in-game result until M13 runs. The Core part, <xref:MQDFramework.Content.ContentRegistry>, is covered by unit tests. Known limitation: the registry refuses a lower generation (`HeldByNewerGeneration`), so an older build cannot take a content id back from a newer build, but this refusal has not been exercised in a game; register from `Awake`. A bundle loaded with `LoadFromStream` has no identity and is never taken over, so a hot-reloading mod should use `LoadFromFile` or `LoadEmbedded`.
- **Helpers with no in-game check (medium).** No recorded result covers <xref:MQDFramework.Helpers.ObjectFinder> (it is not part of M1-M12) or <xref:MQDFramework.Diagnostics.ReflectionDumper> ("Dump overlay settings", which runs `ReflectionDumper` on the framework's own settings, was run once; `ReflectionDumper` on game objects and its limits have no in-game result). The scene dump and the `SafePatch` report were run (M8 to M10).
- **`GameVersion` first call off the main thread (low).** `GameVersion` caches its checker the first time `Check` is used. If that first call happens off the Unity main thread, `Application.version` throws, null is cached and every check reports `Unknown` for the session. Call it from the main thread.
- **Runtime profile (low).** Built for Unity 2018.4 Mono and BepInEx 5.4 and run on one such game (a .NET 4.x profile `mscorlib`).
  Other Unity and Mono versions are untested.
- **Hot-reload ordering (low to medium).** <xref:MQDFramework.Reload.ReloadableMod> handles both orders in which ScriptEngine may swap a plugin (old
  destroyed first, or new added first). In the game ScriptEngine 11.2 destroyed the old plugin first every time (six reloads);
  the "new added first" order, and the takeover code for it, was not observed. M7 does not cover patch
  survival because the sample applies no patches.
- **ScriptEngine setup is manual (low).** Hot reload needs the extra steps in [Set up hot reload](../how-to/set-up-hot-reload.md): a `.pdb` next to the
  mod DLL and copies of the framework DLLs in `BepInEx/core`. The `DeployToGame` build target does not copy into `BepInEx/core`, so a
  rebuilt framework needs a manual copy there (a stale copy is only used to resolve the base class, not run).

## Build and CI

- No NuGet `packageSourceMapping` in `NuGet.config` (low; dependency-confusion hardening).
- Unverified: the `DeployToGame` target, which no workflow runs (low). The CI artifact round trip and the lint job have run green on GitHub.
- `release.yml`: re-running a failed tag release fails on the existing release because `allowUpdates` is not set (low).
- `scripts/package.sh`: `command -v python3` can find the Windows Store stub on Windows (low; CI runs on Linux).
- `docs.yml` (low to medium): the shared `pages` concurrency group can let a queued PR run replace a pending main
  deploy; `pages` and `id-token` permissions are granted at workflow level; the path filter omits
  `Directory.Build.props`; the `docfx metadata` warning filter is a text regex.

## Core

- <xref:MQDFramework.Diagnostics.ReflectionDumper> prints the items of `IEnumerable` objects instead of their members (a `Transform` shows its
  children, not its position) (low).
- `ReflectionDumper` has no outer try/catch; the Tools panel wraps it, but direct callers can see a
  `TypeLoadException` (low).
- Scene names containing newlines are not escaped in the text dump (low).
- <xref:MQDFramework.UI.ModUIRegistry> and <xref:MQDFramework.Modding.ModuleManager> are main-thread only and their entries are mutable (changing `Priority` or
  `ModName` on an entry bypasses the sort cache) (low).
- A `ModuleManager` detached by `UnregisterMod` or `RegisterOrReplace` stays usable (low).
- <xref:MQDFramework.Diagnostics.SceneNodeFormatter>'s `omitted` counter can overflow with `OmittedNodes = int.MaxValue` (low).

## Plugin

- <xref:MQDFramework.UI.LogPanel> rebuilds its lines on every layout pass while the Log section is open (low; allocations).
- Overlay objects have no `HideFlags`, and `GUI.depth` is not set (low).
- An `ExitGUIException` thrown by a draw callback is shown as an error row instead of being rethrown (low).
- The error limiter keys `Log` and `MQDFramework.Overlay` collide with a mod of that name (low).
- `LayoutGuard` does not repair `GUILayout.BeginArea`/`GUI.BeginGroup` or a callback that closes more groups than it
  opened, and its "unavailable on this Unity version" warning is misleading when the depth cap is hit (low).
- A draw callback that throws only in the layout pass or only in the repaint pass can make the two passes draw a
  different number of controls (low to medium; IMGUI may log errors for that frame).
- Using `Modules` before `RegisterMod` only logs a warning; the mod keeps a standalone registry the framework does not
  list (low).
- Objects from `CreateOwnedObject` are not `DontDestroyOnLoad`, so a scene load destroys them (low; documented).
- <xref:MQDFramework.Helpers.ObjectFinder.FindByPath*> allocates per scanned object (low).
- `SafePatch` (low): the "not annotated" message wording; the pre-patch snapshot is not guarded separately; rollback
  stops at the first failing `Unpatch`; a class with only reverse patches gets a spurious warning.
- <xref:MQDFramework.FrameworkPlugin>: a partial `Awake` failure leaves some statics null, and `OnDestroy` leaves `Mods` and `UIRegistry`
  alive (low).
- <xref:MQDFramework.ConfigBinder> has no unit tests (Unity/BepInEx types; covered only by M1) (low).

## Spec drift

The design spec (`docs/specs/2026-12-07-mqdframework-design.md`) lists these deviations in its "Deviations from this
design" section: the overlay is not resizable, <xref:MQDFramework.UI.StyleManager> values are fixed, and there is no module-toggle UI
(<xref:MQDFramework.HarmonyModule> does not use `SafePatch`).
