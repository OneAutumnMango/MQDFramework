# MQDAPI Ports Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers-optimized:subagent-driven-development (recommended) or superpowers-optimized:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Port the worthwhile generic ideas from the abandoned MQDAPI repo into MQDFramework: game build check, registry events, installed-plugins overlay entry, Nexus how-to, coverage and VS Code tasks, and a post-release gaps ledger.
**Architecture:** Pure logic (version comparison and warn-once checker, plugin list formatting, manager events) goes in `MQDFramework.Core` with xUnit tests. Unity/BepInEx glue (`GameVersion`, `PluginsPanel`, startup log line) goes in `MQDFramework` and is verified by build plus new manual checks M11/M12. Everything else is documentation and tooling.
**Tech Stack:** C# (Core: netstandard2.0 + net472, block-scoped namespaces, no nullable annotations), xUnit 2.9.2, BepInEx 5 / Unity 2018.4, DocFX 2.78.4, coverlet, ReportGenerator.
**Spec:** `docs/specs/2026-12-08-mqdapi-ports-design.md` (executors read it; the plan resolves against it).
**Assumptions:**
- Assumes the test project's `$(UnityTargetFramework)` (net472) can run `coverlet.collector` — will NOT work if coverlet cannot read the PDBs; Task 5 then drops coverage and keeps the tasks (spec section 5).
- Assumes `Application.version` is readable in `Awake` — will NOT work if it returns empty; `GameVersionChecker` then reports `Unknown`.
- Assumes `BepInEx.Bootstrap.Chainloader.PluginInfos` is populated when the overlay first draws (after all plugins' `Awake`).

## Global Constraints

- `src/MQDFramework.Core` must never reference Unity, BepInEx or Harmony.
- Public API needs XML doc comments (the docs build runs `--warningsAsErrors`).
- No exception escapes a Unity callback from framework code; failures are logged with context.
- Game-agnostic: no game-specific code, names or DLLs in the repo.
- Thunderstore is not wanted (Nexus is the only distribution target); do not add Thunderstore files.
- Existing code style: block-scoped namespaces, `ILog` via `Warn`/`Error`/`Info` extensions, tests in `tests/MQDFramework.Tests/<Area>/`, `RecordingLog` from `Helpers/` for log assertions.
- Do not commit unless the user asks. Each task ends with a checkpoint listing the files; commit only on request.
- Verification commands (run from the repo root `MQDFramework/`): build `dotnet build MQDFramework.sln -c Release`; test `dotnet test tests/MQDFramework.Tests -c Release`; lint `dotnet format MQDFramework.sln --verify-no-changes --severity warn`.

## Review Focus

- A `ModRegistered` handler that registers another mod re-entrantly: both register, events fire for both (Task 2 test).
- A handler that throws: registration still succeeds, other handlers still run, the failure is logged (Task 2 test).
- Plugin with empty name or version, or two plugins with the same name: formatter must not throw and ordering must be stable (Task 3 tests).
- `Application.version` empty at startup (editor or early `Awake`): result is `Unknown` with one warning, never a crash (Task 1 test).

## File Structure

| File | Action | Responsibility |
| --- | --- | --- |
| `src/MQDFramework.Core/Modding/GameVersionCheck.cs` | Create | `GameVersionResult`, `GameVersionCheck.Compare`, `GameVersionChecker` |
| `src/MQDFramework.Core/Modding/ModManager.cs` | Modify | `ModRegistered` / `ModUnregistered` events |
| `src/MQDFramework.Core/Diagnostics/PluginListFormatter.cs` | Create | `PluginSummary`, `PluginListFormatter.Format` |
| `src/MQDFramework/Helpers/GameVersion.cs` | Create | Unity-side game/Unity version and `Check` |
| `src/MQDFramework/UI/PluginsPanel.cs` | Create | "Installed Plugins" overlay entry |
| `src/MQDFramework/FrameworkPlugin.cs` | Modify | startup log line, register `PluginsPanel` |
| `tests/MQDFramework.Tests/Modding/GameVersionCheckTests.cs` | Create | version tests |
| `tests/MQDFramework.Tests/Modding/ModManagerEventsTests.cs` | Create | event tests |
| `tests/MQDFramework.Tests/Diagnostics/PluginListFormatterTests.cs` | Create | formatter tests |
| `tests/MQDFramework.Tests/MQDFramework.Tests.csproj`, `.config/dotnet-tools.json`, `.vscode/tasks.json`, `.gitignore` | Modify/Create | coverage and tasks |
| `docfx/**`, `CHANGELOG.md`, `src/MQDFramework.Game/README.md` | Modify/Create | docs, ledger |

---

### Task 1: Game version check (Core)

**Files:**
- Create: `src/MQDFramework.Core/Modding/GameVersionCheck.cs`
- Test: `tests/MQDFramework.Tests/Modding/GameVersionCheckTests.cs`

**Interfaces:**
- Consumes: `ILog`, `LogExtensions.Warn` (`MQDFramework.Logging`).
- Produces (namespace `MQDFramework.Modding`):
  - `public enum GameVersionResult { Match, Mismatch, Unknown }`
  - `public static class GameVersionCheck { public static GameVersionResult Compare(string expected, string actual); }`
  - `public sealed class GameVersionChecker { public GameVersionChecker(ILog log, string actual); public string Actual { get; } public GameVersionResult Check(string modName, string expected); }`

**Security flag:** `none`

**Does NOT cover:** semver or partial-version matching; comparison is exact ordinal. Blocking a mod from loading; `Check` only reports and warns.

- [x] **Step 1: Write failing tests** in `GameVersionCheckTests.cs`, class `GameVersionCheckTests`, using `RecordingLog`:
  - `Compare_equal_strings_is_Match`: `Compare("1.2.3", "1.2.3") == Match`.
  - `Compare_different_strings_is_Mismatch`: `Compare("1.2.3", "1.2.4") == Mismatch`.
  - `Compare_is_case_sensitive`: `Compare("Beta", "beta") == Mismatch`.
  - `Compare_null_or_empty_actual_is_Unknown`: `Compare("1.0", null)` and `Compare("1.0", "")` both `Unknown`.
  - `Compare_null_or_empty_expected_throws`: `ArgumentException` for `null` and `""`.
  - `Checker_Match_logs_nothing`: `new GameVersionChecker(log, "1.0").Check("ModA", "1.0")` is `Match`, `log.Entries` empty.
  - `Checker_Mismatch_warns_once_per_mod_and_expected`: two identical `Check("ModA", "2.0")` calls on actual `"1.0"` → both `Mismatch`, exactly one `LogLevel.Warning` entry containing `"ModA"`, `"2.0"` and `"1.0"`; `Check("ModB", "2.0")` adds a second warning; `Check("ModA", "3.0")` adds a third.
  - `Checker_Unknown_warns_once`: actual `""` → `Unknown`, one warning, mentioning `ModA`.
  - `Checker_null_log_is_tolerated`: `new GameVersionChecker(null, "1.0").Check("ModA", "2.0")` returns `Mismatch` without throwing.
  - `Checker_null_modName_is_tolerated`: `Check(null, "1.0")` does not throw and returns `Match` for actual `"1.0"`.
- [x] **Step 2: Run to verify failure**
  Run: `dotnet test tests/MQDFramework.Tests -c Release --filter "FullyQualifiedName~GameVersionCheckTests"`
  Expected: build FAIL, `GameVersionCheck` / `GameVersionChecker` / `GameVersionResult` not found.
- [x] **Step 3: Implement** the three types in `GameVersionCheck.cs` with XML docs. `Compare` uses `string.Equals(expected, actual, StringComparison.Ordinal)`; `Unknown` is checked before comparing. `GameVersionChecker` keeps a `HashSet<string>` of warned keys (`(modName ?? "") + "\n" + expected`), warns via `_log.Warn` (null-tolerant through the extension) with the mod name, expected and actual (`"(unknown)"` when empty), and states the mod may not work on this build.
- [x] **Step 4: Run to verify pass**
  Run: same command. Expected: all `GameVersionCheckTests` PASS.
- [x] **Step 5: Checkpoint** — files: `GameVersionCheck.cs`, `GameVersionCheckTests.cs`.

---

### Task 2: `ModManager` registration events

**Files:**
- Modify: `src/MQDFramework.Core/Modding/ModManager.cs`
- Test: `tests/MQDFramework.Tests/Modding/ModManagerEventsTests.cs`

**Interfaces:**
- Consumes: existing `ModManager`, `ModEntry`, `ModRegistration`, `IPatchContextFactory`; test helpers `FakePatchContextFactory`, `RecordingLog`.
- Produces on `ModManager`: `public event EventHandler<ModEntry> ModRegistered;` and `public event EventHandler<ModEntry> ModUnregistered;` (sender is the manager; the argument is the entry).

**Security flag:** `none`

**Does NOT cover:** thread safety (main thread only, as before); `Clear()` raises no events (it drops entries without unloading); `RegisterMod` on an existing name and `RegisterOrReplace` returning `NameTaken` raise nothing; automatic removal of subscribers left by reloaded assemblies.

- [x] **Step 1: Write failing tests** in `ModManagerEventsTests.cs` (create the manager with `new ModManager(new FakePatchContextFactory(), log)`; capture events into a `List<string>` such as `"registered:A"` / `"unregistered:A"` plus the received `ModEntry`):
  - `RegisterMod_new_name_raises_ModRegistered_once`: entry `ModName == "A"`, `ModGuid` equals the argument, sender is the manager.
  - `RegisterMod_existing_name_raises_nothing`: second call with `"A"` adds no event.
  - `RegisterOrReplace_Registered_raises_ModRegistered`.
  - `RegisterOrReplace_Replaced_raises_Unregistered_then_Registered`: order is `["unregistered:A", "registered:A"]`; the unregistered argument is the old entry, the registered one is a different instance whose `Modules` is the out manager.
  - `RegisterOrReplace_NameTaken_raises_nothing` (same name, different GUID).
  - `UnregisterMod_found_raises_ModUnregistered_after_removal`: inside the handler `TryGetModuleManager("A", out _)` is `false`.
  - `UnregisterMod_unknown_raises_nothing`.
  - `Clear_raises_nothing`.
  - `Throwing_handler_is_logged_and_does_not_stop_others`: subscribe a throwing handler then a recording handler; `RegisterMod("A", ...)` does not throw, the recording handler still ran, the mod is registered, `log.Has(LogLevel.Error)` and the error text contains `"A"`.
  - `Handler_may_register_another_mod`: a `ModRegistered` handler that calls `RegisterMod("B", ...)` when it sees `"A"`; afterwards both are registered and the event list is `["registered:B", "registered:A"]` or `["registered:A", "registered:B"]` — assert as a set plus count 2.
- [x] **Step 2: Run to verify failure**
  Run: `dotnet test tests/MQDFramework.Tests -c Release --filter "FullyQualifiedName~ModManagerEventsTests"`
  Expected: build FAIL, `ModRegistered` not found on `ModManager`.
- [x] **Step 3: Implement** the two events and a private `Raise(EventHandler<ModEntry> handlers, ModEntry entry, string eventName)` in `ModManager`. It returns if `handlers` is null, iterates `GetInvocationList()`, invokes each `(EventHandler<ModEntry>)` with `(this, entry)` in its own try/catch, and logs `_log.Error(...)` including the event name, mod name and exception. Call sites: `RegisterMod` (new entry, after `_mods.Add`), `RegisterOrReplace` (after the new entry is added: for `Replaced` raise `ModUnregistered` with the old `existing` entry, then `ModRegistered` with the new one; for `Registered` raise `ModRegistered`), `UnregisterMod` (after `_mods.Remove`, with the removed entry). Add XML docs to both events stating the main-thread rule and that handlers must unsubscribe on unload.
- [x] **Step 4: Run to verify pass**
  Run: `dotnet test tests/MQDFramework.Tests -c Release`
  Expected: the new tests PASS and no existing `ModManagerTests` regress.
- [x] **Step 5: Checkpoint** — files: `ModManager.cs`, `ModManagerEventsTests.cs`.

---

### Task 3: Plugin list formatter (Core)

**Files:**
- Create: `src/MQDFramework.Core/Diagnostics/PluginListFormatter.cs`
- Test: `tests/MQDFramework.Tests/Diagnostics/PluginListFormatterTests.cs`

**Interfaces:**
- Consumes: nothing.
- Produces (namespace `MQDFramework.Diagnostics`):
  - `public sealed class PluginSummary { public PluginSummary(string name, string version, string guid); public string Name { get; } public string Version { get; } public string Guid { get; } }`
  - `public static class PluginListFormatter { public static IReadOnlyList<string> Format(IEnumerable<PluginSummary> plugins); }`

**Security flag:** `none`

**Does NOT cover:** reading BepInEx (that is Task 4); preloader patchers; author or description fields.

- [x] **Step 1: Write failing tests** in `PluginListFormatterTests.cs`:
  - `Format_null_returns_empty` and `Format_empty_returns_empty`.
  - `Format_line_shape`: `("Alpha", "1.2.3", "com.a.alpha")` → `"Alpha v1.2.3 (com.a.alpha)"`.
  - `Format_sorts_by_name_ignoring_case`: `"beta"`, `"Alpha"`, `"gamma"` → Alpha, beta, gamma order.
  - `Format_same_name_orders_by_guid_ordinal`: two plugins named `"X"` with guids `"b.x"` and `"a.x"` → the `a.x` line first.
  - `Format_skips_null_entries`.
  - `Format_empty_name_falls_back_to_guid`: `("", "1.0", "g.id")` → `"g.id v1.0 (g.id)"`.
  - `Format_empty_version_omits_v_part`: `("N", null, "g")` → `"N (g)"`.
  - `Format_all_fields_empty_does_not_throw`: `("", "", "")` yields one line, no exception (assert it is a non-null string).
- [x] **Step 2: Run to verify failure**
  Run: `dotnet test tests/MQDFramework.Tests -c Release --filter "FullyQualifiedName~PluginListFormatterTests"`
  Expected: build FAIL, types not found.
- [x] **Step 3: Implement** both types with XML docs. Sort key: `StringComparer.OrdinalIgnoreCase` on the effective name (name, or guid when the name is empty), then `StringComparer.Ordinal` on the guid; use a stable sort (LINQ `OrderBy`/`ThenBy`).
- [x] **Step 4: Run to verify pass**
  Run: same command. Expected: PASS.
- [x] **Step 5: Checkpoint** — files: `PluginListFormatter.cs`, `PluginListFormatterTests.cs`.

---

### Task 4: Unity-side `GameVersion`, `PluginsPanel` and wiring

**Files:**
- Create: `src/MQDFramework/Helpers/GameVersion.cs`, `src/MQDFramework/UI/PluginsPanel.cs`
- Modify: `src/MQDFramework/FrameworkPlugin.cs`

**Interfaces:**
- Consumes: `GameVersionChecker`, `GameVersionResult` (Task 1); `PluginSummary`, `PluginListFormatter` (Task 3); existing `BepInExLogAdapter(ManualLogSource)`, `ModUIRegistry.RegisterMod(string, string, Action, int)`, `UIComponents.Button(string)` (returns bool) and `UIComponents.Label(string)`, `FrameworkPlugin.Log`.
- Produces:
  - `namespace MQDFramework.Helpers`: `public static class GameVersion { public static string Current { get; } public static string Unity { get; } public static GameVersionResult Check(string modName, string expected); }`
  - `namespace MQDFramework.UI`: `public static class PluginsPanel { public const string ModName = "Installed Plugins"; public static void Register(ModUIRegistry registry); }`

**Security flag:** `none`

**Does NOT cover:** preloader patchers and non-BepInEx mods in the plugin list; plugins that load after the cache is built (they appear after Refresh only if registered in `Chainloader.PluginInfos`); blocking mods on a mismatch.

- [x] **Step 1: Implement `GameVersion`** — `Current` returns `UnityEngine.Application.version` and `Unity` returns `Application.unityVersion` (both inside try/catch returning `null` on failure). `Check` lazily creates one `GameVersionChecker(new BepInExLogAdapter(FrameworkPlugin.Log), Current)` (when `FrameworkPlugin.Log` is null, return `Unknown` without caching the checker), catches every exception, logs it through `FrameworkPlugin.Log` and returns `Unknown`. XML docs on every public member.
- [x] **Step 2: Implement `PluginsPanel`** mirroring `ToolsPanel`'s structure (never throws, null-registry logged, errors via `BepInExLogAdapter`). `Register` adds the entry with description `"Lists the BepInEx plugins that are loaded, with version and GUID."` at priority `890`. The draw callback keeps a cached `IReadOnlyList<string>` built on first draw from `Chainloader.PluginInfos.Values` (`Metadata.Name`, `Metadata.Version?.ToString()`, `Metadata.GUID` → `PluginSummary` → `PluginListFormatter.Format`); draws a `"Refresh"` button that clears the cache, then one `Label` per line, or `"No plugins found."` when empty. A failure while building the list is logged once and shows an error label.
- [x] **Step 3: Wire `FrameworkPlugin.Awake`** — after the existing `"MQDFramework {version} loaded"` line add, inside the same try block, `Log.LogInfo($"Game version {GameVersion.Current ?? "(unknown)"}, Unity {GameVersion.Unity ?? "(unknown)"}");` and, directly after `ToolsPanel.Register(UIRegistry);`, `PluginsPanel.Register(UIRegistry);`. Add the `using MQDFramework.Helpers;` directive if missing.
- [x] **Step 4: Verify build, tests, lint**
  Run: `dotnet build MQDFramework.sln -c Release` then `dotnet test tests/MQDFramework.Tests -c Release` then `dotnet format MQDFramework.sln --verify-no-changes --severity warn`
  Expected: 0 errors, 0 warnings from the new files, all tests PASS, format exits 0.
- [x] **Step 5: Checkpoint** — files: `GameVersion.cs`, `PluginsPanel.cs`, `FrameworkPlugin.cs`. In-game verification is M11/M12 (Task 6); results are recorded in Task 7 as `NOT RUN` unless the game is available.

---

### Task 5: Coverage and VS Code tasks

**Files:**
- Modify: `tests/MQDFramework.Tests/MQDFramework.Tests.csproj`, `.gitignore`, `docfx/how-to/run-unit-tests.md`
- Create: `.config/dotnet-tools.json`, `.vscode/tasks.json`

**Interfaces:** Consumes `nothing`. Produces `nothing`.

**Security flag:** `none`

**Does NOT cover:** a CI coverage gate; coverage in the `ci.yml` workflow; the `launch.json` MQDAPI had.

- [x] **Step 1: Add coverlet** — in the tests csproj add `<PackageReference Include="coverlet.collector" Version="6.0.2" PrivateAssets="all" />` to the existing package `ItemGroup`.
- [x] **Step 2: Create `.config/dotnet-tools.json`** pinning `dotnet-reportgenerator-globaltool` at `5.4.1` (command `reportgenerator`); use the nearest version that restores if this one is unavailable. Run `dotnet tool restore`; expected: tool restored.
- [x] **Step 3: Create `.vscode/tasks.json`** (version `2.0.0`), every task `"type": "process"`, `"command": "dotnet"`, with these labels and `args`: `Build` → `build MQDFramework.sln -c Release`; `Test` → `test tests/MQDFramework.Tests -c Release`; `Format check` → `format MQDFramework.sln --verify-no-changes --severity warn`; `Format fix` → `format MQDFramework.sln --severity warn`; `Coverage` → `test tests/MQDFramework.Tests -c Release --collect "XPlat Code Coverage" --results-directory TestResults`; `Coverage report` → `tool run reportgenerator -reports:TestResults/**/coverage.cobertura.xml -targetdir:coverage-report -reporttypes:Html`. Mark `Build` as the default build task and `Test` as the default test task.
- [x] **Step 4: Un-ignore the tasks file** — in `.gitignore` replace the line `.vscode/` with two lines `.vscode/*` and `!.vscode/tasks.json`.
  Run: `git check-ignore -v .vscode/tasks.json` — Expected: no output (exit 1). `git check-ignore -v .vscode/other.json` — Expected: matches `.vscode/*`.
- [x] **Step 5: Verify coverage works**
  Run: `dotnet test tests/MQDFramework.Tests -c Release --collect "XPlat Code Coverage" --results-directory TestResults` then `dotnet tool run reportgenerator -reports:"TestResults/**/coverage.cobertura.xml" -targetdir:coverage-report -reporttypes:Html`
  Expected: a `coverage.cobertura.xml` exists under `TestResults` and `coverage-report/index.html` is created. If coverlet cannot collect on net472, remove the coverlet reference and `Coverage`/`Coverage report` tasks and tool manifest, keep the other tasks, and record the limitation in `docfx/reference/status-and-known-issues.md` under "Build and CI" (low).
- [x] **Step 6: Document** — append a "Measure code coverage" section to `docfx/how-to/run-unit-tests.md`: the two commands from Step 5, the report location (`coverage-report/index.html`, gitignored), the VS Code task names, and that coverage is informational only.
- [x] **Step 7: Checkpoint** — files: tests csproj, `.gitignore`, `.config/dotnet-tools.json`, `.vscode/tasks.json`, `run-unit-tests.md`.

---

### Task 6: Documentation for the new features and Nexus

**Files:**
- Modify: `docfx/how-to/run-manual-checks.md`, `docfx/reference/modules-and-mods.md`, `docfx/reference/overlay-and-ui.md`, `docfx/reference/compatibility.md`, `docfx/how-to/make-a-mod-reload-safe.md`, `docfx/how-to/index.md`, `docfx/how-to/toc.yml`
- Create: `docfx/how-to/publish-to-nexus.md`

**Interfaces:** Consumes `nothing`. Produces `nothing`.

**Security flag:** `none`

**Does NOT cover:** a Nexus upload (manual, needs a mod page); Thunderstore (not wanted).

- [x] **Step 1: Manual checks** — in `run-manual-checks.md` add rows to the table `| M11 | Startup logs the game and Unity version; GameVersion.Check warns once on mismatch |` and `| M12 | The Installed Plugins entry lists plugins and Refresh picks up changes |`, and two sections after M10 in the existing style: **M11** (start the game; the log shows `Game version <x>, Unity <y>` after the loaded line; from a test mod call `GameVersion.Check("Test", "0.0.0-nomatch")` twice; exactly one warning appears) and **M12** (open the overlay; the "Installed Plugins" section lists `MQDFramework` with its version and GUID plus every other installed plugin, sorted by name; add a plugin DLL while running or use ScriptEngine reload then press Refresh; the list updates). Update any "M1–M10" wording on that page to "M1–M12".
- [x] **Step 2: Reference pages** — append to `reference/modules-and-mods.md` an "Registration events" section: the table from spec section 2, the main-thread rule, handler exceptions are logged and isolated, and a code sample (compiled-sample style is not required) subscribing in `Awake` and unsubscribing in `OnBeforeCleanup`. Append to `reference/overlay-and-ui.md` a short "Installed Plugins entry" section (priority 890, cached list, Refresh button, excludes preloader patchers). Append to `reference/compatibility.md` a "Game build check" section: `GameVersion.Current`, `GameVersion.Check(modName, expected)`, ordinal exact-match semantics, one warning per mod and expected value, never blocks.
- [x] **Step 3: Hot-reload note** — in `how-to/make-a-mod-reload-safe.md` add a short note: unsubscribe from `ModManager` events in `OnBeforeCleanup`; a handler left by an old build stays subscribed.
- [x] **Step 4: Create `how-to/publish-to-nexus.md`** with front matter `title: Publish to Nexus Mods` and these sections: *What you upload* (`MQDFramework-<version>-BepInEx.zip` from the release assets; layout `BepInEx/plugins/MQDFramework/` with the two DLLs and LICENSE; extracts into the game folder by hand or with Vortex); *Before you upload* (tag the release per `release.md`; check the zip contains no game files or decompiled code; version on the page equals the tag; read Nexus's current rules for AI-generated content and permissions); *Upload steps* (manual, via the mod page's Files tab: add main file, mark requirements — BepInEx 5 — and optional ScriptEngine, paste the changelog entry); *Page text checklist* (what it is, requirements, install steps, hot-reload note, source link, MIT license). State that Nexus has no publishing CLI, so this is manual, and that the game must have a Nexus page before a mod can be listed (see the gaps ledger).
- [x] **Step 5: Navigation** — add `- name: Publish to Nexus Mods` / `href: publish-to-nexus.md` to `how-to/toc.yml` after the "Release a new version" entry, and a matching bullet in `how-to/index.md` following that file's existing list style.
- [x] **Step 6: Checkpoint** — docs build is verified in Task 7.

---

### Task 7: Post-release gaps ledger, links, changelog, final verification

**Files:**
- Create: `docfx/reference/post-release-gaps.md`
- Modify: `docfx/reference/toc.yml`, `docfx/reference/status-and-known-issues.md`, `docfx/how-to/start-on-a-real-build.md`, `src/MQDFramework.Game/README.md`, `CHANGELOG.md`

**Interfaces:** Consumes `nothing`. Produces `nothing`.

**Security flag:** `none`

**Does NOT cover:** implementing any ledger row; each row is deferred until the game ships.

- [x] **Step 1: Create `post-release-gaps.md`** with front matter `title: Post-release gaps`. Intro: what the page is (everything blocked on the game shipping, with the action to take then) and how to maintain it (delete a row when done; record the outcome on the status page). Then the table with the 12 rows and four columns exactly as in spec section 6 (**Gap | Blocked on | When the game ships | Lands in**), followed by the "Parked ideas from MQDAPI (not planned)" bullet list from the same section. Check every relative link resolves.
- [x] **Step 2: Navigation and cross-links** — add `- name: Post-release gaps` / `href: post-release-gaps.md` to `reference/toc.yml` after "Status and known issues". Add a one-line link to the ledger near the top of `status-and-known-issues.md`, in the "Start on a real game build" how-to, and in `src/MQDFramework.Game/README.md` (plain relative path to the docfx source file there, since DocFX does not process that README).
- [x] **Step 3: Record unverified surface** — in `status-and-known-issues.md` "Unverified surface" add a medium-severity bullet: M11 and M12 (game version check, Installed Plugins entry) are `NOT RUN`; and add `M11`/`M12` rows with result `NOT RUN` to the in-game check results table if the game was not available (replace with `PASS`/`FAIL` and notes if it was).
- [x] **Step 4: Changelog** — under `## Unreleased` in `CHANGELOG.md` add entries in that file's style: Added `GameVersion` / `GameVersionChecker` (game build check and startup log line); `ModManager.ModRegistered` / `ModUnregistered` events; "Installed Plugins" overlay entry; Nexus publishing how-to; post-release gaps page; coverage run and VS Code tasks.
- [x] **Step 5: Full verification**
  Run: `dotnet build MQDFramework.sln -c Release` then `dotnet test tests/MQDFramework.Tests -c Release` then `dotnet format MQDFramework.sln --verify-no-changes --severity warn` then `docfx metadata docfx/docfx.json` then `docfx build docfx/docfx.json --warningsAsErrors`
  Expected: build 0 errors; all tests PASS; format exit 0; docs build completes with 0 warnings. Fix broken links or missing XML docs it reports.
- [x] **Step 6: Checkpoint** — summarize changed files to the user; commit only if asked.

---

## Self-review notes

- Spec coverage: section 1 → Tasks 1, 4; 2 → Task 2 (docs Task 6); 3 → Tasks 3, 4; 4 → Task 6; 5 → Task 5; 6 → Task 7. Non-goals have no tasks.
- Spec deviation recorded in the spec: warn-once logic lives in Core `GameVersionChecker` so it is unit-tested.
- Types match across tasks: `GameVersionChecker`, `GameVersionResult`, `PluginSummary`, `PluginListFormatter.Format`, `ModRegistered`/`ModUnregistered`.
