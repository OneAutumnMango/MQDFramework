# Polish, hardening and UI features Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers-optimized:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Close the real "low" known issues, harden CI/build scripts, add module-toggle, resizable-window and style-settings UI, and prepare framework 0.4.0 plus a template catch-up, all without the target game.
**Architecture:** Behaviour goes in `MQDFramework.Core` (no Unity/BepInEx/Harmony, unit-tested); the plugin layer stays a thin caller. Changes are additive so 0.3.0 mods keep working. Tasks run in order on stacked local branches, merged fast-forward into local `main`; nothing is pushed or tagged.
**Tech Stack:** C# (net472 plugin, net472+netstandard2.0 Core), xUnit tests, BepInEx 5, Harmony, DocFX, GitHub Actions YAML, bash.
**Spec:** `docs/specs/2026-12-10-polish-and-ui-design.md` (conflicts resolve against the spec).
**Assumptions:** Assumes `MQDFramework.Tests` (net472) can reference the plugin assembly for `ConfigBinder` tests — will NOT work if loading it needs Unity at test time (then P13 becomes won't-fix, recorded on the status page). Assumes each "low" item is real only once reproduced — an item that reproduces as not-a-bug is removed from the status page with no code change.

## Global Constraints

- Gate after every task: `dotnet build MQDFramework.sln -c Release` = 0 warnings, `dotnet test tests/MQDFramework.Tests -c Release` all pass, `dotnet format MQDFramework.sln --verify-no-changes --severity warn` clean (run `dotnet format MQDFramework.sln --severity warn` to fix).
- `src/MQDFramework.Core` must never reference Unity, BepInEx or Harmony; it builds for netstandard2.0 and net472.
- Additive only: no removal or rename of public members, no `readonly` field to property conversion, no new exception on an existing path. Existing `StyleManager.Gold/Green/Red/Grey` stay `public static readonly Color`.
- Public API needs XML doc comments. No game-specific names or code.
- New config defaults reproduce today's behaviour exactly (`FontSize` 0, `AccentColor` `#FFD740`).
- No push, no tag, no nuget publish, no remote branch deletion. Commit on local branches; commit trailer: `Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>`.
- Repos: `C:\msys64\home\david\mqd_modding\MQDFramework` (Tasks 1-9 except 8b) and `...\MQDTemplate` (Task 8b). Docs live in `docfx/`; status page is `docfx/reference/status-and-known-issues.md`; changelog `CHANGELOG.md` (entries under `## [Unreleased]`).
- Every task updates the docs it affects (status page, reference pages, `ConfigurationDocsTests` when settings change).

## Review Focus

- Detached `ModuleManager` must not block cleanup: `UnloadAll`/`Clear`/`UnloadModule` still work after detach (test in Task 3).
- `ModuleToggleQueue.Drain` with a mod unregistered between request and drain, a throwing module, and an unknown module name: no exception, one logged line each (Task 6).
- `WindowResize` with NaN/infinite delta and a screen smaller than the 200 px minimum: returns finite size ≥ 200 (Task 6).
- Invalid `AccentColor` (`""`, `"red"`, `"#GGGGGG"`, `"#FFF"`) falls back to the default, logs once (Task 6).
- `FontSize` out of range (-5, 3, 99) clamps to 0 or 8..32 per spec (Task 6).

---

### Task 1: Housekeeping

**Files:** Modify `MQDFramework/PROGRESS.md`; git branches in both repos.
**Interfaces:** Consumes nothing. Produces nothing.
**Security flag:** `none`
**Does NOT cover:** remote branch deletion.

- [ ] **Step 1:** In `MQDFramework`: `git branch -d content-helpers docs/adopter-docs-and-template-ci docs/diataxis docs/first-mod-template-split docs/framework-0.1.2 nuget-publishing`. In `MQDTemplate`: `git branch -d chore/framework-0.1.2 ci/template-ci-and-readme docs/template-ci-ran-on-github nuget-publishing template-polish`. Use `-d` only; if one refuses, leave it and report.
- [ ] **Step 2:** Append to `PROGRESS.md`: `- [ ] 13. Polish, hardening and UI features (spec: docs/specs/2026-12-10-polish-and-ui-design.md; plan: docs/plans/2026-12-10-polish-and-ui.md)`.
- [ ] **Step 3:** Commit on `main` of `MQDFramework`: `Plan and spec: polish, hardening and UI features` including the spec, plan and PROGRESS.md.

### Task 2: CI and build hardening (W2)

**Branch:** `w2-ci-hardening`. **Files:** Modify `NuGet.config`, `.github/workflows/release.yml`, `.github/workflows/docs.yml`, `scripts/package.sh`, `Directory.Build.props` (DeployToGame target — find it with grep), `docfx/reference/status-and-known-issues.md`, `docfx/how-to/set-up-hot-reload.md` (if it describes the copy), `CHANGELOG.md`.
**Interfaces:** Consumes nothing. Produces MSBuild property `BepInExCoreDir` (optional; defaults to `$(DeployDir)\..\core` when that folder exists).
**Security flag:** `none` *(workflow permissions are narrowed, not widened)*
**Does NOT cover:** running the workflows on GitHub; the `docfx metadata` warning regex (won't fix).

- [ ] **Step 1:** `NuGet.config`: add `<packageSourceMapping>` — `nuget.org` pattern `*`; `bepinex` pattern `BepInEx.*`. Verify: with `NUGET_PACKAGES` set to an empty temp dir, `dotnet restore MQDFramework.sln --force` succeeds and `bash scripts/check-nuget-package.sh`/consumer script paths still pass if runnable locally (otherwise run `dotnet restore` on `samples/SampleMod`).
- [ ] **Step 2:** `release.yml` release step: add `allowUpdates: true` and `omitBodyDuringUpdate: true`.
- [ ] **Step 3:** `package.sh`: select the interpreter by executing candidates (`python3 -c ''` then `python -c ''`), not `command -v`. Verify by running the script after a build with a fake failing `python3` first on `PATH` (a temp dir with an executable that exits 1) and with the real one.
- [ ] **Step 4:** `docs.yml`: workflow `permissions: contents: read`; `build` job `contents: read`; `deploy` job `pages: write`, `id-token: write`, `contents: read`; delete workflow-level `concurrency`, add `concurrency: {group: pages, cancel-in-progress: false}` to the `deploy` job only; add `Directory.Build.props` and `NuGet.config` to both `paths` lists.
- [ ] **Step 5:** `DeployToGame`: after the existing copy, if `$(BepInExCoreDir)` is non-empty and exists, copy `MQDFramework.dll` and `MQDFramework.Core.dll` there. Verify against a temp folder tree by invoking the target with `-p:DeployDir=<tmp>/plugins/MQDFramework` where `<tmp>/core` exists.
- [ ] **Step 6:** Lint workflows if `actionlint` is installed (`actionlint .github/workflows/*.yml`); otherwise parse with `python -c "import yaml,sys;[yaml.safe_load(open(f)) for f in sys.argv[1:]]" .github/workflows/*.yml`. Update status page Build and CI section (remove fixed bullets; list the workflow changes as "not yet run on GitHub" in Verification status) and CHANGELOG.
- [ ] **Step 7:** Gate commands, then commit and merge ff into `main`.

### Task 3: Core fixes C1-C5 (W3a)

**Branch:** `w3-core-fixes`. **Files:** Modify `src/MQDFramework.Core/Diagnostics/ReflectionDumper.cs`, `.../SceneNodeFormatter.cs`, `src/MQDFramework.Core/UI/ModUIRegistry.cs`, `.../ModUIEntry.cs`, `src/MQDFramework.Core/Modding/ModuleManager.cs`, `ModManager.cs`, `src/MQDFramework.Core/Logging/LogRingBuffer.cs`; tests in `tests/MQDFramework.Tests/{Diagnostics,UI,Modding,Logging}`; status page; CHANGELOG.
**Interfaces:** Consumes existing public API. Produces `LogRingBuffer.Revision` (`public long Revision { get; }`, increments on every add/clear) and `ModuleManager.IsDetached` (`public bool IsDetached { get; }`).
**Security flag:** `none`
**Does NOT cover:** changing `ReflectionDumper` enumerable output (by design); making `ModUIEntry` immutable.

- [ ] **Step 1: Reproduce each as a failing test** (names): `ReflectionDumperTests.Dump_ThrowingPropertyGetter_DoesNotThrow_AndNamesException` (C1; if the public entry points already cannot throw, record "not real" and skip), `SceneNodeFormatterTests.Format_NameWithNewline_IsEscaped` (assert output contains `\n` literal two-char escape and no raw line break inside the name), `SceneNodeFormatterTests.Format_MaxOmittedNodes_DoesNotOverflow` (C3: `OmittedNodes = int.MaxValue` prints a non-negative number), `ModUIRegistryTests.GetAllMods_AfterPriorityChange_ReflectsNewOrder` and `..._AfterModNameChange_...` (C4), `ModuleManagerTests.Detached_RegisterAndLoad_ReturnFalse_AndLog`, `Detached_UnloadAll_StillUnloadsLoadedModules`, `Detached_Clear_StillWorks`, `ModManagerTests.RegisterOrReplace_OldManagerDetached_ThenCleanup_UnpatchesOldModules` (C5, covers the ReloadableMod-style replace-then-cleanup), `LogRingBufferTests.Revision_IncrementsOnAddAndClear`.
- [ ] **Step 2:** Run `dotnet test tests/MQDFramework.Tests -c Release --filter "FullyQualifiedName~<name>"`; expected: the real ones FAIL. A test that passes already marks the item "not real".
- [ ] **Step 3:** Implement: ReflectionDumper public entry points catch and return a one-line `(dump failed: <ExceptionType>: <message>)`; formatter escapes `\n`, `\r` in names and uses `long` for omitted with a clamped printed value; `ModUIRegistry` stores each entry's sort key at cache time and rebuilds when a current key differs; `ModuleManager` gets `IsDetached` set by `ModManager.UnregisterMod`/`RegisterOrReplace` for the removed manager (internal setter) — detached `RegisterModule`/`LoadModule` warn via `ILog` and return false/no-op, unload and clear paths unchanged; `LogRingBuffer.Revision`.
- [ ] **Step 4:** Run the full gate. Update status page: remove fixed items, list any "not real" ones as removed, add won't-fix lines (spec list). CHANGELOG `### Fixed`/`### Added` (`LogRingBuffer.Revision`, `ModuleManager.IsDetached`).
- [ ] **Step 5:** Commit, merge ff into `main`.

### Task 4: Plugin fixes P1-P12 (W3b)

**Branch:** `w3-plugin-fixes`. **Files:** Modify `src/MQDFramework/Patching/{SafePatch,HarmonyModule}.cs`, `src/MQDFramework/FrameworkPlugin.cs`, `UI/{OverlayWindow,LayoutGuard,LogPanel}.cs`, `Helpers/ObjectFinder.cs`, `src/MQDFramework/Reload/ReloadableMod.cs` (P10 warning text only); docs (`docfx/how-to` page that documents `HarmonyModule`/patching, status page, CHANGELOG).
**Interfaces:** Consumes `LogRingBuffer.Revision` (Task 3). Produces `HarmonyModule.ApplyPatchClasses(Harmony harmony, params Type[] patchTypes)` — `protected PatchReport`, applies through `SafePatch.Apply` using the module's `ILog`.
**Security flag:** `none`
**Does NOT cover:** repairing `GUILayout.BeginArea`/`GUI.BeginGroup` (documented limitation); behaviour changes for conditional throws per event type (documented, P14).

- [ ] **Step 1:** Re-read each item in the spec table (P1-P12, P14) against the current code. For any item the code shows is not real, drop it and note it for the status page.
- [ ] **Step 2:** Implement per spec: P1 rollback continues past a failing `Unpatch` and lists failures; P2 snapshot taken inside the try; P3 reworded "not annotated" message and no spurious warning for reverse-only classes; P4 `ApplyPatchClasses`; P5 `FrameworkPlugin.Awake` assigns statics only at the end (reset on failure) and `OnDestroy` nulls `Mods`, `UIRegistry`, `Content`, `LogBuffer`, `Settings`, `Instance`, `Log`; P6 rethrow `ExitGUIException` from `DrawGuarded` after layout restore; P7 error-limiter keys for `Log` and `MQDFramework.Overlay` prefixed with `\u0001`; P8 two distinct warning texts (unsupported vs depth cap) and a doc note on `BeginArea`/`BeginGroup`; P9 `LogPanel` caches built lines keyed on `(LogBuffer.Revision, filter level)`; P10 warning text names `RegisterMod`; P11 overlay object `HideFlags.HideAndDontSave`... but only if it survives `DontDestroyOnLoad` (it does) and `GUI.depth = -1000` at the start of `OnGUI`; P12 `ObjectFinder.FindByPath*` compares path segments without per-object string building. Document P14 in the overlay/UI how-to as a limitation.
- [ ] **Step 3:** Gate commands. There is no Unity test harness: each change is compile-verified; list P1-P12 on the status page "Unverified surface" as "changed in 0.4.0, not run in a game". Remove the fixed bullets from the Plugin section.
- [ ] **Step 4:** Commit per logical group (SafePatch/HarmonyModule, FrameworkPlugin, overlay/UI, ObjectFinder), merge ff into `main`.

### Task 5: ConfigBinder tests and test-project wiring (W3c)

**Branch:** `w3-configbinder-tests`. **Files:** Modify `tests/MQDFramework.Tests/MQDFramework.Tests.csproj`; Create `tests/MQDFramework.Tests/Config/ConfigBinderTests.cs`; status page.
**Interfaces:** Consumes `ConfigBinder.Bind(ConfigFile)`, `ConfigBinder.WindowXEntry/WindowYEntry` (internal; use `InternalsVisibleTo` only if already present, otherwise test through the public `Bind`). Produces nothing.
**Security flag:** `none`
**Does NOT cover:** Unity types.

- [ ] **Step 1:** Add a `ProjectReference` from the tests to `src/MQDFramework/MQDFramework.csproj` (and BepInEx package reference if not transitive). Write tests: `Bind_NewFile_ReturnsDefaults`, `Bind_ExistingValues_AreRead` (write a `.cfg` with `[Overlay]` `WindowWidth = 640` first), `Bind_BelowMinimumWidth_IsNormalizedTo200`, `Bind_WritesDocumentedKeys` (the file after `Save()` contains every key in `ConfigurationDocsTests`' list).
- [ ] **Step 2:** Run `dotnet test ... --filter ConfigBinderTests`. If the plugin assembly cannot be loaded or referenced without Unity, revert the wiring, record P13 as won't-fix on the status page with the exact error, and finish.
- [ ] **Step 3:** Gate commands; remove the "ConfigBinder has no unit tests" bullet; commit; merge ff into `main`.

### Task 6: Core logic for UI features (W4a)

**Branch:** `w4-ui-core`. **Files:** Create `src/MQDFramework.Core/Modding/ModuleToggleQueue.cs`, `src/MQDFramework.Core/UI/WindowResize.cs`, `src/MQDFramework.Core/UI/ColorParser.cs`; Modify `src/MQDFramework.Core/Config/FrameworkSettings.cs`; tests `Modding/ModuleToggleQueueTests.cs`, `UI/WindowResizeTests.cs`, `UI/ColorParserTests.cs`, `Config/FrameworkSettingsTests.cs`; docs configuration reference page (find with grep for `EnableSelfTest`) and `ConfigurationDocsTests` expectations.
**Interfaces:** Consumes `ModManager.TryGetModuleManager(string, out ModuleManager)`, `ModuleManager.LoadModule/UnloadModule/IsModuleLoaded`, `ILog` (`Info/Warn/Error`). Produces:
- `public sealed class ModuleToggleQueue { public void Request(string modName, string moduleName, bool load); public int Pending { get; } public int Drain(ModManager mods, ILog log); }` — `Drain` returns number applied, never throws.
- `public static class WindowResize { public const float MinExtent = 200f; public static void Apply(float startWidth, float startHeight, float deltaX, float deltaY, float screenWidth, float screenHeight, out float width, out float height); }`
- `public static class ColorParser { public static bool TryParseHex(string text, out float r, out float g, out float b); }` — accepts `#RRGGBB` only, case-insensitive.
- `FrameworkSettings.FontSize` (`public int`, default 0; `Normalize`: values <8 become 0 when ≤0 else 8, >32 become 32; i.e. 0 stays 0, 1..7 → 8) and `FrameworkSettings.AccentColor` (`public string`, default `"#FFD740"`; `Normalize` replaces an unparsable value with the default).
**Security flag:** `none`
**Does NOT cover:** alpha channel colours, `#RGB` shorthand.

- [ ] **Step 1: Failing tests** — `ModuleToggleQueueTests`: `Drain_AppliesRequestsInOrder`, `Request_SameModuleTwice_LastWins`, `Drain_UnknownMod_LogsAndContinues`, `Drain_UnknownModule_LogsAndContinues`, `Drain_ThrowingModule_LogsAndDoesNotThrow`, `Drain_ModUnregisteredAfterRequest_LogsAndContinues`, `Drain_ClearsPending`. `WindowResizeTests`: `Apply_ClampsToMinimum`, `Apply_ClampsToScreen`, `Apply_NaNDelta_KeepsStartSize`, `Apply_InfiniteDelta_ClampsFinite`, `Apply_ScreenSmallerThanMinimum_ReturnsMinimum`. `ColorParserTests`: `TryParseHex_Valid_ReturnsComponents` (`#FFD740` → 1, 0.8431, 0.2510 within 0.001), `TryParseHex_Lowercase_Valid`, and `TryParseHex_Invalid_ReturnsFalse` for `""`, `null`, `"red"`, `"#GGGGGG"`, `"#FFF"`, `"FFD740"`. `FrameworkSettingsTests`: `Normalize_FontSize_Clamps` (-5→0, 0→0, 3→8, 12→12, 99→32), `Normalize_InvalidAccentColor_FallsBackToDefault`, `Defaults_FontSize0_Accent_FFD740`.
- [ ] **Step 2:** Run the new tests; expected FAIL (types missing).
- [ ] **Step 3:** Implement the signatures above in Core (no Unity types). `ModuleToggleQueue` stores a per-(mod,module) latest request preserving first-request order.
- [ ] **Step 4:** Update the configuration reference page and `ConfigurationDocsTests` for the new `[Style]` keys `FontSize` and `AccentColor`. Run the full gate.
- [ ] **Step 5:** Commit, merge ff into `main`.

### Task 7: Plugin UI features (W4b)

**Branch:** `w4-ui-plugin`. **Files:** Create `src/MQDFramework/UI/ModulesPanel.cs`; Modify `src/MQDFramework/FrameworkPlugin.cs` (register panel, add `Update` that drains the queue, expose `internal static ModuleToggleQueue ToggleQueue`), `Config/ConfigBinder.cs` (bind `[Style]` keys), `UI/OverlayWindow.cs` (resize handle, persist size), `UI/StyleManager.cs`, `UI/UIComponents.cs` and any drawing that used `StyleManager.Gold` (use `Accent`); docs (how-to for the overlay, reference pages, `docfx/how-to/run-manual-checks.md` M14-M16, status page, CHANGELOG).
**Interfaces:** Consumes Task 6's `ModuleToggleQueue`, `WindowResize.Apply`, `ColorParser.TryParseHex`, `FrameworkSettings.FontSize/AccentColor`; Task 4's `FrameworkPlugin` static reset behaviour. Produces `StyleManager.Accent` (`public static Color Accent { get; }`, initially `Gold`) and `internal static void StyleManager.Apply(FrameworkSettings settings)`; `ModulesPanel.Register(ModUIRegistry registry)`.
**Security flag:** `none`
**Does NOT cover:** persisting per-module toggle state across restarts; resizing via keyboard; new colour settings beyond the accent.

- [ ] **Step 1:** `ConfigBinder`: bind `Style/FontSize` (default 0) and `Style/AccentColor` (default `#FFD740`) with descriptions; `Normalize` already clamps. After Task 5 exists, add `ConfigBinderTests` cases `Bind_StyleDefaults` and `Bind_InvalidAccentColor_NormalizedToDefault` (skip if Task 5 was recorded won't-fix).
- [ ] **Step 2:** `StyleManager`: add `Accent` and `Apply`; `Apply` parses `AccentColor` (invalid already normalised), stores it, and records `FontSize`; the lazily built `WrapLabel`/`SectionHeader` styles set `fontSize` when `FontSize > 0` (rebuild them when `Apply` runs). Replace internal uses of `Gold` for headings/highlights with `Accent`. `FrameworkPlugin.Awake` calls `StyleManager.Apply(Settings)`.
- [ ] **Step 3:** `ModulesPanel`: draws, for each `FrameworkPlugin.Mods.GetAllMods()` entry, a heading and one `UIComponents.Toggle(moduleName, isLoaded)` per module name; when the returned value differs, call `ToggleQueue.Request(mod, module, newValue)`. Read the module list once per draw (snapshot to a list) so the control count is stable. `FrameworkPlugin.Update` calls `ToggleQueue.Drain(Mods, ...)` guarded by try/catch; registered in `Awake` after `PluginsPanel.Register`.
- [ ] **Step 4:** `OverlayWindow` resize: draw a small `GUI.RepeatButton`/label handle in the bottom-right using a Rect from the current window rect; on mouse drag, call `WindowResize.Apply` with the drag-start size and delta, write the result to `settings.WindowWidth` and `settings.MaxWindowHeight`; persist both through `ConfigBinder` entries (expose `WindowWidthEntry`/`MaxWindowHeightEntry` internally like `WindowXEntry`) in `SavePosition`, only when changed. Reset `_rect.height = 0f` behaviour must stay intact so the window still auto-sizes.
- [ ] **Step 5:** Docs: add M14 (module toggle), M15 (resize and persistence), M16 (style settings) to `run-manual-checks.md` with concrete steps and result `NOT RUN`; add them to the status page results table as `NOT RUN` and to Unverified surface; remove the "overlay not resizable", "StyleManager values fixed", "no module-toggle UI" bullets; CHANGELOG `### Added`.
- [ ] **Step 6:** Full gate plus docs build (`docfx metadata docfx/docfx.json` then `docfx build docfx/docfx.json --warningsAsErrors` if `docfx` is installed; otherwise report it was not run). Commit, merge ff into `main`.

### Task 8: Release preparation and template catch-up (W5)

**8a (framework).** **Branch:** `w5-release-0.4.0`. **Files:** Modify `src/MQDFramework/FrameworkPlugin.cs` (`[BepInPlugin]` version `0.4.0`), `CHANGELOG.md`, `README.md` and any docfx page naming `0.3.0` as current (grep `0\.3\.0`; leave historical mentions in status/changelog), `PROGRESS.md` (tick item 13).
- [ ] Move `[Unreleased]` entries under `## [0.4.0] - <YYYY-MM-DD of tagging>` using the literal text `UNRELEASED` for the date (the user sets it at tagging); keep an empty `[Unreleased]`. Run the gate and `bash scripts/check-tag-version.sh 0.4.0` (expected pass). Run `bash scripts/package.sh 0.4.0 dist` and `dotnet pack src/MQDFramework.Package -c Release -p:PackageVersion=0.4.0 -o <tmp>/nupkg`. Commit; merge ff into `main`.

**8b (template).** **Branch (in `MQDTemplate`):** `framework-0.4.0`, NOT merged. **Files:** Modify `MyMod/MyMod.csproj` (`MQDFrameworkVersion` 0.4.0), `MyMod/Plugin.cs` (`BepInDependency(..., "0.4.0")`; short `RegisterContent` example inside the existing `//#if (!no-tutorial)` guard), `tests/Template.Tests/Snapshots/**` (regenerate), docs in the framework repo that name the template's pin (`docfx/reference/mod-template.md`, grep `0\.2\.0`).
**Interfaces:** Consumes `ReloadableMod.RegisterContent` (read its exact signature in `src/MQDFramework/Reload/ReloadableMod.cs`).
- [ ] Build against the packed 0.4.0 package using a temporary local feed (`dotnet nuget add source <tmp>/nupkg --name local-0.4.0` removed afterwards, or `RestoreSources` via a temp `nuget.config`), run the template tests (`dotnet test tests/Template.Tests`), review and accept the Verify snapshot diffs (only the version, dependency and example lines may change), commit. Template remains unmerged until 0.4.0 is on nuget.org.

### Task 9: Final verification

- [ ] On `main`: gate commands; docs build if `docfx` available; `git status` clean; `git log --oneline main` shows the stacked commits; summarise per workstream: what changed, what was not run (every plugin/UI change, workflow edits, M14-M16), and the user's release steps (tag framework `0.4.0`, confirm on nuget.org, merge `framework-0.4.0` in `MQDTemplate`, tag template `0.2.0`; set the `UNRELEASED` date in `CHANGELOG.md` first).
