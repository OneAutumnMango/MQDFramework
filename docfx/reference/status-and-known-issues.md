---
title: Status and known issues
---

# Status and known issues

This page records what has and has not been verified, and lists the known limitations and deferred items from the reviews of the first version. Each known-issue bullet says how much it matters. Nothing listed is a known crash; most items are edge cases or unverified assumptions. The page is updated when an item is fixed or verified. Work that is blocked until the game ships is listed in [Post-release gaps](post-release-gaps.md).

## Verification status

**Verified locally:** the build, the unit tests, the format check and the docs build (see [Build and publish the documentation](../how-to/publish-docs.md)).

**Run on GitHub:**

- **Framework workflows, 2026-12-08, all passed.** `ci.yml` (the `lint`, `build` and `test` jobs, including the artifact round trip), `release.yml` on the tags `0.1.0`, `0.1.1` and `0.1.2` (each published a release with the BepInEx zip, the loose DLLs and the XML docs) and `docs.yml` (build and Pages deploy). The first docs run failed because the solution was not built before `docfx metadata`; that is fixed. Later release runs are under NuGet publishing.
- **Template workflows.** On 2026-12-08 the `MQDTemplate` `ci.yml` built the placeholder mod on `ubuntu-latest`, and `template-test.yml` scaffolded a mod, built it and packaged it on `ubuntu-latest` and `windows-latest`; both passed. On 2026-12-10 pull request 1 ran the template's CI on GitHub for the first time (`build`, `snapshots` and `scaffold` on Ubuntu and Windows, and `package`). It found two Linux-only defects that the local Windows rehearsal had not shown, both fixed in commit 72d2c08 before the release: a `/tmp` path in a scaffold comment that the snapshot verifier scrubs on Linux, and a backslash in the pack project's `PackagePath` that produced a package with missing content on Linux.
- **Not yet run on GitHub:** the workflow changes of the CI and build hardening (the `allowUpdates` and `omitBodyDuringUpdate` settings of the `release.yml` release step, which re-run path was only run step by step locally; the narrowed permissions (`pages: write` on `build` for `configure-pages`, `id-token: write` only on `deploy`), the `deploy`-only `pages` concurrency group and the widened path filters of `docs.yml`; the `NuGet.config` `packageSourceMapping`, which passed a local restore into an empty package folder and the package and consumer scripts but has not run in CI); `ci.yml` in a mod repository made from the template; a real mod tag through the scaffold's `release.yml` (a GitHub release for a mod); the switch of the generated CI to `windows-latest` in such a repository; the `DeployToGame` build target (its `BepInEx/core` copy was run locally against a temporary folder tree), which no workflow runs.

**NuGet publishing:** both packages were first published on 2026-12-10, the framework first and then the template, and both show in the nuget.org flat-container index.

- **Framework 0.2.0.** The tag `0.2.0` Release run (run 48445959498) succeeded: the jobs `ci`, `nuget`, `package` and `nuget-push` passed, `MQDModding.MQDFramework 0.2.0` was pushed to nuget.org through trusted publishing (OIDC login with `NuGet/login@v1`, no API key) and the GitHub release 0.2.0 was created. The package ID was renamed from `MQDFramework` to `MQDModding.MQDFramework` before the first publish. A trusted publishing policy for a brand-new package ID worked on the first push; no manual first push was needed.
- **Template 0.1.0.** The tag `0.1.0` ran `publish.yml` (run 48449505842): the `test`, `pack` and `push` jobs succeeded and `MQDModding.MQDTemplate 0.1.0` was pushed.
- **Framework 0.3.0.** The tag `0.3.0` Release run (run 48555947962) succeeded: `ci / lint`, `ci / build`, `ci / test`, `package`, `nuget` and `nuget-push` all passed (`nuget-push` ran, it was not skipped). The GitHub release 0.3.0 was published on 2026-12-10 and 0.3.0 is listed on nuget.org next to 0.2.0.
- **Scaffold `Release` run.** The scaffold's own `Release` workflow also starts on a template tag and fails at its tag check, as expected, and it pushes nothing; see [The scaffold's Release workflow also starts on the tag](../how-to/release-the-template.md#the-scaffolds-release-workflow-also-starts-on-the-tag). It failed that way on the tag `0.1.0` (tag against `PluginVersion` 1.0.0).
- **Lesson.** A workflow that passes in a local Windows rehearsal can still fail on its first Linux run.
- **Still not verified.** Installing the template on a clean machine from nuget.org (beyond a smoke test on the maintainer's machine) and the in-game checks (their statuses are below).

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
| M12 | `PASS` (2026-12-10, MageQuit scratch copy: the expanded entry listed `MQDFramework v0.4.0` and `Script Engine v11.2`; Refresh raised no error. Observation: after ScriptEngine loaded SampleMod with F6, Refresh still listed only those two plugins, so a script loaded by ScriptEngine does not appear in the list) |
| M13 | `NOT RUN` (needs a small asset bundle built in the game's Unity version; no Unity editor was available. Only the no-bundle path ran on 2026-12-10: the log had `No SampleMod.bundle next to the plugin; skipping the bundle demo` and the content line `Content 'sample:thing' owner: com.mqdframework.samplemod`, with no error. When run, record which reload order happened, and whether Unity keeps the bundle file locked while a rebuild copies a new one over it, as an observation, not a pass criterion) |
| M14 | `PASS` (2026-12-10: unticking logged `Sample Module unloaded`, ticking logged `Sample Module loaded`; five rapid clicks gave exactly alternating unloaded and loaded lines, one per click; the box matched the module state after hiding and showing the overlay; no error in the log) |
| M15 | `PASS` (2026-12-10: dragging the `//` handle resized the window and was saved when the overlay was hidden. With `MaxWindowHeight = 300` a drag from 393 x 300 gave `WindowWidth = 472` and `MaxWindowHeight = 498`, both still set after quitting, and the next launch opened at the wider width. A drag that only narrowed the window left `MaxWindowHeight = 800` unchanged) |
| M16 | `PASS` (2026-12-10, with `FontSize = 18` and `AccentColor = #FF4040` instead of 20 and `#40C0FF`: section headers and labels were larger, buttons and the check box kept the default size, and the active log level button was tinted red. `AccentColor = blue` logged exactly one `Invalid AccentColor 'blue'; falling back to #FFD740.` warning. `FontSize = 99` gave visibly larger headers than 18, but the exact 32 px and the `FontSize = 3` case (8 px) were not measured. The default look was seen in the earlier launches, not as a separate step 3 run) |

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
- **Installed Plugins entry (low).** M12 passed on 2026-12-10 on MageQuit (see the table); the entry lists chainloader plugins only, not scripts that ScriptEngine loads. M11 (the game version check) passed on MageQuit.
- **Asset bundles and content registry (medium).** <xref:MQDFramework.Assets.BundleLoader>, the content wiring in the cleanup of <xref:MQDFramework.Reload.ReloadableMod> and the bundle takeover are compile-verified and reviewed but have no in-game result until M13 runs (only its no-bundle path ran). The Core part, <xref:MQDFramework.Content.ContentRegistry>, is covered by unit tests. Known limitation: the registry refuses a lower generation (`HeldByNewerGeneration`), so an older build cannot take a content id back from a newer build, but this refusal has not been exercised in a game; register from `Awake`. A bundle loaded with `LoadFromStream` has no identity and is never taken over, so a hot-reloading mod should use `LoadFromFile` or `LoadEmbedded`.
- **Overlay UI features (low).** M14, M15 and M16 passed on 2026-12-10 on MageQuit (see the table); the toggle applied without a control-count error and the handle drag kept the window stable. Not measured: the exact font sizes for `FontSize = 99` (32) and `3` (8), the look under `FontSize = 20` and `AccentColor = #40C0FF` as written in M16, and how the window behaves on a second game. Only the section headers and labels follow `FontSize`; buttons and check boxes keep the default size.
- **Helpers with no in-game check (medium).** No recorded result covers <xref:MQDFramework.Helpers.ObjectFinder> (it is not part of M1-M12) or <xref:MQDFramework.Diagnostics.ReflectionDumper> ("Dump overlay settings", which runs `ReflectionDumper` on the framework's own settings, was run once; `ReflectionDumper` on game objects and its limits have no in-game result). The scene dump and the `SafePatch` report were run (M8 to M10).
- **Plugin fixes P1-P12 (medium).** Changed in 0.4.0, not run in a game; compile-verified only, apart from `SafePatch`, which has unit tests against a real HarmonyX instance (P1 and P2 are not covered by a test: P2 was already guarded, and P1 needs a method whose `Unpatch` throws). The changed surface: `SafePatch` rollback and wording, `HarmonyModule.ApplyPatchClasses`, `FrameworkPlugin.Awake`/`OnDestroy` (statics published only after a successful start and cleared on destroy), `ExitGUIException` rethrow from the overlay, the framework error-limiter keys, the two `LayoutGuard` warnings, the cached `LogPanel` lines, `HideFlags.HideAndDontSave` and `GUI.depth = -1000` on the overlay, and the segment-wise `ObjectFinder.FindByPath`. `HideAndDontSave` relies on `DontDestroyOnLoad` still keeping the object and `OnDestroy` still destroying it, which is read from the code, not observed.
- **`GameVersion` first call off the main thread (low).** `GameVersion` caches its checker the first time `Check` is used. If that first call happens off the Unity main thread, `Application.version` throws, null is cached and every check reports `Unknown` for the session. Call it from the main thread.
- **Runtime profile (low).** Built for Unity 2018.4 Mono and BepInEx 5.4 and run on one such game (a .NET 4.x profile `mscorlib`).
  Other Unity and Mono versions are untested.
- **Hot-reload ordering (low to medium).** <xref:MQDFramework.Reload.ReloadableMod> handles both orders in which ScriptEngine may swap a plugin (old
  destroyed first, or new added first). In the game ScriptEngine 11.2 destroyed the old plugin first every time (six reloads);
  the "new added first" order, and the takeover code for it, was not observed. M7 does not cover patch
  survival because the sample applies no patches.
- **ScriptEngine setup is manual (low).** Hot reload needs the extra steps in [Set up hot reload](../how-to/set-up-hot-reload.md): a `.pdb` next to the
  mod DLL and copies of the framework DLLs in `BepInEx/core`. The `DeployToGame` build target copies them there when `BepInEx/core` exists next to `DeployDir` (or `BepInExCoreDir` is set); a mod built from the template does not, and a stale copy is only used to resolve the base class, not run.

## Build and CI

- Unverified: the `DeployToGame` target, which no workflow runs (low). The CI artifact round trip and the lint job have run green on GitHub.
- `docs.yml` (low): the `docfx metadata` warning filter is a text regex (won't fix).

## Core

- Won't fix: <xref:MQDFramework.Diagnostics.ReflectionDumper> prints the items of `IEnumerable` objects instead of their members (a `Transform` shows its
  children, not its position). This is by design (low).
- <xref:MQDFramework.UI.ModUIRegistry> and <xref:MQDFramework.Modding.ModuleManager> are main-thread only and their entries are mutable; the registry notices a
  changed `Priority` or `ModName` for ordering when the list is next read, but a list already returned stays a snapshot and a changed `ModName` does not change the lookup key (low).

## Plugin

- `LayoutGuard` does not repair `GUILayout.BeginArea`/`GUI.BeginGroup` or a callback that closes more groups than it
  opened (low; documented in [Overlay and UI](overlay-and-ui.md)).
- A draw callback that throws only in the layout pass or only in the repaint pass can make the two passes draw a
  different number of controls (low to medium; IMGUI may log errors for that frame).
- Using `Modules` before `RegisterMod` only logs a warning (which now names the fix); the mod keeps a standalone registry the framework does not
  list (low).
- Objects from `CreateOwnedObject` are not `DontDestroyOnLoad`, so a scene load destroys them (low; documented).
- `FontSize` applies to the section headers and labels only; buttons, check boxes and sliders keep the GUI skin's font size (low).
- Module toggles are not saved: every module has its initial state again after a restart (low).
- <xref:MQDFramework.HarmonyModule> applies the patches in `ApplyPatches` as the module wrote them; only a module that calls `ApplyPatchClasses` gets a per-class `PatchResult` report (low; by design).
