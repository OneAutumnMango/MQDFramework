# Content Helpers (Phase 3) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers-optimized:subagent-driven-development (recommended) or superpowers-optimized:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add `ContentRegistry` (Core) and `BundleLoader` (plugin), wired into `ReloadableMod` cleanup, with docs, a sample, manual check M13 and a 0.3.0 release candidate commit (nothing tagged or pushed).
**Architecture:** `ContentRegistry` is a Unity-free, unit-tested Core class that records which mod owns which content id; entries carry a per-build generation so a new build's entries survive the old build's late cleanup (the same hot-reload ordering problem `ModManager.RegisterOrReplace` solves). `BundleLoader` is a thin plugin-side wrapper over `AssetBundle` that tracks bundles per mod build and unloads them in `ReloadableMod` cleanup; a static table lets a new build take over a bundle an older build still holds. `ReloadableMod` exposes `RegisterContent` and `Bundles`.
**Tech Stack:** C# (LangVersion latest), Core targets netstandard2.0 + net472, plugin targets net472 with `UnityEngine.Modules` 2018.4 (no game files), xUnit, DocFX 2.78.4.
**Spec:** `docs/specs/2026-12-08-peakmodding-ideas-design.md` (Phase 3, "Docs and records", failure-mode table, Testing). Plan conflicts resolve against it.
**Assumptions:**
- Assumes the `UnityEngine.Modules` 2018.4 package contains `UnityEngine.AssetBundle` with `LoadFromFile`, `LoadFromStream`, `LoadAsset<T>`, `GetAllAssetNames` and `Unload(bool)`; it will NOT work if the build in Task 3 cannot resolve them (then stop and report; do not stub the type).
- Assumes `ReloadableMod` instances are used on the Unity main thread only (like `ModManager`); nothing here is thread-safe.
- Assumes Unity refuses to load a second bundle with the same files while the first is loaded (returns `null` and logs an error); that is why a new build must take over an old build's bundle. It will NOT hold if a game's Unity version behaves differently; manual check M13 is where that is observed.
- `BundleLoader` and the `ReloadableMod` wiring cannot be unit-tested (they need Unity); they are verified by compile, review and M13, and are recorded as unverified in a game until M13 runs.

## Global Constraints

- `src/MQDFramework.Core` must never reference Unity, BepInEx or Harmony; it builds for netstandard2.0 and net472.
- Every public type and member needs an XML doc comment (CS1591 and the CS157x family are errors in the plugin project; keep Core consistent).
- Never rename or remove existing public members.
- No game-specific code, names or DLLs in this repo.
- Lint: `dotnet format MQDFramework.sln --verify-no-changes --severity warn` must pass.
- Tests: `dotnet test tests/MQDFramework.Tests -c Release` (156 tests today); build: `dotnet build MQDFramework.sln -c Release` with 0 warnings and 0 errors.
- Docs: `docfx metadata docfx/docfx.json` then `docfx build docfx/docfx.json --warningsAsErrors`, then `bash scripts/check-docs-theme.sh docfx/_site` (OK). Build the solution first.
- Docs must not claim anything unverified in a game; `BundleLoader` and the content wiring are `NOT RUN` until M13 runs.
- Release tags are `X.Y.Z` with no `v` prefix. Never push, tag or run `dotnet nuget push` without the user's explicit approval. Work on branch `content-helpers`.
- Commit messages end with the line `Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>`; commit with explicit `git add` paths.

## Review Focus

- Hot-reload order: the new build registers content or loads a bundle BEFORE the old build's cleanup runs; the old cleanup must not remove the new build's content or unload its bundle. Tests: Task 1 generation tests; Task 3 takeover logic and M13.
- Bundle load failures (missing file, corrupt file, a bundle Unity already holds, wrong embedded resource name): return `null`, log a clear error, never throw, track nothing.
- Cleanup when a mod already unloaded one of its bundles itself (`bundle.Unload(...)`): `UnloadAll` must not throw.
- Content ids and owners that are `null`, empty, differ only by case, or are registered twice: no crash, case-sensitive ordinal identity, deterministic results.
- A failed reload (new build never registers) leaves no stale entries: `RemoveOwner` clears them.

## File Structure

- Create `src/MQDFramework.Core/Content/ContentRegistry.cs` (registry and `ContentRegistration` enum).
- Create `tests/MQDFramework.Tests/Content/ContentRegistryTests.cs`.
- Create `src/MQDFramework/Assets/BundleLoader.cs`.
- Modify `src/MQDFramework/FrameworkPlugin.cs` (static `Content`), `src/MQDFramework/Reload/ReloadableMod.cs` (`RegisterContent`, `Bundles`, two cleanup steps).
- Modify `samples/SampleMod/SampleModPlugin.cs` (optional bundle and content demo).
- Create `docfx/how-to/load-asset-bundles.md`, `docfx/how-to/use-the-content-registry.md`; modify `docfx/how-to/toc.yml`, `docfx/how-to/index.md`, `docfx/how-to/make-a-mod-reload-safe.md`, `docfx/how-to/run-manual-checks.md`, `docfx/reference/status-and-known-issues.md`, `docfx/reference/post-release-gaps.md`, `docfx/reference/repository-layout.md`, `CHANGELOG.md`, `src/MQDFramework/FrameworkPlugin.cs` (version), `PROGRESS.md`.

---

### Task 1: `ContentRegistry` in Core

**Files:**
- Create: `src/MQDFramework.Core/Content/ContentRegistry.cs`
- Test: `tests/MQDFramework.Tests/Content/ContentRegistryTests.cs`

**Interfaces:**
- Consumes: nothing.
- Produces (namespace `MQDFramework.Content`):
  - `public enum ContentRegistration { Registered, AlreadyRegistered, Replaced, OwnedByOther }`
  - `public sealed class ContentRegistry` with
    - `public int Count { get; }`
    - `public ContentRegistration Register(string contentId, string ownerGuid, int generation = 0)`
    - `public bool TryGetOwner(string contentId, out string ownerGuid)`
    - `public IReadOnlyList<string> GetContent(string ownerGuid)`
    - `public bool Unregister(string contentId, string ownerGuid, int generation = 0)`
    - `public int RemoveOwner(string ownerGuid)`
    - `public int RemoveGeneration(string ownerGuid, int generation)`
    - `public void Clear()`

**Security flag:** `none`

**Does NOT cover:** thread safety; a content kind or type system (an id is an opaque string; docs recommend a `kind:name` convention); persistence; events.

- [ ] **Step 1: Write the failing tests** in `ContentRegistryTests.cs` (xUnit, `Assert`, file-scoped to namespace `MQDFramework.Tests.Content`). Each test builds its own `new ContentRegistry()`:

```csharp
Register_free_id_returns_Registered_and_owner_is_found()
  // Register("sword","guid.a") == Registered; TryGetOwner("sword", out o) true, o == "guid.a"; Count == 1
Register_same_owner_same_generation_returns_AlreadyRegistered_and_changes_nothing()
  // Register("sword","guid.a",1) twice -> second AlreadyRegistered; Count == 1
Register_same_owner_newer_generation_returns_Replaced()
  // Register("sword","guid.a",1); Register("sword","guid.a",2) == Replaced; Count == 1
Old_generation_cleanup_does_not_remove_entry_taken_over_by_new_generation()
  // after the Replaced case: RemoveGeneration("guid.a",1) == 0 and Unregister("sword","guid.a",1) is false;
  // TryGetOwner true; RemoveGeneration("guid.a",2) == 1; Count == 0
Register_other_owner_returns_OwnedByOther_and_keeps_first_owner()
  // Register("sword","guid.a"); Register("sword","guid.b") == OwnedByOther; owner still "guid.a"
GetContent_lists_only_that_owners_ids_sorted_ordinal()
  // owner a: "zeta","Alpha","beta"; owner b: "gamma" -> a: ["Alpha","beta","zeta"]; b: ["gamma"]
GetContent_for_unknown_or_null_owner_returns_empty_list_not_null()
Unregister_requires_matching_owner_and_generation()
  // wrong owner false, wrong generation false, correct true then TryGetOwner false
RemoveOwner_removes_all_generations_of_that_owner_only_and_returns_count()
  // a has 2 ids (generations 1 and 2), b has 1 -> RemoveOwner("guid.a") == 2, Count == 1, b's id remains
Failed_reload_leaves_entries_removable_by_owner()
  // a registers ids at generation 1; no generation 2 ever registers; RemoveOwner("guid.a") clears them; Count == 0
Ids_and_owners_are_case_sensitive_ordinal()
  // "Sword" and "sword" are two entries; owner "Guid.A" is not "guid.a"
Register_throws_ArgumentException_for_null_or_empty_id_or_owner_and_lookups_do_not_throw()
  // Register(null/"" ...), Register("x", null/"") throw ArgumentException;
  // TryGetOwner(null/""), Unregister(null/"",...), RemoveOwner(null), RemoveGeneration(null,1) return false/0, never throw
Clear_removes_everything()
```

- [ ] **Step 2: Run to verify they fail**

Run: `dotnet test tests/MQDFramework.Tests -c Release --filter FullyQualifiedName~ContentRegistryTests`
Expected: FAIL to compile (`ContentRegistry` does not exist).

- [ ] **Step 3: Implement** `ContentRegistry` and `ContentRegistration` in `src/MQDFramework.Core/Content/ContentRegistry.cs`. Storage: a `Dictionary<string, (string Owner, int Generation)>`-style map with `StringComparer.Ordinal` (use a small private class if value tuples are unavailable on netstandard2.0). `Register`: free -> `Registered`; same owner and generation -> `AlreadyRegistered`; same owner, different generation -> update generation, `Replaced`; different owner -> `OwnedByOther`, no change. `GetContent` returns a new sorted (`string.CompareOrdinal`) list each call. XML docs on every public member, including the thread-safety note ("use from the main thread only", like `ModManager`).

- [ ] **Step 4: Run to verify they pass**

Run: `dotnet test tests/MQDFramework.Tests -c Release --filter FullyQualifiedName~ContentRegistryTests` then `dotnet build MQDFramework.sln -c Release`
Expected: all new tests PASS; solution builds with 0 warnings (Core compiles for both frameworks).

- [ ] **Step 5: Commit**

```bash
git add src/MQDFramework.Core/Content/ContentRegistry.cs tests/MQDFramework.Tests/Content/ContentRegistryTests.cs
git commit -m "Add ContentRegistry to Core"
```

---

### Task 2: Wire the registry into `FrameworkPlugin` and `ReloadableMod`

**Files:**
- Modify: `src/MQDFramework/FrameworkPlugin.cs`, `src/MQDFramework/Reload/ReloadableMod.cs`

**Interfaces:**
- Consumes: `MQDFramework.Content.ContentRegistry` (`Register`, `RemoveGeneration`, `ContentRegistration`) from Task 1.
- Produces:
  - `public static ContentRegistry FrameworkPlugin.Content { get; private set; }`
  - `protected bool ReloadableMod.RegisterContent(string contentId)`: true when this build now owns `contentId` (new or already its own); false when the id is owned by another mod, the arguments are invalid, or the framework registry is unavailable; every failure is logged, nothing throws.

**Security flag:** `none`

**Does NOT cover:** unregistering a single id from a mod (mods may call `FrameworkPlugin.Content.Unregister` themselves); an overlay panel listing content; `BundleLoader` (Task 3).

- [ ] **Step 1: Failing check.** There is no unit test (Unity types). Add a temporary compile reference: in a scratch edit of `SampleModPlugin.cs` call `RegisterContent("sample:thing")`; run `dotnet build MQDFramework.sln -c Release`. Expected: FAIL ("RegisterContent does not exist"). Revert the scratch edit (Task 4 adds the real call).
- [ ] **Step 2: Implement.** In `FrameworkPlugin.Awake`, next to the `Mods` and `UIRegistry` assignments, create `Content = new ContentRegistry()` and add the static property with an XML doc comment. In `ReloadableMod`, add `RegisterContent`: call `EnsureCleanupSentinel()`, call `FrameworkPlugin.Content.Register(contentId, PluginGuid, Generation)`; map `Registered`/`AlreadyRegistered`/`Replaced` to true (log info for `Replaced`: "took over content ... of an earlier build"), `OwnedByOther` to false with an error log naming the id; wrap in try/catch like `RegisterMod` (log, never throw), and a null `Content` logs "MQDFramework did not initialize". Add a cleanup step named `"removing content"` that calls `FrameworkPlugin.Content?.RemoveGeneration(PluginGuid, Generation)`, placed after `"destroying owned objects"` and before `"unregistering from the mod manager"`. Update the class XML remarks to list content among what cleanup removes.
- [ ] **Step 3: Verify**

Run: `dotnet build MQDFramework.sln -c Release` and `dotnet format MQDFramework.sln --verify-no-changes --severity warn`
Expected: 0 warnings, 0 errors; format clean.

- [ ] **Step 4: Commit**

```bash
git add src/MQDFramework/FrameworkPlugin.cs src/MQDFramework/Reload/ReloadableMod.cs
git commit -m "Wire ContentRegistry into FrameworkPlugin and ReloadableMod cleanup"
```

---

### Task 3: `BundleLoader` and `ReloadableMod.Bundles`

**Files:**
- Create: `src/MQDFramework/Assets/BundleLoader.cs`
- Modify: `src/MQDFramework/Reload/ReloadableMod.cs`

**Interfaces:**
- Consumes: `MQDFramework.Logging.ILog` (`Info`, `Warn`, `Error`), `BepInExLogAdapter(Logger)` (existing in the plugin project), `ReloadableMod` private `PluginGuid` and `Generation` (Task 2 file).
- Produces (namespace `MQDFramework.Assets`):
  - `public sealed class BundleLoader` with
    - `public BundleLoader(string ownerGuid, int generation, ILog log)`
    - `public int Count { get; }` (bundles this loader currently tracks)
    - `public AssetBundle LoadFromFile(string path)`
    - `public AssetBundle LoadFromStream(Stream stream)` (takes ownership of the stream; disposed when the bundle is unloaded or the load fails)
    - `public AssetBundle LoadEmbedded(Assembly assembly, string resourceName)`
    - `public T LoadAsset<T>(AssetBundle bundle, string assetName) where T : UnityEngine.Object`
    - `public int UnloadAll(bool unloadAllLoadedObjects = true)` (returns how many bundles were unloaded)
  - `protected BundleLoader ReloadableMod.Bundles { get; }` (created on first use, never null; `EnsureCleanupSentinel()` first, like `Modules`)

**Security flag:** `none` (loads files the mod author names; no untrusted input handling beyond logging).

**Does NOT cover:** async loading; downloading bundles; asset-bundle dependency manifests; caching or sharing a bundle across mods; scenes inside bundles; any bundle format or Unity-version check.

- [ ] **Step 1: Failing check.** Reference `Bundles` from a scratch edit in the sample; `dotnet build` fails ("BundleLoader does not exist"). Revert.
- [ ] **Step 2: Implement `BundleLoader`.** Behaviour (decisions, not code):
  - Every `Load*` method never throws: a null/empty path or resource name, a missing file, a missing embedded resource (the error lists the assembly's resource names), Unity returning `null` and any exception are logged with `ILog.Error` and return `null`; nothing is tracked and a passed-in stream is disposed.
  - Tracking: each loaded bundle is tracked with its source key (`file:<full path>` or `embedded:<assembly name>/<resource name>`) and its stream (if any). A `private static readonly Dictionary<string, Held>` in this class (lives in the framework assembly, survives reloads) maps `"{ownerGuid}|{sourceKey}"` to the loader and bundle holding it. Before loading a key held by another loader with the same `ownerGuid` and a different `generation` (an older build that has not been cleaned up yet), unload that older bundle first (`Unload(true)`, dispose its stream), log an info line that this build took over the bundle, then load. The older loader's later `UnloadAll` must skip entries that were taken over (compare the held loader reference).
  - `LoadFromStream` is for streams the caller already has; `LoadEmbedded` opens `assembly.GetManifestResourceStream(resourceName)`, and uses a `MemoryStream` copy only when the stream cannot seek.
  - `LoadAsset<T>`: null bundle or empty name -> error log, `null`; asset missing or wrong type -> `null` plus an error log naming the bundle and asset (and, for a missing name, up to 10 of `bundle.GetAllAssetNames()`).
  - `UnloadAll(bool)`: for each tracked bundle, skip Unity-destroyed (`== null`) bundles, call `Unload(unloadAllLoadedObjects)` and dispose its stream inside its own try/catch (a failure is logged and does not stop the rest), remove the static entry if it still points at this loader, clear the tracking list; return the count unloaded. Safe to call twice.
  - XML docs on every public member; remarks explain that loaded assets die with `Unload(true)` and that ownership of streams is taken.
  Then add `Bundles` to `ReloadableMod` (field `_bundles`, constructed with `new BundleLoader(PluginGuid, Generation, new BepInExLogAdapter(Logger))`) and a cleanup step `"unloading asset bundles"` calling `_bundles?.UnloadAll(true)`, placed after `"destroying owned objects"` (so owned objects that reference bundle assets are destroyed first) and before `"removing content"`. Update the class remarks to list bundles.
- [ ] **Step 3: Verify**

Run: `dotnet build MQDFramework.sln -c Release`, `dotnet test tests/MQDFramework.Tests -c Release --no-build`, `dotnet format MQDFramework.sln --verify-no-changes --severity warn`
Expected: 0 warnings, 0 errors; all tests pass (no new tests); format clean. If `AssetBundle` APIs cannot be resolved, stop and report (see Assumptions).

- [ ] **Step 4: Commit**

```bash
git add src/MQDFramework/Assets/BundleLoader.cs src/MQDFramework/Reload/ReloadableMod.cs
git commit -m "Add BundleLoader and ReloadableMod.Bundles with cleanup"
```

---

### Task 4: Sample mod demo

**Files:**
- Modify: `samples/SampleMod/SampleModPlugin.cs`

**Interfaces:**
- Consumes: `ReloadableMod.RegisterContent(string)`, `ReloadableMod.Bundles`, `BundleLoader.LoadFromFile`, `FrameworkPlugin.Content.TryGetOwner`.
- Produces: nothing.

**Security flag:** `none`

**Does NOT cover:** shipping a bundle (the repo contains none; the user supplies `SampleMod.bundle` for M13); the template (separate repo).

- [ ] **Step 1:** In `Awake`, after the existing registration: call `RegisterContent("sample:thing")` and log `Content 'sample:thing' owner: <owner>` (or `none`) using `FrameworkPlugin.Content.TryGetOwner`; compute the path `Path.Combine(Path.GetDirectoryName(Info.Location), "SampleMod.bundle")`; if the file exists call `Bundles.LoadFromFile(path)` and log `Sample bundle loaded: <n> assets` using `bundle.GetAllAssetNames().Length`, else log `No SampleMod.bundle next to the plugin; skipping the bundle demo`. Keep the file formatted and the existing `#region` markers intact.
- [ ] **Step 2: Verify**

Run: `dotnet build MQDFramework.sln -c Release` (the sample is part of the solution if it is today; if it is not, build `samples/SampleMod/SampleMod.csproj -c Release`) and `dotnet format MQDFramework.sln --verify-no-changes --severity warn`
Expected: 0 warnings, 0 errors, format clean.

- [ ] **Step 3: Commit**

```bash
git add samples/SampleMod/SampleModPlugin.cs
git commit -m "SampleMod: demonstrate content registration and an optional bundle"
```

---

### Task 5: Docs, manual check M13 and records

**Files:**
- Create: `docfx/how-to/load-asset-bundles.md`, `docfx/how-to/use-the-content-registry.md`
- Modify: `docfx/how-to/toc.yml`, `docfx/how-to/index.md`, `docfx/how-to/make-a-mod-reload-safe.md`, `docfx/how-to/run-manual-checks.md`, `docfx/reference/status-and-known-issues.md`, `docfx/reference/post-release-gaps.md`, `docfx/reference/repository-layout.md`, `CHANGELOG.md`

**Interfaces:** Consumes the public names from Tasks 1-3; produces nothing.

**Security flag:** `none`

**Does NOT cover:** the template repo's docs; Items/Stats/UI/network helpers (parked in the gaps ledger); claiming any in-game result.

- [ ] **Step 1 (content): the two how-tos**, written in the repo's Diataxis how-to style (front matter `title:`, a one-paragraph goal, numbered steps, a "Check" line, a short troubleshooting list; use `<xref:...>` links to the API types).
  - `load-asset-bundles.md`: when to use `Bundles` from a `ReloadableMod`; building a bundle in the Unity 2018.4 editor (an editor script calling `BuildPipeline.BuildAssetBundles` with `BuildTarget.StandaloneWindows64`; the editor version must match the game's Unity version); loading from a file next to the plugin (`Info.Location`), from an embedded resource (`LoadEmbedded(Assembly.GetExecutingAssembly(), "MyMod.Assets.my.bundle")` and the `EmbeddedResource` csproj item), loading an asset with `LoadAsset<GameObject>`; what cleanup does (bundles unloaded with `Unload(true)` after owned objects are destroyed, so do not keep references to loaded assets across reloads); the takeover behaviour; failures return `null` and are logged; a clear statement that this is unverified in a game until M13 is recorded.
  - `use-the-content-registry.md`: what the registry is for (who owns which content id), the `kind:name` id convention, `RegisterContent` from a `ReloadableMod`, reading with `FrameworkPlugin.Content.TryGetOwner` / `GetContent`, what the results of a duplicate registration mean (`OwnedByOther` logged and false; the same build registering twice is fine), cleanup removes the build's entries, and use outside `ReloadableMod` (calling `Register` with your own owner GUID and generation and `RemoveOwner` yourself). Core-only: the registry holds ids, not objects.
  - Add both to `how-to/toc.yml` after "Make a mod reload-safe" and to the "For mod makers" list in `how-to/index.md`; add one sentence each to `make-a-mod-reload-safe.md` (cleanup now also unloads bundles and removes content) and a row-level mention in `repository-layout.md` for the new folders `Content/` (Core) and `Assets/` (plugin).
- [ ] **Step 2 (content): M13 in `run-manual-checks.md`.** Change "M1 to M12 (and M3b)" to "M1 to M13 (and M3b)" everywhere in the page, add the table row `| M13 | A bundle loads, and it and its content entry are released on hot reload |`, and add the section `### M13: asset bundle and content registry`: prerequisites (a small bundle built in the game's Unity version, saved as `SampleMod.bundle` next to `SampleMod.dll`, containing at least one asset); steps: 1 start the game, expect `Sample bundle loaded: <n> assets` and `Content 'sample:thing' owner: <the plugin GUID>` once each; 2 reload (rebuild SampleMod) and expect exactly one new `Sample bundle loaded` line and no Unity error about a bundle already being loaded, noting which reload order happened (the `took over the bundle` line appears only if the new build was added first); 3 repeat the reload five times, the log shows no error and the content owner line is unchanged; 4 remove `SampleMod.bundle` and reload: expect the `No SampleMod.bundle` line and, in Unity's log, no leaked-bundle error. Record `PASS`/`FAIL`/`NOT RUN`.
- [ ] **Step 3 (content): records.** `status-and-known-issues.md`: add M13 to the checks table as `NOT RUN` with the reason (needs a bundle built in the game's Unity version) and a "Known issues" bullet: `BundleLoader`, the content wiring in `ReloadableMod` cleanup and the bundle takeover are compile-verified and reviewed but have no in-game result until M13 runs (severity medium). `post-release-gaps.md`: confirm the NuGet-package-for-Core row is already marked done (Phase 2); change nothing there if it is, and add a row to the parked-items list only if one for Items/Stats/UI/network is missing. `CHANGELOG.md` under `## [Unreleased]`: `### Added` with `ContentRegistry` (Core), `BundleLoader` (plugin), `ReloadableMod.RegisterContent` and `ReloadableMod.Bundles`, the two how-tos, check M13, and SampleMod demo.
- [ ] **Step 4: Verify**

Run: `dotnet build MQDFramework.sln -c Release`, `docfx metadata docfx/docfx.json`, `docfx build docfx/docfx.json --warningsAsErrors`, `bash scripts/check-docs-theme.sh docfx/_site`
Expected: build 0 warnings; `docfx build` exit 0 with 0 warnings (one known metadata warning from `docfx metadata` is fine); theme check prints OK; every new `xref` and relative link resolves.

- [ ] **Step 5: Commit**

```bash
git add docfx CHANGELOG.md
git commit -m "Docs: asset bundles, content registry, manual check M13"
```

---

### Task 6: Release candidate commit (0.3.0)

**Files:**
- Modify: `src/MQDFramework/FrameworkPlugin.cs` (`[BepInPlugin]` version), `CHANGELOG.md`, `PROGRESS.md`

**Interfaces:** nothing.

**Security flag:** `none`

**Does NOT cover:** tagging, pushing, publishing, the template version bump (a separate step after the framework package is on nuget.org, see the runbook), setting the real release date.

- [ ] **Step 1:** Change the version in `[BepInPlugin]` from `0.2.0` to `0.3.0`. In `CHANGELOG.md`, move the `[Unreleased]` entries under `## [0.3.0] - YYYY-MM-DD` (use the literal placeholder date of the day you run this; the release step sets the real one) and leave an empty `## [Unreleased]` above it. Update `PROGRESS.md` with a Phase 3 line: items done, M13 `NOT RUN`.
- [ ] **Step 2: Verify**

Run: `bash scripts/check-tag-version.sh 0.3.0` (prints "Tag 0.3.0 matches FrameworkPlugin version"), `dotnet build MQDFramework.sln -c Release`, `dotnet test tests/MQDFramework.Tests -c Release --no-build`, `dotnet format MQDFramework.sln --verify-no-changes --severity warn`, then pack the package: `dotnet pack src/MQDFramework.Package/MQDFramework.Package.csproj -c Release -p:PackageVersion=0.3.0 -o <temp feed>` and `bash scripts/check-nuget-package.sh <temp feed>/MQDModding.MQDFramework.0.3.0.nupkg 0.3.0` and `bash scripts/check-nuget-consumer.sh <temp feed> 0.3.0`
Expected: all OK; the package has no dependencies and lists the same 10 entries as 0.2.0; the XML doc file in the package contains `ContentRegistry` and `BundleLoader`.

- [ ] **Step 3: Commit**

```bash
git add src/MQDFramework/FrameworkPlugin.cs CHANGELOG.md PROGRESS.md
git commit -m "Prepare 0.3.0: version, changelog, progress"
```

---

## Release runbook (user-gated; nothing here runs without the user's go-ahead)

1. Optional before release: run M13 on a game (needs a bundle from the game's Unity version) and record the result on the status page; the release does not wait for it (the status page says `NOT RUN`).
2. Merge `content-helpers` into `main` (fast-forward), set the real date in `CHANGELOG.md` `[0.3.0]`, commit, push `main`, then tag `0.3.0` and push the tag. `release.yml` runs the version check, packs and checks `MQDModding.MQDFramework.0.3.0.nupkg`, pushes it through trusted publishing and creates the GitHub release (the `nuget` environment and `NUGET_USER` are already set up).
3. Verify the package on nuget.org (the flat-container index lists `0.3.0`).
4. Template (separate follow-up, only after step 3): bump `MQDFrameworkVersion`, the `[BepInDependency]` version and the mod README requirement to 0.3.0 in the template repo, re-accept the snapshots, release a template version through a pull request and a tag as in `CONTRIBUTING.md` of the template repo.
5. After M13 runs: update the status page and the how-tos' "unverified" wording.
