# MQDAPI ports — Design

Date: 2026-12-08
Status: approved (design, with the post-release-gaps amendment), pending spec review

## Purpose

`OneAutumnMango/MQDAPI` (private, abandoned) was an earlier, R2API-style attempt: a scaffold with a mod registry, version helpers, CI and a long list of work blocked on the game's release. MQDFramework already supersedes it. This spec ports the few generic ideas worth keeping and records everything else that is deferred until the game ships, so none of it is lost.

## Scope

1. **Game build check** — log the game and Unity version at startup; let mods compare against an expected build.
2. **Registry events** — `ModManager` raises events when mods are registered or unregistered.
3. **Installed-plugins overlay entry** — name, version and GUID of every BepInEx plugin.
4. **Nexus publishing how-to** — documentation only; the existing release zip is already the right shape.
5. **Dev extras** — coverage run and VS Code tasks.
6. **Post-release gaps ledger** — one documented list of everything blocked on the game shipping (see below).

## Non-goals

- Author metadata (BepInEx does not provide it; `RegisterMod` already takes a description).
- A `SupportsVersion` API (`[BepInDependency]` minimum versions cover it).
- Thunderstore (not wanted; Nexus is the only distribution target) and NuGet packages for Core (no package feed exists yet; recorded in the gaps ledger instead).
- Game-specific modules (Items, Characters, Skills, Language, Audio, ContentPacks, Networking, UI mod list). These need a decompiled build; recorded in the ledger only.
- Roslyn analyzer, AutoVersionGen, `IModUIProvider`, `IsExternalInit` polyfill.
- `CONTRIBUTING.md`, a CI coverage gate, auto-tracking of event subscriptions.

## 1. Game build check

- **Core:** `GameVersionCheck.Compare(string expected, string actual)` returns `GameVersionResult { Match, Mismatch, Unknown }`. `Unknown` when `actual` is null or empty. Ordinal string equality; no semver parsing because the game's version format is unknown. `expected` null or empty throws `ArgumentException`.
- **Core:** `GameVersionChecker(ILog log, string actual)` with `Check(string modName, string expected)`: returns the `Compare` result and logs one warning per `(modName, expected)` pair on `Mismatch` or `Unknown` (so the warn-once logic is unit-tested).
- **Plugin layer:** static `GameVersion` with `Current` (`Application.version`), `Unity` (`Application.unityVersion`) and `Check(string modName, string expected)`, which delegates to a lazily created `GameVersionChecker`. It never blocks a mod and never throws.
- `FrameworkPlugin.Awake` logs `Game version <Current>, Unity <Unity>` after the framework-loaded line. A failure here is caught and logged like the rest of `Awake`.
- Tests: Compare matrix (match, mismatch, case sensitivity, empty actual, invalid expected). Manual check M11: the startup line shows the real values.

## 2. Registry events

`ModManager` gains `event EventHandler<ModEntry> ModRegistered` and `ModUnregistered`.

| Call | Events |
| --- | --- |
| `RegisterMod` (new name) | `ModRegistered` |
| `RegisterMod` (existing name) | none (existing behaviour: warn, return existing) |
| `RegisterOrReplace` → `Registered` | `ModRegistered` |
| `RegisterOrReplace` → `Replaced` | `ModUnregistered` (old entry), then `ModRegistered` (new) |
| `RegisterOrReplace` → `NameTaken` | none |
| `UnregisterMod` (found) | `ModUnregistered` |
| `Clear` | none (it already drops entries without unloading; documented) |

- Events fire after state is updated, so a handler may call back into the manager.
- Each handler is invoked individually (`GetInvocationList`) inside try/catch; failures are logged through `ILog` and never propagate or stop other handlers.
- Main-thread only, like the rest of the manager.
- Docs (how-to + reference): subscribe in `Awake`, and unsubscribe in `ReloadableMod.OnBeforeCleanup`, because a handler left by a reloaded assembly stays subscribed.
- Tests: each row above, handler exception isolation, re-entrant registration from a handler.

## 3. Installed-plugins overlay entry

- **Core:** `PluginSummary { Name, Version, Guid }` and `PluginListFormatter.Format(IEnumerable<PluginSummary>)` returning lines sorted by name (ordinal, case-insensitive) as `Name vVersion (guid)`. Null or empty input returns an empty list. Unit-tested.
- **Plugin layer:** `PluginsPanel.Register(ModUIRegistry)` adds an "Installed Plugins" overlay entry (priority 890) listing the formatted lines from `BepInEx.Bootstrap.Chainloader.PluginInfos`. The list is built once on first draw and cached; a Refresh button rebuilds it. Never throws; failures are logged.
- Registered from `FrameworkPlugin.Awake` next to `ToolsPanel.Register`.
- Manual check M12: the entry lists the framework and any other installed plugin; Refresh re-reads `Chainloader.PluginInfos` without error. Whether a plugin loaded later (for example by ScriptEngine) appears depends on whether it registers in `Chainloader.PluginInfos`; M12 records what is observed rather than assuming it appears.

## 4. Nexus publishing how-to

New page `docfx/how-to/publish-to-nexus.md` (added to the how-to toc and index). Content: the release zip `MQDFramework-<version>-BepInEx.zip` already contains `BepInEx/plugins/MQDFramework/` and installs by extracting into the game folder (manual or Vortex); manual upload steps (Nexus has no publishing CLI); page-text checklist; a check that no game files or decompiled code are in the zip; how it ties to the tag-to-release flow in `docfx/how-to/release.md`. No code or workflow change.

## 5. Dev extras

- `coverlet.collector` added to `tests/MQDFramework.Tests`; ReportGenerator pinned in `.config/dotnet-tools.json`.
- `.vscode/tasks.json` with Build, Test, Format check, Format fix, Coverage, Coverage report. All `"type": "process"` (shell-type tasks break on Windows quoting).
- `.gitignore` currently ignores all of `.vscode/`; change to `.vscode/*` plus `!.vscode/tasks.json` so the tasks ship.
- `docfx/how-to/run-unit-tests.md` gains a coverage section. No CI gate.
- If coverlet cannot collect on the net472 test project (PDB format), drop coverage, keep the tasks, and note it in `status-and-known-issues.md`.

## 6. Post-release gaps ledger

New page `docfx/reference/post-release-gaps.md` (reference toc), linked from `status-and-known-issues.md`, `start-on-a-real-build.md` and `src/MQDFramework.Game/README.md`. It is a table: **Gap | Blocked on | What to do when the game ships | Where it lands**, followed by a "Parked ideas from MQDAPI" list. Initial rows:

| Gap | Blocked on | When the game ships | Lands in |
| --- | --- | --- | --- |
| Unity version and runtime profile unknown | a real build | Read the Unity version, retarget `Directory.Build.props` (one-line edit), check for `netstandard.dll` | `Directory.Build.props` |
| Game version string format | a real build | Read `Application.version`, choose the `expected` value each mod passes to `GameVersion.Check`, confirm exact-match is adequate | mods, `GameVersion` docs |
| Game bridge API | decompiled build | Design `IGameBridge` members from the decompile, not by guess | `MQDFramework.Game` |
| Hooking style | decompiled build | Harmony (`SafePatch`) is the default; decide whether HookGen/MMHOOK-style `On.*` hooks are also wanted | `MQDFramework.Game` |
| In-game verification on the real game | a real build | Re-run M1–M12 (including M11/M12); record results on the status page; recheck ScriptEngine and hot reload | `status-and-known-issues.md` |
| Game-specific API modules (items, characters, skills, localisation, audio, content loading) | decompiled build | Only add what the game has; each is its own sub-project and spec | new projects after `Game` |
| Networking and lobby mod-compatibility check | the game's networking layer | Identify the layer (if any); a missing-mods warning on join is the idea to revisit | `MQDFramework.Game` |
| Mod listing page (Nexus) | the mod and game being listed | Create the page, upload the release zip using the how-to | Nexus, `how-to/publish-to-nexus.md` |
| NuGet package for Core | a feed and mod authors wanting `PackageReference` | Add package metadata and a pack step to the release workflow, if wanted | `.github/workflows/release.yml` |
| Workflows never run | a GitHub remote | Push, run `ci.yml`, `release.yml` (dry run) and `docs.yml`; fix what breaks | `.github/workflows/` |
| Anti-cheat, DRM, obfuscation | a real build | Detect on day one; stay out of scope if present (existing non-goal) | spec risks |
| Public builds only | game release | Use only publicly released builds, never leaked ones (existing risk note) | spec risks |

Parked ideas from MQDAPI (not planned): `NetworkCompatibilityHandler`, `MQDAPI.Editor` (Unity editor helpers), Roslyn analyzer for mod authors, per-module changelogs via release-please, Discord release webhook, `IModUIProvider`-style pluggable mod-list UI (the overlay replaces it).

## Error handling

No exception escapes a Unity callback. `GameVersion.Check`, the event raiser and `PluginsPanel` log failures and continue. Core additions reference no Unity, BepInEx or Harmony.

## Testing

xUnit for `GameVersionCheck`, the `ModManager` events and `PluginListFormatter`. `ConfigurationDocsTests`-style docs checks are unchanged. Unity/BepInEx-dependent parts (`GameVersion`, `PluginsPanel`) are covered by new manual checks M11 and M12 in `docfx/how-to/run-manual-checks.md`. Public API gets XML doc comments (the docs build fails without them). `dotnet format` and the docs build stay green.

## Failure-mode check

- Handlers left by a reloaded assembly keep firing (minor): isolated by per-handler try/catch; unsubscribe documented.
- MQD's version string may not match exactly (minor): result only warns; format decision is a ledger row.
- `Chainloader.PluginInfos` excludes preloader patchers and the list is cached (minor): Refresh button; limitation stated in the page text.
- Coverlet on net472 may not collect (minor): fallback in section 5.
- Gitignore change could expose other `.vscode` files (minor): only `tasks.json` is un-ignored.

## Rollout

All additive, no public API removed or changed. Add an Unreleased CHANGELOG entry. Version bump and tag only when the user chooses to release.
