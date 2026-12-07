# MQDFramework Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers-optimized:subagent-driven-development (recommended) or superpowers-optimized:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build the game-agnostic MQDFramework shell (module system, IMGUI overlay with log panel, config, hot-reload support, debugging helpers) as a BepInEx 5 plugin, with a unit-tested Unity-free Core.
**Architecture:** `MQDFramework.Core` (netstandard2.0, no Unity/BepInEx/Harmony refs) holds all logic that can be tested without Unity. `MQDFramework` (net472) is the BepInEx plugin: it adapts Core to Harmony/BepInEx/IMGUI. `MQDFramework.Game` is an empty placeholder. Dependency direction: `Game` → `MQDFramework` → `Core`.
**Tech Stack:** C# (latest LangVersion), netstandard2.0 + net472, BepInEx.Core 5.4.21, HarmonyX 2.7.0, UnityEngine.Modules 2018.4.0 (BepInEx NuGet feed), xUnit 2.9.2, DocFX (generated docs), GitHub Actions, `dotnet` SDK 9.0.301.
**Spec:** `docs/specs/2026-12-07-mqdframework-design.md`
**Assumptions:**
- The GitHub Actions workflows (`ci.yml`, `release.yml`, `docs.yml`) cannot run locally and there is no remote. Everything they call is verified locally first (`dotnet build/test/format`, `scripts/*.sh`, `docfx build`); the workflow YAML itself and the Pages deploy are verified only on the first push — will NOT be proven by this plan. Enabling Pages (Settings → Pages → Source: GitHub Actions) is a manual step for the user once a remote exists.
- Assumes network access for the first `dotnet restore` (the `nuget.bepinex.dev` feed hosts `UnityEngine.Modules` 2018.x; nuget.org only has 2021.3.33) — will NOT build offline on a clean machine.
- Assumes Windows: Core tests run on .NET Framework 4.7.2 via `dotnet test`; no `mono`/`msbuild` on PATH is needed. Will NOT run on Linux CI without mono — the build and test jobs are therefore `windows-latest`; release packaging and docs run on `ubuntu-latest` (docs installs `mono-complete`, as the reference project's proven docs workflow did).
- Assumes the test bed (`C:\Program Files (x86)\Steam\steamapps\common\MageQuit`, Unity 2018.4.0f1, Mono) is usable for manual checks. Its BepInEx is currently disabled (`doorstop_config.ini.stop`) and ScriptEngine is not installed. Manual tasks need the user's go-ahead before touching that folder (renaming files, copying DLLs, installing ScriptEngine) — will NOT proceed without it. Launching the game is also manual (or via the `universal-modder:mod-game-worker` agent).
- Assumes HarmonyX 2.7.0 (compile-time) is API-compatible with the runtime `0Harmony.dll` in the test bed's `BepInEx/core`; compiling against an older version than runtime is the safe direction.

## Global Constraints

- BepInEx 5 + Harmony only; no IL2CPP, no BepInEx 6.
- `MQDFramework.Core` targets `netstandard2.0` and references **no** Unity, BepInEx or Harmony assemblies. Tests exercise Core only.
- `MQDFramework`, `MQDFramework.Game`, tests, and samples target `$(UnityTargetFramework)` (= `net472`), defined once in `Directory.Build.props`, along with `UnityVersion` (= `2018.4.0`).
- Dependencies come from NuGet only. No third-party or game DLLs are committed. Game assemblies, when needed later, live in a gitignored `lib/`.
- No game-specific code, classes, DLLs or names from MageQuit or the target game in `src/`, `tests/`, `samples/` or `docfx/`. Development docs (`docs/`, `CLAUDE.md`, `PROGRESS.md`) may name the local test bed where needed (setup paths, manual checks).
- Language features must work on net472/netstandard2.0: no `record`, `init`, ranges/indices, default interface members, `Span<T>`.
- Plugin GUID `com.mqdframework.core` (must differ from the old framework's `com.magequit.modframework`); default overlay toggle key `F6`; default log buffer 1000 lines; default max overlay height 800 px.
- No exception may escape a Unity callback (`Awake`, `Update`, `OnGUI`, `OnDestroy`) from framework code; failures are logged with context.
- A throwing mod draw callback is logged at most once per second per mod and shown as an error row.
- Duplicate mod/module registration warns and returns the existing entry. `ModUIRegistry.RegisterMod` is the exception: it upserts (re-registering keeps `IsExpanded`/`IsEnabled`) and throws `ArgumentException`/`ArgumentNullException` for an empty name or null draw callback, so framework callers (`FrameworkPlugin`, `ReloadableMod.RegisterMod`) catch and log, never letting it escape a Unity callback.
- Log buffer, scene dump and reflection dump are bounded (lines, depth, nodes, value length).
- Every public type and member in `src/` has an XML doc comment: `CS1591` is an error in the `src` projects (`<WarningsAsErrors>$(WarningsAsErrors);CS1591</WarningsAsErrors>`); tests and samples set `<NoWarn>$(NoWarn);1591</NoWarn>`.
- Docs: code samples in articles are included from compiled files (never pasted); `docfx build --warningsAsErrors` must pass; generated output (`docfx/api`, `docfx/_site`) is gitignored.
- Releases: tag name (no `v` prefix) must equal the version in `[BepInPlugin]` in `FrameworkPlugin.cs`; the release workflow reuses `ci.yml` and the `build-output` artifact it uploads.
- Local git only: do not add a remote or push. Every commit message ends with the line `Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>`.
- Only publicly released builds of the target game are ever used; nothing from a leaked build.

## Review Focus

1. Log events can arrive from non-main threads → `LogRingBuffer` must be thread-safe (pinned in Task 5).
2. Module lifecycle failures and reloads: a throwing `OnLoad`/`OnUnload` must leave a consistent `IsLoaded` and not stop other modules unloading; a mod re-registered after a hot-reload must get a fresh `ModuleManager`, never stale modules (pinned in Tasks 2 and 3).
3. A release tag that does not match the plugin version must fail before anything is published (pinned in Task 12 by `scripts/check-tag-version.sh`).
4. Reflection/scene dumps over cyclic graphs, throwing property getters, huge collections or huge hierarchies must terminate and stay bounded (pinned in Task 6).
5. A throwing draw callback must not break the overlay or flood the log (pinned in Task 5 for the limiter; manual in Task 8).

## File Structure

```
MQDFramework.sln
NuGet.config                         # nuget.org + nuget.bepinex.dev
.editorconfig                        # code style + analyzer severities used by the lint job
Directory.Build.props                # shared versions and target framework
Directory.Build.props.user.example   # DeployDir sample (real .user file is gitignored)
CLAUDE.md  LICENSE  README.md  PROGRESS.md
CHANGELOG.md
scripts/       check-tag-version.sh package.sh
.github/workflows/  ci.yml release.yml docs.yml
docfx/         docfx.json toc.yml index.md README.md  articles/*.md  (api/ and _site/ generated, gitignored)
src/MQDFramework.Core/               # netstandard2.0, Unity-free
  Logging/      LogLevel.cs ILog.cs LogEntry.cs LogRingBuffer.cs
  Modding/      IPatchContext.cs IModule.cs BaseModule.cs ModuleManager.cs ModManager.cs
  UI/           ModUIEntry.cs ModUIRegistry.cs
  Config/       FrameworkSettings.cs
  Diagnostics/  PatchReport.cs ErrorRateLimiter.cs ReflectionDumper.cs SceneNode.cs SceneNodeFormatter.cs
src/MQDFramework/                    # net472 BepInEx plugin
  FrameworkPlugin.cs
  Patching/     HarmonyPatchContext.cs HarmonyModule.cs SafePatch.cs
  Logging/      BepInExLogAdapter.cs LogCapture.cs
  Config/       ConfigBinder.cs
  UI/           OverlayWindow.cs UIComponents.cs StyleManager.cs LogPanel.cs ToolsPanel.cs
  Reload/       ReloadableMod.cs
  Helpers/      ObjectFinder.cs SceneDumper.cs
src/MQDFramework.Game/               # placeholder
  IGameBridge.cs GameBridge.cs README.md
samples/SampleMod/                   # reloadable sample used for hot-reload verification
tests/MQDFramework.Tests/            # xUnit, Core only
  Helpers/ RecordingLog.cs FakePatchContextFactory.cs
  Docs/ ConfigurationDocsTests.cs
docs/specs/  docs/plans/  docs/manual-test.md
```

---

### Task 1: Repo scaffold

**Files:**
- Create: `MQDFramework.sln`, `.editorconfig`, `NuGet.config`, `Directory.Build.props`, `Directory.Build.props.user.example`, `CLAUDE.md`, `LICENSE`, `.github/workflows/ci.yml`
- Create: `src/MQDFramework.Core/MQDFramework.Core.csproj`, `src/MQDFramework/MQDFramework.csproj`, `src/MQDFramework.Game/MQDFramework.Game.csproj`, `tests/MQDFramework.Tests/MQDFramework.Tests.csproj`
- Modify: `docs/specs/2026-12-07-mqdframework-design.md`, `PROGRESS.md`

**Interfaces:**
- Consumes: nothing
- Produces: a solution where `dotnet build MQDFramework.sln -c Release` and `dotnet test` succeed with empty projects; MSBuild properties `UnityTargetFramework`, `UnityVersion`, `BepInExVersion`, `HarmonyXVersion`, `DeployDir` (optional).

**Security flag:** `none`

**Does NOT cover:** the deploy target runs only when `DeployDir` is set and exists; with it unset, build never touches any game folder.

- [x] **Step 1: Write `Directory.Build.props`** (content step, exact text):

```xml
<Project>
  <PropertyGroup>
    <LangVersion>latest</LangVersion>
    <UnityTargetFramework>net472</UnityTargetFramework>
    <UnityVersion>2018.4.0</UnityVersion>
    <BepInExVersion>5.4.21</BepInExVersion>
    <HarmonyXVersion>2.7.0</HarmonyXVersion>
    <GenerateDocumentationFile>true</GenerateDocumentationFile>
  </PropertyGroup>
  <Import Project="$(MSBuildThisFileDirectory)Directory.Build.props.user"
          Condition="Exists('$(MSBuildThisFileDirectory)Directory.Build.props.user')" />
</Project>
```

- [x] **Step 2: Write `Directory.Build.props.user.example`** (exact text):

```xml
<!-- Copy to Directory.Build.props.user (gitignored) and set your BepInEx plugins folder. -->
<Project>
  <PropertyGroup>
    <DeployDir>C:\path\to\Game\BepInEx\plugins</DeployDir>
  </PropertyGroup>
</Project>
```

- [x] **Step 3: Write `NuGet.config`** with two sources: `nuget.org` (`https://api.nuget.org/v3/index.json`) and `bepinex` (`https://nuget.bepinex.dev/v3/index.json`).

- [x] **Step 4: Write the four csproj files** (content step):
  - Every `src/` csproj also sets `<WarningsAsErrors>$(WarningsAsErrors);CS1591</WarningsAsErrors>` (missing XML docs fail the build); the tests csproj sets `<NoWarn>$(NoWarn);1591</NoWarn>`.
  - `MQDFramework.Core.csproj`: `Microsoft.NET.Sdk`, `TargetFramework` `netstandard2.0`, `RootNamespace` `MQDFramework`, no package references.
  - `MQDFramework.csproj`: `TargetFramework` `$(UnityTargetFramework)`, `RootNamespace` `MQDFramework`, `AssemblyName` `MQDFramework`; `ProjectReference` to Core; `PackageReference` `BepInEx.Core` `$(BepInExVersion)`, `HarmonyX` `$(HarmonyXVersion)`, `UnityEngine.Modules` `$(UnityVersion)`, each with `PrivateAssets="all"` and `ExcludeAssets="runtime"` so nothing third-party is copied to output; a target `DeployToGame` (`AfterTargets="Build"`, `Condition="'$(DeployDir)' != '' And Exists('$(DeployDir)')"`) that copies `$(TargetPath)` and the `MQDFramework.Core.dll` from `$(OutDir)` into `$(DeployDir)`.
  - `MQDFramework.Game.csproj`: `$(UnityTargetFramework)`, `RootNamespace` `MQDFramework.Game`, `ProjectReference` to `MQDFramework`.
  - `MQDFramework.Tests.csproj`: `$(UnityTargetFramework)`, `IsPackable` false, packages `Microsoft.NET.Test.Sdk` 17.12.0, `xunit` 2.9.2, `xunit.runner.visualstudio` 2.8.2, `ProjectReference` to Core only.

- [x] **Step 5: Write `CLAUDE.md`** (exact text):

```markdown
# MQDFramework

Game-agnostic BepInEx 5 / Harmony modding framework for a Unity Mono game. Spec: docs/specs/. Plan: docs/plans/. Progress: PROGRESS.md.

- Build: `dotnet build MQDFramework.sln -c Release`
- Test (Core only): `dotnet test tests/MQDFramework.Tests -c Release` (CI runs it with `--no-build` against the `build` job's artifact)
- Lint (also run in CI): `dotnet format MQDFramework.sln --verify-no-changes --severity warn`; fix locally with `dotnet format MQDFramework.sln --severity warn`
- `src/MQDFramework.Core` is netstandard2.0 and must never reference Unity, BepInEx or Harmony.
- No game-specific code, names or DLLs in this repo. Game code goes in `src/MQDFramework.Game` after decompiling a real build.
- Local deploy: copy `Directory.Build.props.user.example` to `Directory.Build.props.user` and set `DeployDir`.
- Manual in-game checks: docs/manual-test.md.
```

- [x] **Step 6: Write `LICENSE`** as the standard MIT text, copyright holder `MQDFramework contributors`, year 2026.

- [x] **Step 7: Write `.editorconfig`** (content step): `root = true`; `[*]` with `charset = utf-8`, `end_of_line = crlf`, `insert_final_newline = true`, `trim_trailing_whitespace = true`; `[*.cs]` with `indent_style = space`, `indent_size = 4`, `csharp_style_namespace_declarations = block_scoped:warning`, `dotnet_sort_system_directives_first = true`, `csharp_using_directive_placement = outside_namespace:warning`, `dotnet_style_qualification_for_field = false:warning`, `csharp_new_line_before_open_brace = all`, `dotnet_diagnostic.IDE0005.severity = warning` (unused usings), `dotnet_diagnostic.IDE0044.severity = warning` (make field readonly); `[*.{csproj,props,xml,json,yml}]` with `indent_size = 2`.

- [x] **Step 8: Write `.github/workflows/ci.yml`**: name `CI`; triggers `push` to `main`, `pull_request`, `workflow_dispatch` and `workflow_call` (so `release.yml` can reuse it); `concurrency` group `ci-${{ github.ref }}` with `cancel-in-progress: true` only for pull requests. Three jobs on `windows-latest`, each starting with `actions/checkout@v4` and `actions/setup-dotnet@v4` (`dotnet-version: 9.0.x`):
  - `lint`: `dotnet restore MQDFramework.sln` then `dotnet format MQDFramework.sln --verify-no-changes --severity warn --no-restore`. A formatting or style/analyzer violation at warning level fails the job.
  - `build`: `dotnet build MQDFramework.sln -c Release`, then `actions/upload-artifact@v4` named `build-output` with path `**/bin/Release/**`, `retention-days: 7`, `if-no-files-found: error`.
  - `test` (`needs: build`): `dotnet restore MQDFramework.sln`, `actions/download-artifact@v4` (name `build-output`, path `.`), then `dotnet test tests/MQDFramework.Tests -c Release --no-restore --no-build`. Tests therefore run against the exact binaries the `build` job produced and the release workflow packages.

- [x] **Step 9: Create the solution and add projects**

Run: `dotnet new sln -n MQDFramework --format sln` then `dotnet sln add src/MQDFramework.Core src/MQDFramework src/MQDFramework.Game tests/MQDFramework.Tests`
Expected: four "added to the solution" lines.

- [x] **Step 10: Amend the spec** (content step) so the plan and spec agree. In `docs/specs/2026-12-07-mqdframework-design.md`:
  - Core table row: append `, `LogRingBuffer`, `ErrorRateLimiter`, `ReflectionDumper`, `SceneNode`/`SceneNodeFormatter`` (these are Unity-free and therefore tested in Core).
  - Framework table row: replace `helpers (`ObjectFinder`, `SceneDumper`, `ReflectionDumper`, `SafePatch`)` with `helpers (`ObjectFinder`, `SceneDumper`, `SafePatch`)`.
  - Repo layout block: add the line `  samples/SampleMod/       (reloadable sample for hot-reload verification)`.
  - Testing section: change the CI sentence to `CI (GitHub Actions workflow files, not pushed anywhere yet): `ci.yml` with `lint` (`dotnet format --verify-no-changes` using `.editorconfig`), `build` (uploads `build-output`) and `test` (downloads `build-output`, runs `dotnet test --no-build`) jobs on Windows, also callable via `workflow_call`; `release.yml` packages tagged releases; `docs.yml` builds and deploys the DocFX site.`
  - Add `.editorconfig`, `CHANGELOG.md`, `scripts/`, `.github/workflows/{ci,release,docs}.yml` and `docfx/` to the repo layout block.
  - Non-goals: replace `Publishing, docs site, GitHub remote` with `Publishing to mod sites (Nexus, Thunderstore) and pushing to a GitHub remote (the workflows are written but unrun until a remote exists)`.
  - Add a "Release" section: tag (no `v` prefix) must equal the `[BepInPlugin]` version; assets are `MQDFramework-<version>-BepInEx.zip` (`BepInEx/plugins/MQDFramework/` containing `MQDFramework.dll`, `MQDFramework.Core.dll`, `LICENSE`) plus the loose DLLs and XML docs for mod developers.
  - Add a "Documentation" section: DocFX site in `docfx/` combining generated API reference (from XML comments; missing comments fail the build) with handwritten articles; code samples are included from compiled sample files; published to GitHub Pages by `docs.yml`.
  - Milestones: append `7. Release workflow, 8. Docs pipeline (DocFX), 9. Thorough docs`.
  - Add under "Dependencies come from NuGet only": `A NuGet.config adds the nuget.bepinex.dev feed because nuget.org only carries UnityEngine.Modules 2021.3.33.`

- [x] **Step 11: Verify**

Run: `dotnet build MQDFramework.sln -c Release`
Expected: `Build succeeded.` and `0 Error(s)`; restore pulls `UnityEngine.Modules 2018.4.0` from the bepinex feed.
Run: `dotnet test tests/MQDFramework.Tests -c Release`
Expected: exits 0 with "No test is available" or equivalent (no tests yet).
Run: `dotnet test tests/MQDFramework.Tests -c Release --no-restore --no-build`
Expected: same result, proving the build-then-test split used by CI works locally.
Run: `dotnet format MQDFramework.sln --verify-no-changes --severity warn`
Expected: exits 0 with no output about changes needed (fix and re-run if it reports any).

- [x] **Step 12: Tick milestone 1 in `PROGRESS.md`, append unticked milestones `7. Release workflow`, `8. Docs pipeline (DocFX)`, `9. Thorough docs`, commit**

```bash
git add -A
git commit -m "Scaffold solution, props, CI workflow and docs" -m "Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>"
```

---

### Task 2: Core logging abstraction and module base

**Files:**
- Create: `src/MQDFramework.Core/Logging/LogLevel.cs`, `ILog.cs`, `LogEntry.cs`
- Create: `src/MQDFramework.Core/Modding/IPatchContext.cs`, `IModule.cs`, `BaseModule.cs`
- Create: `tests/MQDFramework.Tests/Helpers/RecordingLog.cs`, `FakePatchContextFactory.cs`
- Test: `tests/MQDFramework.Tests/Modding/BaseModuleTests.cs`

**Interfaces:**
- Consumes: nothing
- Produces (namespace `MQDFramework.Logging`):
  - `enum LogLevel { Debug = 0, Info = 1, Warning = 2, Error = 3 }`
  - `interface ILog { void Log(LogLevel level, string message); }`
  - `static class LogExtensions { void Debug(this ILog log, string m); void Info(...); void Warn(...); void Error(...) }` — all null-safe on `log`
  - `sealed class NullLog : ILog { static readonly NullLog Instance }`
  - `sealed class LogEntry { DateTime TimeUtc; LogLevel Level; string Source; string Message; LogEntry(LogLevel level, string source, string message) }` (sets `TimeUtc = DateTime.UtcNow`)
- Produces (namespace `MQDFramework.Modding`):
  - `interface IPatchContext { string Id { get; } }`; `interface IPatchContextFactory { IPatchContext Create(string id); }`
  - `interface IModule { string ModuleName { get; } bool IsLoaded { get; } void Load(IPatchContext ctx); void Unload(IPatchContext ctx); }`
  - `abstract class BaseModule : IModule` with `protected BaseModule(ILog log = null)`, `abstract string ModuleName`, `bool IsLoaded { get; private set; }`, `virtual Load`, `virtual Unload`, `protected abstract void OnLoad(IPatchContext ctx)`, `protected abstract void OnUnload(IPatchContext ctx)`
- Produces (tests): `RecordingLog : ILog` with `List<(LogLevel Level, string Message)> Entries` and `bool Has(LogLevel level)`; `FakePatchContextFactory : IPatchContextFactory` with `int CreateCount` and `List<string> Ids`.

**Security flag:** `none`

**Does NOT cover:** thread safety of module loading (main-thread only by design).

- [x] **Step 1: Write failing tests** in `BaseModuleTests` using a `TestModule : BaseModule` that counts `OnLoad`/`OnUnload` calls and can be told to throw:
  - `Load_sets_IsLoaded_and_calls_OnLoad_once`
  - `Load_twice_logs_Warning_and_does_not_call_OnLoad_again`
  - `Load_when_OnLoad_throws_leaves_IsLoaded_false_logs_Error_and_rethrows` (`Assert.Throws<InvalidOperationException>`; `Has(Error)`; `IsLoaded == false`)
  - `Unload_when_not_loaded_logs_Warning_and_skips_OnUnload`
  - `Unload_when_OnUnload_throws_sets_IsLoaded_false_logs_Error_and_rethrows`

- [x] **Step 2: Run** `dotnet test tests/MQDFramework.Tests -c Release` — Expected: build FAIL (types missing).

- [x] **Step 3: Implement** the types above. Behaviour carried over from the reference: `Unload` sets `IsLoaded = false` *before* calling `OnUnload`, so a throwing unload still leaves the module marked unloaded; `Load` sets `IsLoaded = true` only after `OnLoad` returns. Messages include `ModuleName`.

- [x] **Step 4: Run** `dotnet test tests/MQDFramework.Tests -c Release` — Expected: 5 passed.

- [x] **Step 5: Commit** `Add Core logging abstraction and BaseModule`

---

### Task 3: ModuleManager and ModManager

**Files:**
- Create: `src/MQDFramework.Core/Modding/ModuleManager.cs`, `ModManager.cs`
- Test: `tests/MQDFramework.Tests/Modding/ModuleManagerTests.cs`, `ModManagerTests.cs`

**Interfaces:**
- Consumes: `IModule`, `BaseModule`, `IPatchContext`, `IPatchContextFactory`, `ILog`, `LogLevel`, `RecordingLog`, `FakePatchContextFactory` (Task 2)
- Produces (namespace `MQDFramework.Modding`):
  - `class ModuleManager { ModuleManager(string modId, IPatchContextFactory factory, ILog log); void RegisterModule(IModule m); bool LoadModule(string name); bool UnloadModule(string name); bool IsModuleLoaded(string name); IEnumerable<string> GetAllModuleNames(); IEnumerable<string> GetLoadedModuleNames(); void UnloadAll(); void Clear(); }`
  - `class ModEntry { string ModName; string ModGuid; ModuleManager Modules; }`
  - `class ModManager { ModManager(IPatchContextFactory factory, ILog log); ModuleManager RegisterMod(string modName, string modGuid); bool UnregisterMod(string modName); bool TryGetModuleManager(string modName, out ModuleManager m); bool IsModuleLoaded(string moduleName); IEnumerable<ModEntry> GetAllMods(); void Clear(); }`

**Security flag:** `none`

**Does NOT cover:** `LoadModule` returns `false` (no exception) for unknown or already-loaded modules, but **propagates** an exception thrown by the module's own `Load` (the overlay in Task 8 is responsible for catching it). `Clear()` drops registrations without unloading — callers wanting unload use `UnloadAll()` first.

- [x] **Step 1: Write failing tests.** `ModuleManagerTests`:
  - `RegisterModule_duplicate_name_logs_Warning_and_keeps_first`
  - `LoadModule_unknown_returns_false_and_logs_Error`
  - `LoadModule_already_loaded_returns_false_and_logs_Warning`
  - `LoadModule_creates_context_with_id_modId_dot_moduleName_and_reuses_it_after_unload_and_reload` (`factory.Ids == ["mod.A"]`, `CreateCount == 1` after load/unload/load)
  - `LoadModule_propagates_module_exception_and_IsModuleLoaded_stays_false`
  - `UnloadModule_not_loaded_returns_false`
  - `GetLoadedModuleNames_returns_only_loaded`
  - `UnloadAll_unloads_every_loaded_module_even_when_one_throws` (A throws on unload, B still ends `IsLoaded == false`, an Error is logged, no exception escapes)

  `ModManagerTests`:
  - `RegisterMod_duplicate_name_returns_same_ModuleManager_and_logs_Warning`
  - `UnregisterMod_unloads_loaded_modules_and_removes_entry` (returns true; second call returns false)
  - `RegisterMod_after_UnregisterMod_returns_a_fresh_ModuleManager_with_no_modules` (Review Focus 2)
  - `IsModuleLoaded_searches_all_registered_mods`
  - `TryGetModuleManager_unknown_returns_false`

- [x] **Step 2: Run** `dotnet test tests/MQDFramework.Tests -c Release` — Expected: FAIL (build error, types missing).

- [x] **Step 3: Implement** both classes. `ModuleManager` keeps `Dictionary<string, IModule>` plus a per-module cached `IPatchContext` created lazily via the factory with id `$"{modId}.{moduleName}"`. `UnloadAll` iterates a copy of loaded names and wraps each unload in try/catch → `log.Error`. `ModManager.UnregisterMod` calls `UnloadAll()` on the entry's manager (exceptions already contained) then removes the entry. `ModuleManager`'s `modId` is the mod's `modGuid`.

- [x] **Step 4: Run** `dotnet test tests/MQDFramework.Tests -c Release` — Expected: all pass.

- [x] **Step 5: Commit** `Add ModuleManager and ModManager`

---

### Task 4: UI registry and framework settings

**Files:**
- Create: `src/MQDFramework.Core/UI/ModUIEntry.cs`, `ModUIRegistry.cs`, `src/MQDFramework.Core/Config/FrameworkSettings.cs`
- Test: `tests/MQDFramework.Tests/UI/ModUIRegistryTests.cs`, `tests/MQDFramework.Tests/Config/FrameworkSettingsTests.cs`

**Interfaces:**
- Consumes: `LogLevel` (Task 2)
- Produces:
  - `class ModUIEntry { string ModName; string Description; Action Draw; bool IsExpanded; int Priority = 100; bool IsEnabled = true; }` (namespace `MQDFramework.UI`)
  - `class ModUIRegistry { void RegisterMod(string modName, string description, Action draw, int priority = 100); bool UnregisterMod(string modName); IReadOnlyList<ModUIEntry> GetAllMods(); bool TryGetMod(string modName, out ModUIEntry entry); void Clear(); }` — `GetAllMods` sorted by `Priority` ascending, ties by `ModName` ordinal.
  - `class FrameworkSettings` (namespace `MQDFramework.Config`): `string ToggleKey = "F6"; float WindowX = 20; float WindowY = 20; float WindowWidth = 500; float MaxWindowHeight = 800; int LogBufferSize = 1000; LogLevel MinLogLevel = LogLevel.Info; bool EnableSelfTest = false; void Normalize()`

**Security flag:** `none`

**Does NOT cover:** `Normalize` clamps numbers only; it does not validate `ToggleKey` (the Unity layer does that in Task 7).

- [x] **Step 1: Write failing tests.** `ModUIRegistryTests`:
  - `GetAllMods_sorts_by_priority_then_name`
  - `RegisterMod_again_preserves_IsExpanded_and_IsEnabled_and_updates_description_draw_priority_and_resorts`
  - `UnregisterMod_removes_entry_and_returns_false_for_unknown`
  - `TryGetMod_returns_registered_entry`

  `FrameworkSettingsTests`:
  - `Defaults_match_spec` (`"F6"`, 20, 20, 500, 800, 1000, `Info`, `false`)
  - `Normalize_clamps_LogBufferSize_to_1_and_100000`
  - `Normalize_clamps_WindowWidth_and_MaxWindowHeight_to_at_least_200`

- [x] **Step 2: Run** `dotnet test tests/MQDFramework.Tests -c Release` — Expected: FAIL (build error).

- [x] **Step 3: Implement** with a cached sorted list invalidated on every mutation.

- [x] **Step 4: Run** `dotnet test tests/MQDFramework.Tests -c Release` — Expected: all pass.

- [x] **Step 5: Commit** `Add ModUIRegistry and FrameworkSettings`

---

### Task 5: LogRingBuffer, ErrorRateLimiter, PatchReport

**Files:**
- Create: `src/MQDFramework.Core/Logging/LogRingBuffer.cs`, `src/MQDFramework.Core/Diagnostics/ErrorRateLimiter.cs`, `PatchReport.cs`
- Test: `tests/MQDFramework.Tests/Logging/LogRingBufferTests.cs`, `tests/MQDFramework.Tests/Diagnostics/ErrorRateLimiterTests.cs`, `PatchReportTests.cs`

**Interfaces:**
- Consumes: `LogEntry`, `LogLevel` (Task 2)
- Produces:
  - `class LogRingBuffer { LogRingBuffer(int capacity); int Capacity; int Count; long TotalAdded; void Add(LogEntry e); IReadOnlyList<LogEntry> Snapshot(LogLevel minLevel = LogLevel.Debug); void Clear(); }` — thread-safe, snapshot oldest-first.
  - `class ErrorRateLimiter { ErrorRateLimiter(TimeSpan interval, Func<DateTime> clock = null); bool ShouldLog(string key); }` (`clock` defaults to `DateTime.UtcNow`)
  - `class PatchResult { string Name; bool Applied; string Error; PatchResult(string name, bool applied, string error = null) }`; `class PatchReport { IReadOnlyList<PatchResult> Results; int AppliedCount; int FailedCount; void Add(PatchResult r); }` (namespace `MQDFramework.Diagnostics`)

**Security flag:** `none`

**Does NOT cover:** `ErrorRateLimiter` limits per key only; it keeps no history beyond the last-logged time, and does not evict keys (bounded by the number of registered mods).

- [x] **Step 1: Write failing tests.** `LogRingBufferTests`:
  - `Overflow_keeps_last_N_entries_oldest_first`
  - `Capacity_zero_or_negative_is_clamped_to_1`
  - `Snapshot_filters_by_minimum_level`
  - `Clear_empties_buffer_but_TotalAdded_is_kept`
  - `TotalAdded_counts_overwritten_entries`
  - `Concurrent_adds_from_8_threads_x_1000_are_safe` (no exception, `Count == Capacity`, `TotalAdded == 8000`; Review Focus 1)

  `ErrorRateLimiterTests` (fake clock):
  - `First_call_for_key_returns_true`
  - `Second_call_within_interval_returns_false`
  - `Call_after_interval_returns_true_again`
  - `Keys_are_independent`

  `PatchReportTests`: `Counts_applied_and_failed_results`.

- [x] **Step 2: Run** `dotnet test tests/MQDFramework.Tests -c Release` — Expected: FAIL (build error).

- [x] **Step 3: Implement.** `LogRingBuffer`: circular array guarded by a private lock object; `Snapshot` copies under the lock.

- [x] **Step 4: Run** `dotnet test tests/MQDFramework.Tests -c Release` — Expected: all pass.

- [x] **Step 5: Commit** `Add LogRingBuffer, ErrorRateLimiter and PatchReport`

---

### Task 6: ReflectionDumper and SceneNodeFormatter

**Files:**
- Create: `src/MQDFramework.Core/Diagnostics/ReflectionDumper.cs`, `SceneNode.cs`, `SceneNodeFormatter.cs`
- Test: `tests/MQDFramework.Tests/Diagnostics/ReflectionDumperTests.cs`, `SceneNodeFormatterTests.cs`
- Modify: `PROGRESS.md`

**Interfaces:**
- Consumes: nothing
- Produces (namespace `MQDFramework.Diagnostics`):
  - `class ReflectionDumpOptions { int MaxDepth = 2; int MaxValueLength = 200; int MaxCollectionItems = 20; bool IncludeNonPublic = true; }`
  - `static class ReflectionDumper { static string Dump(object target, ReflectionDumpOptions options = null); }`
  - `class SceneNode { string Name; bool Active = true; List<string> Components = new List<string>(); List<SceneNode> Children = new List<SceneNode>(); }`
  - `class SceneFormatOptions { int MaxDepth = 8; int MaxNodes = 20000; }`
  - `static class SceneNodeFormatter { static string ToText(IEnumerable<SceneNode> roots, SceneFormatOptions o = null); static string ToJson(IEnumerable<SceneNode> roots, SceneFormatOptions o = null); }`

**Security flag:** `none`

**Does NOT cover:** `ReflectionDumper` reads instance fields/properties only (no static members, no indexers); it invokes only property getters and, for `IEnumerable` values, enumerates them (bounded by `MaxCollectionItems` and a 10000-line cap; hard depth cap 64). `SceneNodeFormatter` clamps `MaxDepth` to 256 internally (pinned text indentation is quadratic in depth).

- [x] **Step 1: Write failing tests.** `ReflectionDumperTests` (output pinned: first line `{TypeName}`, then one line per member `{indent}{Name} = {value}` with 2-space indent per depth; nested objects print `{Name} = {TypeName}` followed by their members one level deeper; `null` prints `null`):
  - `Dumps_public_and_private_fields_and_properties` (`Contains("Count = 3")`, `Contains("_secret = hidden")`)
  - `IncludeNonPublic_false_omits_private_members`
  - `Throwing_getter_prints_throws_marker_and_continues` (`Contains("Bad = <throws InvalidOperationException>")` and a later member still printed)
  - `Self_reference_prints_cycle_marker_and_terminates` (`Contains("<cycle>")`)
  - `Nesting_beyond_MaxDepth_prints_type_name_only`
  - `String_longer_than_MaxValueLength_is_truncated_with_ellipsis` (value ends `...`)
  - `Collection_shows_first_MaxCollectionItems_then_more_marker` (`Contains("(5 more)")` for 25 items, limit 20)
  - `Null_target_returns_null_text`

  `SceneNodeFormatterTests` (text line: `{2*depth spaces}{Name}[ " [inactive]"][ " (A, B)"]`; JSON compact: `{"truncated":0,"roots":[{"name":"A","active":true,"components":["Transform"],"children":[]}]}`):
  - `ToText_indents_children_marks_inactive_and_lists_components`
  - `ToText_omits_nodes_deeper_than_MaxDepth_and_appends_truncated_footer` (`(truncated: N nodes omitted)`)
  - `ToText_stops_at_MaxNodes_and_reports_omitted_count`
  - `ToJson_exact_output_for_two_node_tree`
  - `ToJson_escapes_quotes_backslashes_newlines_and_control_characters_in_names`
  - `ToJson_reports_truncated_count`

- [x] **Step 2: Run** `dotnet test tests/MQDFramework.Tests -c Release` — Expected: FAIL (build error).

- [x] **Step 3: Implement.** `ReflectionDumper`: track visited reference types in a `HashSet<object>` with a reference-equality comparer for cycle detection; catch `TargetInvocationException` from getters and print the inner exception's type name. `SceneNodeFormatter`: iterative or recursive traversal counting visited nodes; an omitted subtree counts all its nodes. JSON is hand-written (no external serializer) with a small escape helper (`\"`, `\\`, `\n`, `\r`, `\t`, other control chars as `\uXXXX`).

- [x] **Step 4: Run** `dotnet test tests/MQDFramework.Tests -c Release` — Expected: all pass.

- [x] **Step 5: Tick milestone 2 in `PROGRESS.md`, commit** `Add ReflectionDumper and SceneNodeFormatter; Core complete`

---

### Task 7: Plugin skeleton, config binding, log capture

**Files:**
- Create: `src/MQDFramework/FrameworkPlugin.cs`, `Patching/HarmonyPatchContext.cs`, `Patching/HarmonyModule.cs`, `Logging/BepInExLogAdapter.cs`, `Logging/LogCapture.cs`, `Config/ConfigBinder.cs`
- Create: `docs/manual-test.md`

**Interfaces:**
- Consumes: `FrameworkSettings`, `LogLevel`, `ILog`, `LogEntry`, `LogRingBuffer`, `IPatchContext`, `IPatchContextFactory`, `BaseModule`, `ModManager`, `ModUIRegistry` (Tasks 2–5)
- Produces (namespace `MQDFramework`):
  - `[BepInPlugin("com.mqdframework.core", "MQDFramework", "0.1.0")] class FrameworkPlugin : BaseUnityPlugin` with statics `FrameworkPlugin Instance`, `ManualLogSource Log`, `ModManager Mods`, `ModUIRegistry UIRegistry`, `FrameworkSettings Settings`, `LogRingBuffer LogBuffer`, `KeyCode ToggleKey`.
  - `class HarmonyPatchContext : IPatchContext { string Id; Harmony Harmony; }`, `class HarmonyPatchContextFactory : IPatchContextFactory` (creates `new Harmony(id)`).
  - `abstract class HarmonyModule : BaseModule { protected abstract void ApplyPatches(Harmony harmony); protected virtual void RemovePatches(Harmony harmony) /* default: harmony.UnpatchSelf() */ }` (`OnLoad`/`OnUnload` cast the context to `HarmonyPatchContext`).
  - `class BepInExLogAdapter : ILog` (wraps a `ManualLogSource`); `class LogCapture : ILogListener` (adds every `LogEventArgs` to the `LogRingBuffer`, mapping BepInEx `LogLevel` flags to Core `LogLevel`, `Source` = `eventArgs.Source.SourceName`).
  - `static class ConfigBinder { static FrameworkSettings Bind(ConfigFile file); }` — binds each `FrameworkSettings` field as a config entry in section `Overlay`/`Logging`/`Debug`, then calls `Normalize()`.

**Security flag:** `none`

**Does NOT cover:** an invalid `ToggleKey` string (not a `KeyCode` name) falls back to `F6` with a Warning log; it does not prompt. Log events from threads other than main are accepted (buffer is thread-safe) but not reordered.

- [x] **Step 1: Implement** the types above. `Awake` order: set statics → `ConfigBinder.Bind(Config)` → parse `ToggleKey` with `Enum.TryParse<KeyCode>` (fallback `F6`) → create `LogRingBuffer(Settings.LogBufferSize)` and register `LogCapture` via `BepInEx.Logging.Logger.Listeners.Add` → create `ModManager(new HarmonyPatchContextFactory(), new BepInExLogAdapter(Logger))` → `UIRegistry = new ModUIRegistry()` → `Log.LogInfo("MQDFramework 0.1.0 loaded")`. The whole `Awake` body is wrapped in try/catch → `Logger.LogError`. `OnDestroy` removes the listener.

- [x] **Step 2: Write `docs/manual-test.md`** (content step) with a "Setup" section: how to set `DeployDir`, that the test bed needs `doorstop_config.ini.stop` renamed to `doorstop_config.ini` to enable BepInEx (ask the user first), where `BepInEx/LogOutput.log` is, and that the old framework uses F5. Add a checklist item **M1**: "Launch game; `LogOutput.log` contains `MQDFramework 0.1.0 loaded` and no `[Error` lines from `MQDFramework`."

- [x] **Step 3: Verify build**

Run: `dotnet build MQDFramework.sln -c Release`
Expected: `0 Error(s)`.

- [ ] **Step 4: Manual M1 (PENDING — controller/user, in-game)** (with the user's go-ahead): **Implementers skip this step:** the controller runs it with the user; until then record the item as `NOT RUN` in `docs/manual-test.md`. Never touch the game folder. Set `DeployDir`, rebuild, launch the test bed, confirm M1. Record the result under M1 in `docs/manual-test.md`.

- [x] **Step 5: Commit** `Add BepInEx plugin skeleton, config binding and log capture`

---

### Task 8: IMGUI overlay, components, log panel

**Files:**
- Create: `src/MQDFramework/UI/OverlayWindow.cs`, `UIComponents.cs`, `StyleManager.cs`, `LogPanel.cs`
- Modify: `src/MQDFramework/FrameworkPlugin.cs`, `docs/manual-test.md`, `PROGRESS.md`

**Interfaces:**
- Consumes: `FrameworkPlugin.UIRegistry/Settings/LogBuffer/ToggleKey/Log`, `ModUIEntry`, `ErrorRateLimiter`, `LogEntry`, `LogLevel` (Tasks 2–7)
- Produces (namespace `MQDFramework.UI`):
  - `class OverlayWindow : MonoBehaviour { void Toggle(); bool IsVisible { get; } }`
  - `static class UIComponents { bool Button(string label, float width = 0, Color? color = null); bool Toggle(string label, bool value); float Slider(string label, float value, float min, float max); void Label(string text, Color? color = null); void Section(string title, Action body); void Space(float height = 8); }`
  - `static class StyleManager { Color Gold, Green, Red, Grey; }`
  - `static class LogPanel { void Draw(); }`

**Security flag:** `none`

**Does NOT cover:** the overlay does not block game input while visible (not in spec); the window position is saved to config only when the overlay is closed, not on every drag.

- [x] **Step 1: Implement `OverlayWindow`.** Created in `FrameworkPlugin.Awake` as a `DontDestroyOnLoad` GameObject named `MQDFrameworkOverlay`. `Update` (try/catch) toggles on `Input.GetKeyDown(FrameworkPlugin.ToggleKey)`. If `FrameworkPlugin.Settings`, `UIRegistry` or `LogBuffer` is null (Awake failed partway), `Update` and `OnGUI` return immediately. `OnGUI` (try/catch) takes the `GetAllMods()` list once per call and iterates that snapshot; it draws one draggable window (`GUILayout.Window`, id `0x4D5144`) with: one expandable section per `UIRegistry.GetAllMods()` entry (header toggles `IsExpanded`; draws only when expanded and `IsEnabled`), then a built-in "Log" section (`LogPanel.Draw`). Width = `Settings.WindowWidth`; the content is wrapped in a scroll view only when its measured height exceeds `Settings.MaxWindowHeight`. On close, write window position back to the config entries.

- [x] **Step 2: Safe drawing.** Each entry's `Draw` runs in try/catch; on exception, show a red `UIComponents.Label("<ModName> UI error: <message>")` row instead, and log via `FrameworkPlugin.Log.LogError` only when a per-mod `ErrorRateLimiter(TimeSpan.FromSeconds(1))` allows it. Unbalanced IMGUI layout groups after an exception are closed by the overlay (`GUILayout.EndVertical`/`EndScrollView` in a finally block of the section drawer).

- [x] **Step 3: Implement `LogPanel`.** Level filter buttons (Debug/Info/Warning/Error, default from `Settings.MinLogLevel`), Clear button (`LogBuffer.Clear()`), auto-scroll toggle (scroll to bottom when `LogBuffer.TotalAdded` changed), lines coloured by level, formatted `[HH:mm:ss] [Source] message`. Show only the last 200 matching lines in the panel for IMGUI performance.

- [x] **Step 4: Self-test entry.** When `Settings.EnableSelfTest` is true, `FrameworkPlugin` registers a UI entry "MQDFramework Self-Test" with a button, a toggle, a slider, and a second entry "Self-Test (throws)" whose draw callback always throws `InvalidOperationException`.

- [x] **Step 5: Add manual checklist items to `docs/manual-test.md`:**
  - **M2** F6 toggles the overlay; window is draggable; closing and reopening in a later session restores position.
  - **M3** With `EnableSelfTest = true`: self-test widgets work; "Self-Test (throws)" shows a red error row, the rest of the window keeps working, and `LogOutput.log` has about one error per second for it, not one per frame.
  - **M4** Log panel shows MQDFramework startup lines; level filter hides lower levels; Clear empties it; the panel keeps working after the game logs 2000+ lines (buffer capped at 1000).
  - **M5** With many registered entries the window scrolls at 800 px height instead of growing off-screen.

- [ ] **Step 6: Build (done) + manual M2–M5, M3b (PENDING — controller/user, in-game)** — `dotnet build MQDFramework.sln -c Release` — Expected `0 Error(s)`. **Manual M2–M5** on the test bed (with the user's go-ahead); record results. **Implementers skip this step:** the controller runs it with the user; until then record the item as `NOT RUN` in `docs/manual-test.md`. Never touch the game folder.

- [x] **Step 7: Tick milestone 3 in `PROGRESS.md`, commit** `Add IMGUI overlay, UI components and log panel`

---

### Task 9: ReloadableMod and hot-reload verification

**Files:**
- Create: `src/MQDFramework/Reload/ReloadableMod.cs`, `samples/SampleMod/SampleMod.csproj`, `samples/SampleMod/SampleModPlugin.cs`
- Modify: `MQDFramework.sln`, `docs/manual-test.md`, `PROGRESS.md`

**Interfaces:**
- Consumes: `ModManager.RegisterMod/UnregisterMod`, `ModuleManager`, `ModUIRegistry.RegisterMod/UnregisterMod`, `FrameworkPlugin.Mods/UIRegistry` (Tasks 3, 4, 7)
- Produces (namespace `MQDFramework.Reload`):
  - `abstract class ReloadableMod : BaseUnityPlugin` with `protected ModuleManager Modules { get; }`, `protected Harmony Harmony { get; }` (created lazily from the plugin GUID), `protected void RegisterMod(string name, string description, Action drawUI, int priority = 100)` (registers with `FrameworkPlugin.Mods` using the plugin GUID and with `FrameworkPlugin.UIRegistry`), `protected GameObject CreateOwnedObject(string name)` (new GameObject tracked for destruction), `protected virtual void OnBeforeCleanup()`.
  - Cleanup (runs from a private `OnDestroy`, each step in its own try/catch, in this order): `OnBeforeCleanup()`, `Modules.UnloadAll()`, `Harmony.UnpatchSelf()`, destroy owned GameObjects, `Mods.UnregisterMod(name)`, `UIRegistry.UnregisterMod(name)`.

**Security flag:** `none`

**Does NOT cover:** reloading `MQDFramework.dll` or `MQDFramework.Core.dll` themselves (stay in `plugins/`, not hot-reloaded). Static fields held by a mod outside `ReloadableMod`'s tracking (e.g. its own statics or third-party event subscriptions) are not cleaned automatically.

- [x] **Step 1: Implement `ReloadableMod`** per the Interfaces block. If `RegisterMod` is called twice in one plugin, the second call warns and is ignored. Registry calls (which throw on an empty name or null draw) are wrapped in try/catch → log. If `FrameworkPlugin.Mods` or `UIRegistry` is null (framework Awake failed), log an Error and skip registration.

- [x] **Step 2: Write `samples/SampleMod`**: csproj targets `$(UnityTargetFramework)`, `ProjectReference` to `MQDFramework` and the same BepInEx/Harmony/Unity package references (`PrivateAssets="all"`, `ExcludeAssets="runtime"`), `[BepInDependency("com.mqdframework.core")]`, and `<NoWarn>$(NoWarn);1591</NoWarn>`. `SampleModPlugin : ReloadableMod` registers mod "Sample Mod" with a UI showing a label `Sample build 1` and a button that logs `Sample button clicked`; it also registers one `HarmonyModule` named "Sample Module" (applies no patches) and loads it. Task 14 includes this file in the docs. Add it to the solution.

- [x] **Step 3: Document in `docs/manual-test.md`** a "Hot-reload setup" section: download ScriptEngine from the BepInEx.Debug releases, put `ScriptEngine.dll` in `BepInEx/plugins`, put `SampleMod.dll` in `BepInEx/scripts` (not `plugins`), enable `ScriptEngine` auto-reload in its config. Add checklist items:
  - **M6** Edit the label to `Sample build 2`, rebuild (output copied to `BepInEx/scripts`), without restarting the game: the overlay shows `Sample build 2` and the log shows exactly one "Sample Module loaded" per reload.
  - **M7** Reload 5 times: the overlay still lists exactly one "Sample Mod" entry, and the "Sample Module" shows as unloaded then loaded (no duplicates, no stale entries).

- [ ] **Step 4: Build (done) + manual M6, M7 (PENDING — controller/user, in-game)** — `dotnet build MQDFramework.sln -c Release` — Expected `0 Error(s)`. **Manual M6, M7** (with the user's go-ahead to install ScriptEngine in the test bed); record results. **Implementers skip this step:** the controller runs it with the user; until then record the item as `NOT RUN` in `docs/manual-test.md`. Never touch the game folder.

- [x] **Step 5: Tick milestone 4 in `PROGRESS.md`, commit** `Add ReloadableMod, sample mod and hot-reload checks`

---

### Task 10: SafePatch, ObjectFinder, SceneDumper, Tools panel

**Files:**
- Create: `src/MQDFramework/Patching/SafePatch.cs`, `src/MQDFramework/Helpers/ObjectFinder.cs`, `SceneDumper.cs`, `src/MQDFramework/UI/ToolsPanel.cs`
- Modify: `src/MQDFramework/FrameworkPlugin.cs`, `docs/manual-test.md`, `PROGRESS.md`

**Interfaces:**
- Consumes: `PatchReport`, `PatchResult`, `ILog`, `SceneNode`, `SceneNodeFormatter`, `SceneFormatOptions`, `ReflectionDumper` (Tasks 5, 6), `ModUIRegistry`, `UIComponents`, `LogRingBuffer` (Tasks 4, 7, 8)
- Produces (namespace `MQDFramework.Helpers` / `MQDFramework.Patching`):
  - `static class SafePatch { static PatchReport Apply(Harmony harmony, IEnumerable<Type> patchTypes, ILog log); }`
  - `static class ObjectFinder { static List<T> FindByType<T>(bool includeInactive = true) where T : UnityEngine.Object; static List<GameObject> FindByName(string name, bool includeInactive = true); static GameObject FindByPath(string path, bool includeInactive = true); static string GetPath(GameObject go); }`
  - `static class SceneDumper { static List<SceneNode> BuildNodes(int maxDepth); static string Dump(SceneFormatOptions options, bool json); static string DumpToFile(SceneFormatOptions options, bool json); }` — files go to `<BepInEx root>/MQDFramework/dumps/scene-<yyyyMMdd-HHmmss>.<txt|json>`.

**Security flag:** `none`

**Does NOT cover:** `ObjectFinder` and `SceneDumper` see only scene objects (not prefab assets or other non-scene objects); `FindByPath` matches the slash-joined names exactly and returns the first match when names are duplicated. Dumps are run on demand, never automatically.

- [x] **Step 1: Implement `SafePatch.Apply`.** For each type, call `harmony.CreateClassProcessor(type).Patch()` inside try/catch; record a `PatchResult` (applied or the exception message), log each failure at Error and one summary line at Info (`Applied X/Y patches, Z failed`); never stop on a failure; return the report.

- [x] **Step 2: Implement `ObjectFinder`.** Enumerate `Resources.FindObjectsOfTypeAll<GameObject>()` (or `<T>()`), keeping only objects with `go.scene.IsValid()` (this excludes assets/prefabs and includes `DontDestroyOnLoad` and inactive objects) and skipping destroyed objects (`obj == null` using Unity's overloaded comparison). When `includeInactive` is false, filter by `activeInHierarchy`. `GetPath` joins ancestor names with `/`.

- [x] **Step 3: Implement `SceneDumper`.** `BuildNodes` creates `SceneNode`s from root GameObjects of every valid scene up to `maxDepth` (component names = `GetType().Name` of non-null components; skip null/missing components), then `Dump` formats via `SceneNodeFormatter`. `BuildNodes`/`Dump` pass the caller's depth through to `SceneNodeFormatter`, which clamps it to 256 (document this on the method). `DumpToFile` creates the directory and writes UTF-8, returning the full path; failures are caught, logged, and return `null`.

- [x] **Step 4: Implement `ToolsPanel`.** Registers a UI entry "MQDFramework Tools" (priority 900) with buttons: "Dump scene (text)", "Dump scene (JSON)" (each logs the written file path), and "Dump overlay settings" (logs `ReflectionDumper.Dump(FrameworkPlugin.Settings)`). Each button handler wraps its work in try/catch → log (`ReflectionDumper.Dump` can throw `TypeLoadException` on odd Mono types). Registered from `FrameworkPlugin.Awake`.

- [x] **Step 5: Add manual checklist items to `docs/manual-test.md`:**
  - **M8** "Dump scene (text)" writes a file under `BepInEx/MQDFramework/dumps`, containing inactive objects marked `[inactive]` and `DontDestroyOnLoad` objects (e.g. `MQDFrameworkOverlay`); the JSON file parses with any JSON validator.
  - **M9** In a scene with >20000 objects (or with MaxNodes lowered to 50 temporarily), the dump ends with `(truncated: N nodes omitted)` and the game does not freeze noticeably.
  - **M10** `SafePatch` check: in `SampleMod`, temporarily add a patch class targeting a non-existent method; the log shows one Error for it, an `Applied X/Y` summary, and the other patches still apply.

- [ ] **Step 6: Build** — `dotnet build MQDFramework.sln -c Release` — Expected `0 Error(s)`. **Manual M8–M10 (PENDING — controller/user, in-game)** (with the user's go-ahead); record results. **Implementers skip this step:** the controller runs it with the user; until then record the item as `NOT RUN` in `docs/manual-test.md`. Never touch the game folder.

- [x] **Step 7: Tick milestone 5 in `PROGRESS.md`, commit** `Add SafePatch, ObjectFinder, SceneDumper and Tools panel`

---

### Task 11: Game placeholder and first-day docs

**Files:**
- Create: `src/MQDFramework.Game/IGameBridge.cs`, `GameBridge.cs`, `README.md`, `docs/first-day-with-a-real-build.md`
- Modify: `README.md`, `PROGRESS.md`

**Interfaces:**
- Consumes: nothing
- Produces: `public interface IGameBridge { }` and `public sealed class GameBridge : IGameBridge { }` (namespace `MQDFramework.Game`) — deliberately no members.

**Security flag:** `none`

**Does NOT cover:** any game-specific API; the bridge's members are designed only after decompiling a real build.

- [x] **Step 1: Write the two source files** with an XML doc comment on each stating: "Intentionally empty. Members are designed after decompiling a real build of the target game."

- [x] **Step 2: Write `src/MQDFramework.Game/README.md`** (content step): what belongs here (wrappers around game classes, game-specific Harmony patches as `HarmonyModule`s), what does not (generic helpers → `MQDFramework`), the rule that game DLLs are referenced from the gitignored `lib/` folder only.

- [x] **Step 3: Write `docs/first-day-with-a-real-build.md`** (content step), a checklist: (1) check the game's Unity version (`globalgamemanagers`/`UnityPlayer.dll` file version) and that it is Mono (`Managed/Assembly-CSharp.dll` exists); (2) if not net472-compatible, change `UnityTargetFramework`/`UnityVersion` in `Directory.Build.props`; (3) install BepInEx 5 and confirm the shell loads (manual checks M1–M5 from `docs/manual-test.md`); (4) decompile `Assembly-CSharp.dll` (ILSpy) and check for obfuscation (unreadable names) and anti-cheat (EasyAntiCheat/BattlEye/Denuvo files); (5) commit to the game layer only if unobfuscated and no anti-cheat; (6) use `SceneDumper` and `ReflectionDumper` on the live game to map objects; (7) design `IGameBridge` members from what was found, never before.

- [x] **Step 4: Update the root `README.md`** with the real status (what is built, how to build/test/deploy, link to `docs/manual-test.md`).

- [x] **Step 5: Verify** — `dotnet build MQDFramework.sln -c Release` and `dotnet test tests/MQDFramework.Tests -c Release` — Expected `0 Error(s)` and all tests pass. Then run `dotnet format MQDFramework.sln --verify-no-changes --severity warn` — Expected exit 0 (run `dotnet format MQDFramework.sln --severity warn` to fix, then commit the fixes).

- [x] **Step 6: Tick milestone 6 in `PROGRESS.md`, commit** `Add Game placeholder and first-day docs`

---

### Task 12: Release workflow

**Files:**
- Create: `.github/workflows/release.yml`, `scripts/check-tag-version.sh`, `scripts/package.sh`, `CHANGELOG.md`, `.gitattributes`
- Modify: `CLAUDE.md`, `PROGRESS.md`

**Interfaces:**
- Consumes: `ci.yml` (`workflow_call`, artifact `build-output` with `src/**/bin/Release/**`) from Task 1; `[BepInPlugin("com.mqdframework.core", "MQDFramework", "0.1.0")]` in `src/MQDFramework/FrameworkPlugin.cs` from Task 7.
- Produces:
  - `scripts/check-tag-version.sh <tag>`: exits 0 if `<tag>` equals the version parsed from `FrameworkPlugin.cs` (`grep -oP '\[BepInPlugin\([^,]+, *[^,]+, *"\K[^"]+'`), otherwise prints `Tag (<tag>) does not match FrameworkPlugin version (<version>)` to stderr and exits 1.
  - `scripts/package.sh <version> <outdir>`: reads `src/MQDFramework/bin/Release/net472/{MQDFramework.dll,MQDFramework.Core.dll,MQDFramework.xml,MQDFramework.Core.xml}` and writes into `<outdir>`: `MQDFramework-<version>-BepInEx.zip` (layout `BepInEx/plugins/MQDFramework/` with both DLLs and `LICENSE`) plus the four loose files. Fails with a clear message if any input is missing. Zips with `python3 -m zipfile -c` (falling back to `python`) so it also runs on Windows Git Bash.
  - Release assets (as above) attached to a GitHub Release named after the tag.

**Security flag:** `none`

**Does NOT cover:** pre-release/`-beta` tag names (the trigger pattern `?*.?*.?*` matches them but the exact-equality version check requires the plugin version to carry the same suffix); publishing to Nexus/Thunderstore; signing.

- [ ] **Step 0: Write `.gitattributes`** (exact text): `* text=auto`, `*.sh text eol=lf`, `*.cs text eol=crlf`. This makes line endings deterministic for the `.editorconfig` `end_of_line = crlf` lint rule on any OS and keeps shell scripts LF (CRLF breaks `bash` on Linux and Git Bash). Run `git add --renormalize .` and commit any resulting changes; confirm `dotnet format MQDFramework.sln --verify-no-changes --severity warn` still exits 0.

- [ ] **Step 1: Write `scripts/check-tag-version.sh` and verify locally**

Run: `bash scripts/check-tag-version.sh 0.1.0` — Expected: exit 0.
Run: `bash scripts/check-tag-version.sh 9.9.9; echo $?` — Expected: the mismatch message and `1` (Review Focus 3).

- [ ] **Step 2: Write `scripts/package.sh` and verify locally**

Run: `dotnet build MQDFramework.sln -c Release` then `bash scripts/package.sh 0.1.0 dist` then `python -m zipfile -l dist/MQDFramework-0.1.0-BepInEx.zip`
Expected: the listing shows `BepInEx/plugins/MQDFramework/MQDFramework.dll`, `.../MQDFramework.Core.dll` and `.../LICENSE`; `dist/` also holds the four loose files. Add `dist/` to `.gitignore`.
Run: `bash scripts/package.sh 0.1.0 dist` after temporarily renaming `MQDFramework.Core.dll` — Expected: non-zero exit naming the missing file; restore it.

- [ ] **Step 3: Write `.github/workflows/release.yml`**: name `Release`; triggers `push` tags `'?*.?*.?*'` (no `v` prefix, as in the reference project) and `workflow_dispatch`; `permissions: contents: write`. Jobs:
  - `ci`: `uses: ./.github/workflows/ci.yml`.
  - `package` (`needs: ci`, `ubuntu-latest`): checkout; `actions/download-artifact@v4` (`build-output`, path `.`); step `version` that sets output `version` from the same grep as the script; if `startsWith(github.ref, 'refs/tags/')` run `bash scripts/check-tag-version.sh "${{ github.ref_name }}"`; run `bash scripts/package.sh "<version>" dist`; when **not** a tag, `actions/upload-artifact@v4` named `release-assets` with `dist/*`; when a tag, `ncipollo/release-action@v1` with `tag: ${{ github.ref_name }}`, `artifacts: "dist/*"`, `generateReleaseNotes: true`.

- [ ] **Step 4: Write `CHANGELOG.md`** (Keep a Changelog format): title, one-line format note, `## [Unreleased]` with `### Added` listing the shell features from the spec (module system, overlay and log panel, config, hot-reload support, helpers, docs site).

- [ ] **Step 5: Add a "Release" section to `CLAUDE.md`** (exact text): `To release: bump the version in [BepInPlugin] (src/MQDFramework/FrameworkPlugin.cs), move CHANGELOG.md Unreleased entries under the new version, commit, tag with exactly that version (no v prefix) and push the tag. release.yml refuses a tag that differs from the plugin version.`

- [ ] **Step 6: Tick milestone 7 in `PROGRESS.md`, commit** `Add release workflow and packaging scripts`

---

### Task 13: Docs pipeline (DocFX)

**Files:**
- Create: `docfx/docfx.json`, `docfx/toc.yml`, `docfx/index.md`, `docfx/README.md`, `.github/workflows/docs.yml`
- Modify: `.gitignore`, `CLAUDE.md`, `PROGRESS.md`

**Interfaces:**
- Consumes: XML doc comments on all public API in `src/` (enforced since Task 1); `MQDFramework.Modding.ModuleManager` as the build-check page (Task 3).
- Produces: `docfx build docfx/docfx.json` generating `docfx/api/*.yml` and a static site at `docfx/_site`; a `docs.yml` workflow that builds on every relevant push/PR and deploys to GitHub Pages from `main`.

**Security flag:** `none`

**Does NOT cover:** versioned docs per release (one site, from `main`); a custom domain; search beyond DocFX's built-in client-side search.

- [ ] **Step 1: Install and record the tool version**

Run: `dotnet tool update -g docfx` then `docfx --version`
Expected: a version number. Record it in `docfx/README.md` along with the local build command; CI pins the same version.

- [ ] **Step 2: Write `docfx/docfx.json`** (content step): `metadata` → `src` from `..\src` with `files: ["**/*.csproj"]`, `output: "api"`; `build` → `content` files `["articles/**/*.md","api/**/*.yml","api/index.md","index.md","toc.yml","articles/toc.yml"]`, `resource` `["images/**"]`, `output: "_site"`, `template: ["default","modern"]`, `globalMetadata` `_appName` and `_appTitle` = `MQDFramework`, `_enableSearch: true`. Specs and plans under `docs/` are not in the site.

- [ ] **Step 3: Write `docfx/toc.yml`** (entries `Articles` → `articles/`, `API Reference` → `api/`) and a landing page `docfx/index.md` (front matter `_layout: landing`, title, one-paragraph description, links to Getting started and API). Real article content comes in Task 14. Add `docfx/api/` and `docfx/_site/` to `.gitignore`.

- [ ] **Step 4: Build locally**

Run: `docfx build docfx/docfx.json --warningsAsErrors`
Expected: exit 0; `docfx/_site/index.html` and `docfx/_site/api/MQDFramework.Modding.ModuleManager.html` exist. If warnings appear (usually unresolved `<see cref>` or invalid XML in comments), fix the comments in `src/` and re-run.

- [ ] **Step 5: Prove the gate works.** Temporarily add `[broken](missing-page.md)` to `docfx/index.md`; run the same build — Expected: non-zero exit with an invalid-file-link warning. Remove the link and re-run to exit 0.

- [ ] **Step 6: Write `.github/workflows/docs.yml`** modelled on the reference project's proven workflow: name `Docs`; triggers `push` to `main`, `pull_request`, `workflow_dispatch`, all filtered to paths `docfx/**`, `src/**`, `samples/**`, `.github/workflows/docs.yml`; permissions `contents: read`, `pages: write`, `id-token: write`; `concurrency` group `pages`. Jobs on `ubuntu-latest`:
  - `build`: checkout, `actions/setup-dotnet@v4` (9.0.x), `sudo apt-get install -y mono-complete`, `dotnet tool install -g docfx --version <recorded version>`, `docfx build docfx/docfx.json --warningsAsErrors`, `touch docfx/_site/.nojekyll`; on pull requests `actions/upload-artifact@v4` (`docs-site`, `docfx/_site`) for preview; otherwise `actions/configure-pages@v5` and `actions/upload-pages-artifact@v3` (`docfx/_site`).
  - `deploy` (`needs: build`, `if: github.event_name != 'pull_request'`, environment `github-pages`): `actions/deploy-pages@v4`.

- [ ] **Step 7: Add to `CLAUDE.md`** (exact line): `- Docs: `docfx build docfx/docfx.json --warningsAsErrors` (needs `dotnet tool update -g docfx`); output in docfx/_site, gitignored. Public API needs XML doc comments.`

- [ ] **Step 8: Tick milestone 8 in `PROGRESS.md`, commit** `Add DocFX docs pipeline`

---

### Task 14: Thorough documentation

**Files:**
- Create: `docfx/articles/toc.yml`, `getting-started.md`, `concepts.md`, `writing-a-mod.md`, `modules.md`, `overlay-and-ui.md`, `configuration.md`, `hot-reload.md`, `debugging-helpers.md`, `testing.md`, `contributing.md`, `troubleshooting.md`
- Move: `docs/first-day-with-a-real-build.md` → `docfx/articles/first-day-with-a-real-build.md` (`git mv`)
- Create: `tests/MQDFramework.Tests/Docs/ConfigurationDocsTests.cs`
- Modify: `samples/SampleMod/SampleModPlugin.cs` (add `#region` markers), `docfx/index.md`, `docfx/toc.yml`, `README.md`, `PROGRESS.md`

**Interfaces:**
- Consumes: the finished public API (Tasks 2–10), `samples/SampleMod/SampleModPlugin.cs` (Task 9), `ConfigBinder` section/key names (Task 7), `FrameworkSettings` members and defaults (Task 4), `docfx build` gate (Task 13).
- Produces: a documentation site covering every feature; a unit test that keeps the configuration article's defaults honest.

**Security flag:** `none`

**Does NOT cover:** tutorials for game-specific modding (no game API exists yet); translated docs.

- [ ] **Step 1: Write failing test** `ConfigurationDocsTests` — locates the repo root by walking up from `AppContext.BaseDirectory` to the folder containing `MQDFramework.sln`, reads `docfx/articles/configuration.md`, and asserts:
  - `Every_FrameworkSettings_member_has_a_row` (each public field/property of `FrameworkSettings` appears as a table row starting `` | `Name` | ``)
  - `Documented_default_matches_FrameworkSettings_default` (the row's second cell is `` `<default>` `` using invariant formatting: `F6`, `20`, `500`, `800`, `1000`, `Info`, `false`)

- [ ] **Step 2: Run** `dotnet test tests/MQDFramework.Tests -c Release` — Expected: FAIL (file missing / rows missing).

- [ ] **Step 3: Add `#region` markers** to `SampleModPlugin.cs` (`register-mod`, `draw-ui`, `harmony-module`) so articles include real, compiled code with `[!code-csharp[](../../samples/SampleMod/SampleModPlugin.cs#register-mod)]`. Confirm `dotnet build MQDFramework.sln -c Release` still passes.

- [ ] **Step 4: Write the articles** (content step). Required content per article — every first mention of an API type uses `<xref:Full.Type.Name>`:
  - `getting-started.md`: prerequisites (Unity Mono game, BepInEx 5.4.x, .NET SDK); installing BepInEx; installing the framework from a release zip (both DLLs in `BepInEx/plugins/MQDFramework/`); building from source; `DeployDir` setup; confirming the load line `MQDFramework 0.1.0 loaded` in `LogOutput.log`; pressing F6.
  - `concepts.md`: the three projects and dependency direction, why Core is Unity-free, the data flow from the spec (steps 1–4), glossary (mod, module, patch context, overlay entry).
  - `writing-a-mod.md`: creating a plugin project (net472, package refs, `[BepInDependency("com.mqdframework.core")]`), a first mod end-to-end using the sample's `register-mod`/`draw-ui` regions, deploying, seeing it in the overlay.
  - `modules.md`: `IModule`/`BaseModule`/`HarmonyModule` lifecycle, load/unload semantics (what happens on a throwing `OnLoad`/`OnUnload`), `ModuleManager` vs `ModManager`, `IPatchContext`, the sample's `harmony-module` region.
  - `overlay-and-ui.md`: registry (`ModUIRegistry`, priority and ordering), every `UIComponents` widget with its signature, `StyleManager` colours, the log panel (levels, buffer size, clear, auto-scroll), error rows for throwing draw callbacks (and the once-per-second log limit), the self-test entries.
  - `configuration.md`: where the config file lives (`BepInEx/config/com.mqdframework.core.cfg`), then a table with columns `Key | Default | Section | Meaning` — one row per `FrameworkSettings` member with the key in backticks in column 1 and the default in backticks in column 2 (format pinned by the test) — and notes on clamping (`Normalize`) and the invalid-`ToggleKey` fallback.
  - `hot-reload.md`: ScriptEngine install, `scripts/` vs `plugins/`, `ReloadableMod` cleanup order, what is not cleaned automatically (statics, event subscriptions), a reload-safe checklist for mod authors.
  - `debugging-helpers.md`: `ObjectFinder`, `SceneDumper` (where files go, text vs JSON formats with a short real example each, truncation footer), `ReflectionDumper` (output format and options; it enumerates `IEnumerable` values instead of listing their members, hard caps 64 levels / 10000 lines), scene dumps clamp depth to 256, `SafePatch` (`PatchReport`, log lines).
  - `testing.md`: Core unit tests (how to run, what they cover), `docs/manual-test.md` checklist summary, how to write tests against `ILog`/`IPatchContextFactory` fakes.
  - `contributing.md`: build/test/lint/docs commands, code-style rules (`.editorconfig`, XML docs required), CI jobs explained (`lint`, `build`, `test` using `build-output`), release process (version bump, CHANGELOG, tag), enabling GitHub Pages once a remote exists.
  - `troubleshooting.md`: framework not loading (BepInEx disabled, `.stop` files, missing Core DLL), overlay key conflicts, log panel empty, hot-reload duplicates, `UnityEngine` version mismatch, and where logs are.
  - `first-day-with-a-real-build.md`: moved as-is, plus a front-matter title.
  - `toc.yml` lists the articles in the order above; add `Articles`/`API Reference` links to `docfx/index.md` and a docs link in `README.md`.

- [ ] **Step 5: Run** `dotnet test tests/MQDFramework.Tests -c Release` — Expected: all pass, including the two docs tests.

- [ ] **Step 6: Verify docs build and content accuracy**

Run: `docfx build docfx/docfx.json --warningsAsErrors` — Expected: exit 0 (no broken links, xrefs or code-include regions). Open `docfx/_site/index.html` and one article in the browser and confirm the sample code renders and API links resolve.
Then re-read `overlay-and-ui.md`, `hot-reload.md` and `debugging-helpers.md` against the actual signatures in `src/` and fix any mismatch.

- [ ] **Step 7: Run** `dotnet format MQDFramework.sln --verify-no-changes --severity warn` — Expected: exit 0.

- [ ] **Step 8: Tick milestone 9 in `PROGRESS.md`, commit** `Add thorough documentation`

---

## Self-Review

- **Spec coverage:** CI build/test/lint split (T1), release workflow (T12), DocFX pipeline (T13), thorough docs with config-defaults test (T14); modules/managers (T2–3), registries and config schema (T4), log buffer and rate limit (T5), dumpers (T6), plugin/config binding/log capture (T7), overlay and log panel (T8), hot-reload (T9), SafePatch/ObjectFinder/SceneDumper (T10), Game placeholder and docs (T11), scaffold/CI/deploy/license/CLAUDE.md (T1), manual checklist (T7–T10), non-goals respected (no remote, no wrappers). Spec items moved to Core (ReflectionDumper, scene formatting, buffer, limiter) are recorded as a spec amendment in T1.
- **Lint:** Task 1 adds `.editorconfig` and a CI `lint` job; Task 11's, 13's and 14's verify steps re-run `dotnet format --verify-no-changes`, and every later commit is expected to be lint-clean.
- **Plan decisions beyond the spec:** default max overlay height 800 (taken from the reference), `EnableSelfTest` config, "Tools" panel, `samples/SampleMod`, `NuGet.config` bepinex feed, HarmonyX 2.7.0 pin — all flagged above or in T1's spec amendment.
- **Type consistency:** every `Consumes` name appears in an earlier `Produces` (`ModUIEntry.Draw` is used by T8; `ModManager.UnregisterMod` from T3 is used by T9; `FrameworkSettings.EnableSelfTest` from T4 is used by T8).
