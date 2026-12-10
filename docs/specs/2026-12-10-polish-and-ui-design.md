# Polish, hardening and UI features: design

Date: 2026-12-10. Status: design approved by the user. Applies to `MQDFramework` and, for W1 and W5, `MQDTemplate`. Excludes everything that needs the target game (see [Post-release gaps](../../docfx/reference/post-release-gaps.md)).

Baseline (2026-12-10, `main`): `dotnet build -c Release` 0 warnings; 172 tests pass; `dotnet format --verify-no-changes` clean; both working trees clean.

## Goals

1. Close the "low" items on the status page that are real, in an additive, non-breaking form.
2. Harden CI and build scripts listed on the status page.
3. Add the three missing overlay features: module toggle, resizable window, style settings.
4. Bring the template up to the new framework version.
5. Leave honest status: nothing is called verified that was not run.

## Non-goals

- Anything blocked on the target game: game bridge, hooking style, networking, game-specific modules, in-game re-verification.
- In-game runs of M12, M13 or the new checks. They are added or stay as `NOT RUN`.
- `ReflectionDumper` printing the items of `IEnumerable` objects (by design; documented, not changed).
- `CreateOwnedObject` objects not being `DontDestroyOnLoad` (documented behaviour).
- Parked MQDAPI ideas (analyzer, release-please, webhook, pluggable mod-list UI).
- Pushing branches, pushing tags or publishing to nuget.org. The work ends with a release-ready local state; the user triggers the outward steps.

## Ground rules

- **Triage first.** Every known-issue item is reproduced before it is fixed: a failing unit test for Core code, a code citation for plugin code. An item that is not real is removed from the status page without a code change. An item that is real but not worth fixing moves to a "won't fix" line with a reason.
- **Additive only.** No change may break a mod built against 0.3.0 (binary or behavioural). Prefer new members, cache invalidation and logged refusals over removal, read-only conversion or new exceptions on existing paths. Where a new refusal is unavoidable, a test must show that `ReloadableMod` cleanup and both ScriptEngine reload orders still work.
- **Logic in Core.** New behaviour is placed in `MQDFramework.Core` (no Unity, BepInEx or Harmony) and unit-tested; the Unity layer stays a thin caller.
- **Defaults preserve today's behaviour.** New settings default to values that reproduce the current look and sizes.
- **Docs are part of each change.** The status page, changelog, reference pages and `ConfigurationDocsTests` stay in step with the code.
- **Gate per workstream:** `dotnet build MQDFramework.sln -c Release` (0 warnings), `dotnet test tests/MQDFramework.Tests -c Release`, `dotnet format MQDFramework.sln --verify-no-changes --severity warn`, and a docs build when docs changed.

## Workstreams

Each workstream is its own branch off `main`, merged locally in order. They touch mostly disjoint files.

### W1. Housekeeping

- Delete fully merged local branches: `MQDFramework` (`content-helpers`, `docs/adopter-docs-and-template-ci`, `docs/diataxis`, `docs/first-mod-template-split`, `docs/framework-0.1.2`, `nuget-publishing`); `MQDTemplate` (`chore/framework-0.1.2`, `ci/template-ci-and-readme`, `docs/template-ci-ran-on-github`, `nuget-publishing`, `template-polish`). Use `git branch -d` (refuses unmerged). No remote deletions.
- `PROGRESS.md`: add item 13 for this work, updated as workstreams land.
- Status page: trimmed as items close (done by the workstream that closes them).

### W2. CI and build hardening (framework repo)

| Item | Change | Verification |
|---|---|---|
| No `packageSourceMapping` | `NuGet.config`: `nuget.org` for `*`, `bepinex` only for `BepInEx.*`. | `dotnet restore --force` with an empty `NUGET_PACKAGES` dir succeeds for the solution and for `scripts/check-nuget-consumer.sh`. |
| `release.yml` re-run fails on existing release | `allowUpdates: true` on the release step, `omitBodyDuringUpdate: true` so notes are not overwritten. | actionlint / YAML parse; marked "not yet run on GitHub". |
| `package.sh` Windows Store python stub | Choose the interpreter by running it (`"$py" -c ''`), not `command -v`. | Run the script locally; run it with a failing `python3` shim first on `PATH`. |
| `docs.yml` permissions | `contents: read` at workflow level; `pages: write` and `id-token: write` only on the `deploy` job. | actionlint; marked "not yet run on GitHub". |
| `docs.yml` concurrency | Remove the workflow-level `pages` group; put it on the `deploy` job only, so PR builds never queue against a main deploy. | as above |
| `docs.yml` path filter | Add `Directory.Build.props`, `NuGet.config`. | as above |
| `DeployToGame` skips `BepInEx/core` | When a `BepInExCoreDir` property (default: `<DeployDir>/../core` if it exists) is set, also copy `MQDFramework.dll` and `MQDFramework.Core.dll` there. | Run the target against a temp folder tree. |

The `docfx metadata` warning filter stays a text regex (accepted, listed as won't fix).

### W3. Core and plugin fixes

Each row starts with a reproduction. `T` = unit test in `tests/MQDFramework.Tests`; `R` = code reading plus a note in the commit message (plugin code has no Unity test harness).

| ID | Item | Intended change | Check |
|---|---|---|---|
| C1 | `ReflectionDumper` has no outer try/catch | Wrap the public entry points; on failure return a text line naming the exception instead of throwing. | T |
| C2 | Scene names with newlines not escaped in the text dump | Escape `\n`, `\r` in names in `SceneNodeFormatter`. | T |
| C3 | `omitted` counter overflow at `OmittedNodes = int.MaxValue` | Use `long` internally, clamp the printed value. | T |
| C4 | Mutating `Priority` or `ModName` on a `ModUIEntry` bypasses the sort cache | `ModUIRegistry` invalidates its sorted cache on read when an entry's key changed (compare a stored sort key) instead of making the entry immutable. | T |
| C5 | A `ModuleManager` detached by `UnregisterMod` or `RegisterOrReplace` stays usable | Mark detached; `RegisterModule`/`LoadModule` on a detached manager log a warning and return false, `UnloadModule`/`UnloadAll`/`Clear` still work so cleanup is never blocked. | T, including a `ReloadableMod`-style replace-then-cleanup sequence |
| P1 | `SafePatch`: rollback stops at the first failing `Unpatch` | Continue unpatching the rest; report the failures together. | R |
| P2 | `SafePatch`: pre-patch snapshot not guarded | Take the snapshot inside the existing try; a failing snapshot reports failure without rollback. | R |
| P3 | `SafePatch`: "not annotated" wording; spurious warning for a class with only reverse patches | Reword; treat reverse-only classes as applied without the "no methods patched" warning. | R |
| P4 | `HarmonyModule` bypasses `SafePatch` | Add protected `ApplyPatchClasses(Harmony, params Type[])` that calls `SafePatch` and returns the `PatchReport`; `ApplyPatches` stays abstract and unchanged. | R |
| P5 | `FrameworkPlugin`: partial `Awake` failure leaves statics null; `OnDestroy` leaves `Mods` and `UIRegistry` alive | `Awake` assigns statics only once all succeed or resets them on failure; `OnDestroy` clears `Mods`, `UIRegistry`, `Content`, `LogBuffer`, `Settings`, `Instance`, `Log`. | R |
| P6 | `ExitGUIException` shown as an error row | Rethrow it from `DrawGuarded` (after restoring layout). | R |
| P7 | Error-limiter keys `Log` and `MQDFramework.Overlay` collide with a mod of that name | Prefix framework keys with a character a mod name cannot reasonably contain (`\u0001`). | R |
| P8 | `LayoutGuard`: does not repair `BeginArea`/`BeginGroup`; misleading "unavailable" warning when the depth cap is hit | Distinguish "unsupported" from "cap hit" in the warning; document the `BeginArea`/`BeginGroup` limitation instead of repairing it. | R |
| P9 | `LogPanel` rebuilds lines each layout pass | Cache the built text keyed on buffer revision and filter; rebuild only on change. Needs a revision counter on `LogRingBuffer` (additive). | T for the counter, R for the panel |
| P10 | Using `Modules` before `RegisterMod` only warns | Keep behaviour, make the warning name the fix; no behaviour change. | R |
| P11 | Overlay objects have no `HideFlags`, `GUI.depth` not set | `HideFlags.HideAndDontSave` on the overlay object; set a high `GUI.depth` so the overlay draws on top. | R |
| P12 | `ObjectFinder.FindByPath*` allocates per scanned object | Compare path segments without building a path string per object. | R |
| P13 | `ConfigBinder` has no tests | Test project references the plugin assembly; test `Bind` against a `ConfigFile` on a temp path (defaults, values read, normalisation, entry exposure). Falls back to won't-fix if the plugin assembly cannot load without Unity. | T |
| P14 | Draw callback throwing in only one pass changes control count | Document as a known limitation with the mitigation (callbacks must not throw conditionally by event type); no code change. | docs |

Won't fix, recorded with reasons: `ReflectionDumper` enumerables; `CreateOwnedObject` lifetime; `docfx` warning regex; runtime profile on other Unity versions; the first-call-off-main-thread note for `GameVersion` (documented; making it re-probe would change the cached value contract).

### W4. UI features

All three live in the plugin layer; their logic is in Core and unit-tested.

**Module toggle panel.**
- New `ModulesPanel` (plugin), registered in `FrameworkPlugin` next to `ToolsPanel` and `PluginsPanel`. For each mod from `FrameworkPlugin.Mods`, lists its modules (`GetAllModuleNames`) with a toggle reflecting `IsModuleLoaded`.
- Core: `ModuleToggleQueue` (new, `MQDFramework.Modding`): `Request(modName, moduleName, bool load)` records the request; `Drain(ModManager, ILog)` applies them via `LoadModule`/`UnloadModule`, logging failures, never throwing. The panel only calls `Request`; `FrameworkPlugin.Update` drains. This keeps the number of IMGUI controls stable within an event.
- Test: queue ordering, last-write-wins per module, unknown mod or module, a throwing module, a mod unregistered between request and drain.

**Resizable window.**
- Core: `WindowResize` (new, `MQDFramework.UI`): pure function from (start size, drag delta, screen size, minimum 200) to a clamped size.
- `OverlayWindow`: a drag handle in the bottom-right corner of the window content. Dragging updates `WindowWidth` and `MaxWindowHeight` on `FrameworkSettings`; the new size is persisted the same way the position is (on hide, on quit, only when changed). No new config keys.
- Test: clamping to minimum and screen, NaN and infinite deltas.

**Style settings.**
- New `FrameworkSettings` fields: `FontSize` (int, 0 = Unity default, else 8..32; `Normalize` clamps) and `AccentColor` (string, `#RRGGBB`, default `#FFD740` = today's `Gold`; an invalid value falls back to the default and logs once). Config section `Style`.
- Core: `ColorParser.TryParseHex` (new, returns float components, no Unity type) and the `Normalize` rules, unit-tested.
- Plugin: `StyleManager` gains `Accent` (a property, initialised from the setting) and applies `FontSize` to its styles. The four existing public `static readonly` colour fields stay exactly as they are (binary compatibility); built-in drawing that used `Gold` uses `Accent`.
- `ConfigurationDocsTests` and the configuration reference page cover the new keys.

**Manual checks.** `how-to/run-manual-checks.md` gains M14 (module toggle), M15 (resize and persistence) and M16 (style settings), each with steps and result `NOT RUN`; the status page lists them as unverified surface.

### W5. Template catch-up and release preparation

- `MQDTemplate`: `MQDFrameworkVersion` 0.2.0 to 0.4.0 and `BepInDependency("com.mqdframework.core", "0.4.0")`; add a short `RegisterContent` example inside the existing `!no-tutorial` guard of `Plugin.cs`; regenerate the Verify snapshots; update the template reference and tutorial pages in the framework docs for the new pin.
- Framework release preparation (local only): version 0.4.0 in `[BepInPlugin]`, `CHANGELOG.md` entries moved under `[0.4.0]` with the date left as the release day placeholder resolved at tagging, README version references, status page, `PROGRESS.md`.
- Release order, performed by the user: tag framework `0.4.0` -> confirm it on nuget.org -> push the template change (CI restores 0.4.0 from NuGet) -> tag template `0.2.0`. The release how-tos already describe each step.
- The template change is committed on a local branch but **not** merged until 0.4.0 is on nuget.org: until then `dotnet build` of the template cannot restore its pin. The branch is validated locally by building against the locally packed `.nupkg` through a temporary local feed.

## Failure-mode check

1. **Critical, resolved in design.** "Fixing" low items could break 0.3.0 mods or `ReloadableMod` (e.g. immutable entries, throwing on a detached `ModuleManager`). Resolved by the additive-only rule, sort-key invalidation instead of immutability, a refuse-and-log (not throw) policy for C5, and the replace-then-cleanup test.
2. **Minor, accepted.** Plugin-layer changes and the new UI have no automated coverage and no game to run in; 0.4.0 states them as not run (as 0.3.0 did for `BundleLoader`). Defaults reproduce today's behaviour, which bounds the risk.
3. **Minor, accepted.** Workflow edits cannot be fully exercised locally; they are linted and the non-tag dry-run path is documented, the affected paths stay listed as "not yet run on GitHub".
4. **Minor, mitigated.** `packageSourceMapping` may break restores; tested with an empty package cache.
5. **Minor, mitigated.** Template ahead of the published framework would turn its CI red; the template branch is not merged until 0.4.0 is on nuget.org.

## Testing strategy

- Core additions (C1-C5, `LogRingBuffer` revision, `ModuleToggleQueue`, `WindowResize`, `ColorParser`, settings rules) are test-first.
- Plugin changes are compile-verified, formatted, reviewed by a separate reviewer agent per workstream, and listed as unverified in-game.
- Final gate: the per-workstream gate on `main` after all merges, plus the docs build and a template snapshot test run.

## Rollout

Local branches merged to local `main` in order W1, W2, W3, W4, W5-framework. Nothing is pushed. The summary hands the user the exact release steps.
