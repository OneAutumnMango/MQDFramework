# Design: ideas adopted from PEAKModding

Date: 2026-12-08. Repos: MQDFramework (this repo) and MQDTemplate.

## Context and decision

PEAKModding (github.com/PEAKModding) is the community org for the game PEAK. Its repos are: `BepInExTemplate` (a `dotnet new` template, NuGet-published), `PEAKLib` (Core, Items, UI, Stats, ModConfig APIs for PEAK), `SoftDependencyFix` (a PEAK-specific Harmony fix) and a wiki. All of it is PEAK-specific, targets Unity 6 / netstandard2.1 / .NET SDK 10, and has no hot reload, overlay, framework tests or verified release flow.

**Decision: add selectively, do not overhaul.** MQDFramework and MQDTemplate already exceed PEAK's stack on the things that matter to this project (hot reload, tested Core, verified CI and release, Diátaxis docs, net472/Unity 2018.4 targeting). What is worth taking is packaging polish and a few game-agnostic helpers.

Rejected: restructuring both repos to the PEAK layout (loses verified work, no gain); template polish only (ignores the requested framework publishing and content helpers).

## Scope

Three phases, in order. Each gets its own implementation plan.

### Phase 1: MQDTemplate polish

1. **Snapshot tests.** New `tests/Template.Tests` project using Verify and `Microsoft.TemplateEngine.Authoring.TemplateVerifier`. Scenarios: `Default` and `AllFlags`. Verify normalises line endings. CI keeps the Ubuntu + Windows matrix. `scripts/check-template.sh` stays only for script and tag logic (version-agreement and tag-check assertions); content assertions move to snapshots.
2. **User props.** A root `Directory.Build.props` imports a gitignored `Config.Build.user.props` (shipped as `Config.Build.user.props.template`) holding `GameDir`, `ScriptsDeployDir`, `PluginsDeployDir`. Replaces the per-project `<Mod>.csproj.user`.
3. **Local game references.** `ManagedDir` defaults to the single `*_Data/Managed` folder found under `$(GameDir)` (overridable, since the data folder name is game-specific). When `ManagedDir` exists, reference its DLLs (excluding `mscorlib`, `System*`, `Mono*`, `netstandard`) with `Private=false`; otherwise fall back to the `UnityEngine.Modules` stub package (today's behaviour). The two sets are mutually exclusive. If `GameDir` is set but the Managed folder is missing, the build emits a warning. Opt-in `--publicize` flag publicizes `Assembly-CSharp` (BepInEx.AssemblyPublicizer.MSBuild).
4. **Flags and analyzers.** `--no-tutorial` strips tutorial comments (template `#if` conditionals); `--library` adds NuGet package metadata to the mod project. Add `Nullable`, PolySharp, BepInEx.Analyzers, CSharpier (`dotnet-tools.json`) and `global.json`. The .NET SDK floor stays 9.

### Phase 2: Publishing

1. **`MQDModding.MQDFramework` NuGet package** (compile-time reference only; package ID decided 2026-12-10, the assemblies keep the name `MQDFramework`). Contents: net472 `MQDFramework.dll`, `MQDFramework.Core.dll`, XML docs. **No nuspec dependencies**, so a mod's own BepInEx, HarmonyX and `UnityEngine.Modules` versions never clash (NU1605). The runtime plugin still ships via the GitHub/Nexus zip. Published as `0.x` prerelease-style versions.
2. **Template switches to `PackageReference`**, replacing the `FetchMQDFramework` download target. `MQDLibsDir` stays as a local override (HintPath). Framework version now lives in the csproj `PackageReference` and the `[BepInDependency]`; `check-template.sh` and the snapshots check they agree.
3. **`release.yml`** (framework) adds `dotnet pack` and a `dotnet nuget push` on tag through NuGet trusted publishing (GitHub OIDC via `NuGet/login@v1`, no long-lived API key; skipped when the `NUGET_USER` secret is absent).
4. **Template package** `MQDModding.MQDTemplate`, versioned with MinVer from `X.Y.Z` tags (no `v` prefix, matching the framework; MinVer's default empty tag prefix), with a `publish.yml` that runs the snapshot tests before pushing. `dotnet new install MQDModding.MQDTemplate` becomes the primary install; clone-and-install stays documented as a fallback.
5. **Needs the user:** nuget.org account, reserved package IDs (`MQDModding.MQDFramework`, `MQDModding.MQDTemplate`), a trusted publishing policy per repository on nuget.org (owner, repository, workflow file name, environment `nuget`), the `NUGET_USER` secret and a `nuget` GitHub environment in each repo (user decision 2026-12-09: trusted publishing instead of an API key). The workflows are written but nothing is pushed until the user approves.

### Phase 3: Game-agnostic content helpers

1. **`ContentRegistry`** in `MQDFramework.Core` (no Unity references). Tracks which mod owns which content: register, `TryGetOwner`, list by owner. Hot-reload aware: `ReloadableMod` cleanup removes that mod's entries. Unit-tested.
2. **`BundleLoader`** in the `MQDFramework` plugin project. Thin wrapper over `AssetBundle.LoadFromFile` / `LoadFromStream` (embedded bundles) with typed asset loading. Bundles are tracked per mod and unloaded on cleanup.
3. **Already covered:** overlay settings and `ConfigBinder` cover PEAKLib.ModConfig.
4. **Stay parked** (need the decompiled game build; kept in the gaps ledger): Items, Stats, UI, network prefab manager, host mod-list check.

### Docs site theme (added 2026-12-09 at the user's request)

Restyle the DocFX site to match the PEAK wiki (https://peak.modding-community.com/getting-started/overview/, built with Astro Starlight): its purple accent palette in dark and light modes, 50rem content column, hairline-bordered left sidebar and right "on this page" column, the `DarumaDrop One` title font (self-hosted, OFL) and an "Improve this page" link plus a GitHub link. Implemented as a DocFX template overlay (`docfx/template/public/main.css`) so DocFX and its API reference generation stay. Verified by a built-site check script and by visual comparison in the browser.

### Docs and records

New how-tos: install the template from NuGet, reference the framework from NuGet, load asset bundles, use the content registry. Update CHANGELOG, `status-and-known-issues.md` (BundleLoader unverified in a game until manual check M13 runs) and `post-release-gaps.md` (the "NuGet package for Core" row moves from open to done). The `publish-docs` and `release` how-tos gain the NuGet steps.

## Non-goals

- Thunderstore and ThunderPipe packaging (Nexus remains the only distribution target).
- MonoDetour / HookGen; Harmony and `SafePatch` stay the hooking style.
- Networking, mod-list-on-join check, and game-specific APIs (Items, Stats, UI).
- Dropping net472 or raising the .NET SDK floor to 10.
- Migrating the docs from DocFX to Astro/Starlight, the Obsidian graph/backlinks plugin, and a git-based "last updated" line.
- `SoftDependencyFix` (PEAK-specific).

## Architecture notes

- NuGet package is a reference assembly bundle, not a runtime dependency; BepInEx loads the runtime DLLs from `BepInEx/plugins/MQDFramework/`. Mods keep `Private=false` semantics (`ExcludeAssets=runtime`).
- `ContentRegistry` lives in Core so it is testable without Unity; `BundleLoader` needs `UnityEngine.AssetBundle` and so lives in the plugin project.
- Local game references and the stub package are selected by one `Exists()` condition so types are never defined twice.

## Failure modes

| Failure | Severity | Handling |
| --- | --- | --- |
| Package transitive dependencies clash with a mod's Unity/BepInEx versions | Critical | Package declares no dependencies |
| Game DLLs leak into a zip or package | Critical | `Private=false`; `package.sh` and snapshot assertions check zip contents; tests check no `Managed` DLLs |
| `GameDir` wrong, build silently uses stubs | Minor | Warning emitted when `GameDir` is set but Managed is missing |
| `BundleLoader` cannot be verified without a Unity 2018.4 editor bundle | Minor | Marked unverified on the status page until manual check M13 |
| NuGet versions are immutable and public API freezes | Minor | `0.x` versions; adopt "never rename public members, use `[Obsolete]`" at 1.0 |
| Snapshot tests differ across OS (line endings, paths) | Minor | `.gitattributes` LF, Verify normalisation, keep OS matrix |
| `ContentRegistry` holds stale entries after a failed reload | Minor | Cleanup removes by owner GUID; unit test covers it |

## Testing

- Core: unit tests for `ContentRegistry` (register, owner lookup, cleanup removal, duplicate handling).
- Template: snapshot tests for both scenarios; scaffold-build-package job on Ubuntu and Windows; build against the NuGet package from a local feed in CI before the first real publish.
- Packaging: assert the NuGet package contains only the framework DLLs and XML docs (net472) and declares no dependencies.
- In game: new manual check M13 (load a bundle, unload on hot reload).

## Rollout

Phase 1 can ship independently. Phase 2 needs a framework release first (the package must exist before the template references it), then a template release. Phase 3 ships in the next framework version after phase 2 so the template and package versions stay aligned (release how-to checklist line: bump the template).
