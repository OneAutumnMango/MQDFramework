# Adopter-first docs and template CI: design

Date: 2026-12-08. Repos: `MQDFramework` (docs) and `MQDTemplate` (CI, README). Approved autonomously: the user asked to proceed without prompts.

## Problem

- The framework docs are accurate but written from the maintainer's seat. The adopter path (scaffold a mod, build, run in game, ship) is spread over pages that also cover releasing the framework itself, and nothing mentions `MQDTemplate`.
- Several statements are stale: `README.md` says nothing has run in a game, while the status page records M1-M10 passing on 2026-12-08; most how-to pages repeat "unverified in a running game".
- `MQDTemplate` has no CI. A mod made from it has nothing that builds or packages it on GitHub. Nothing tests that the template still scaffolds and builds.
- The template has never been run against a real game.

## Goals

1. Docs aimed at adopters and mod makers first, contributors second, consistent across both repos (same terms, same commands, same versions, one canonical home per fact).
2. CI that ships inside every scaffolded mod and works with no setup: build on push and PR, package the Nexus zip, publish a GitHub release on a version tag.
3. CI for the template repo itself: scaffold, build, package, check the zip.
4. Prove the template in MageQuit (Unity 2018.4.0f1, Mono, BepInEx 5; the predecessor of MQD) and feed what the walkthrough finds back into the docs.

## Non-goals

- No NuGet package for the template (`dotnet new install <id>` without cloning). Noted as a later improvement.
- No lint or `dotnet format` gate in the generated CI: the template ships no `.editorconfig`, so a gate would fail on user style.
- No Nexus upload automation (Nexus has no CLI; the docs already say so).
- No commits or pushes by this work; changes are left in the working trees.
- No framework code changes. If the walkthrough finds a framework bug, it is recorded, not fixed here.

## Design

### A. Template CI (repo `MQDTemplate`)

Three workflows under `.github/workflows/`:

| File | Ships to scaffolded mods | Purpose |
| --- | --- | --- |
| `ci.yml` | yes | On push to `main`, PRs and manual run: restore, build `MyMod.sln -c Release`, package the zip with `scripts/package.sh`, upload it as an artifact. |
| `release.yml` | yes | On a tag `X.Y.Z`: check the tag equals `PluginVersion` in `Plugin.cs`, run `ci.yml`, then create a GitHub release with the zip (`contents: write` on that job only). `workflow_dispatch` does a dry run that uploads the zip as an artifact. |
| `template-test.yml` | no (excluded in `template.json`) | Matrix ubuntu + windows: `dotnet new install .`, scaffold a mod with a non-default name, GUID and description, check no `MyMod` or `com.author.mymod` remains, build, package, assert the zip layout, and assert the framework version agrees in `csproj`, `Plugin.cs` and `MyMod/README.md`. |

Design points:

- `ci.yml` and `release.yml` are written against `MyMod`; `sourceName` renaming turns them into the user's names, so the repo's own CI also builds the placeholder mod for free.
- Runner: `ubuntu-latest` for generated CI (the csproj already carries `Microsoft.NETFramework.ReferenceAssemblies` for this; the framework's docs workflow builds net472 on Ubuntu). SDK `9.0.x`, same as the framework.
- Cache `libs/` keyed on the `MQDFrameworkVersion` in the csproj, and use `actions/setup-dotnet` NuGet caching, so CI does not re-download on every run.
- Only the default `GITHUB_TOKEN` is used; no secrets and no repository settings to change. Permissions are `contents: read` at workflow level and `contents: write` only on the release job.
- The release job refuses a tag that differs from `PluginVersion` (same rule as the framework's `release.yml`), with a message that names both values.
- Template excludes `.github/modernize/**` and `.github/workflows/template-test.yml`.
- A `scripts/check-tag-version.sh` in the template implements the tag check so it is testable locally and by `template-test.yml`.
- No root `README.md` is added to scaffolded mods: `MyMod/README.md` stays the Nexus page text. Single source of truth: how-to detail lives on the docs site; the template README keeps only the quick start, a CI summary and pointers.

### B. Docs (repo `MQDFramework`)

Keep the Diataxis layout (tutorials, how-to, reference, explanation). Change what is in it and how it is signposted:

1. `README.md` and `docfx/index.md`: lead with "Make a mod" (template quick start, three commands), then "Learn the framework", then "Contribute to the framework". Remove the stale "nothing verified" sentence; state the verified status accurately and point to the status page.
2. New tutorial `tutorials/mod-from-template.md`: install the template, scaffold, build, deploy to a game, see the overlay. It becomes the first tutorial; `first-mod.md` is retitled as the from-scratch path and cross-links.
3. New how-to `how-to/set-up-ci-for-your-mod.md`: what the generated `ci.yml` and `release.yml` do, how to cut a release, where the artifact is, how to change the framework version, how to publish the zip to Nexus (links to the existing Nexus page). Rework `publish-to-nexus.md` so it covers a mod made from the template and the framework alike (today it is framework-only).
4. Audience labels: each section index (`tutorials`, `how-to`, `reference`, `explanation`) groups its pages under "For mod makers" and "For framework contributors". Contributor pages: release, publish-docs, run-unit-tests, run-manual-checks, repository-layout, deploy-automatically (framework-source deploy), start-on-a-real-build stays with mod makers.
5. Stale-claim sweep: replace each "unverified in a running game" sentence with the precise state from the status page (verified on one Unity 2018.4 Mono game on 2026-12-08, or still unverified: M11, M12, `ReflectionDumper`), once, with a link, not repeated per page. After the MageQuit run, record its results on the status page and in `post-release-gaps.md`.
6. Consistency pass: one term list (mod, module, patch context, overlay entry as in the glossary), one framework version string (`0.1.1`) wherever a version is shown for adopters, same command style (PowerShell blocks, Windows paths) across how-to pages, every how-to has Prerequisites and a verification step, and link text matches the target page title.
7. `docfx build --warningsAsErrors` must pass, and `PROGRESS.md` and `CHANGELOG.md` (Unreleased) record the change.

### C. MageQuit proof

A game worker follows the new docs as an adopter would, against MageQuit (Steam install under `C:\Program Files (x86)\Steam\steamapps\common\MageQuit`, Unity 2018.4.0f1, BepInEx 5 present, no MQDFramework or ScriptEngine installed, other mods in `BepInEx/plugins`):

- Work on a copy of the game folder (1.1 GB; 45 GB free), launched with `steam_appid.txt` present, so the user's install and other mods stay untouched. If the copy will not run, fall back to the real install after backing up `BepInEx/plugins` and `BepInEx/config`, and restore both afterwards.
- Scaffold a mod from the template, build it, install the framework release zip and the mod, launch, confirm the framework and mod log lines, open the overlay with F6, then repeat with ScriptEngine (hot reload) and the `GameVersion` check (`ExpectedGameVersion` set to the real `Application.version`) to run M11.
- Record every place the docs or the template were wrong, unclear or missing a step. Those findings are fixed in the docs before the work is called done.

## Interfaces and contracts

- Template contract: `dotnet new mqd-mod --name X --guid G --modDescription D` yields a repo whose `dotnet build X.sln -c Release` passes with no game files and whose `scripts/package.sh <ver> dist` yields `dist/X-<ver>-BepInEx.zip` with `BepInEx/plugins/X/X.dll`.
- Release contract: pushing tag `1.2.3` runs `release.yml`; it passes only if `PluginVersion` is `1.2.3`; it publishes `X-1.2.3-BepInEx.zip` to a GitHub release.
- Docs contract: every internal link resolves (`docfx build --warningsAsErrors`); no page claims a verification state that the status page contradicts.

## Error handling

- Framework DLL download fails (offline, release removed): MSBuild `DownloadFile` fails with the URL in the message; the how-to on CI documents `MQDLibsDir` and the version property as the fix.
- Tag/version mismatch: release stops before packaging, naming both values.
- `package.sh` needs Python: present on both GitHub runners; the script already errors clearly if missing.
- Game copy will not launch: fall back as in section C, always restoring afterwards.

## Failure-mode check

1. **Generated CI works in the template repo but not in a fresh user repo.** Causes: workflow text hard-wired to `MyMod` that renaming misses (for example inside an expression or a shell variable built by concatenation), or the `.github` folder not being copied by `dotnet new`. Mitigation: `template-test.yml` scaffolds a mod and fails on any remaining `MyMod`/`com.author.mymod` in any file, and the local verification run scaffolds and executes the exact `ci.yml` commands. Severity: critical if unmitigated; mitigated.
2. **Linux build of net472 fails.** Evidence against: the framework's `docs.yml` builds net472 on Ubuntu and passed. Mitigation: verify in WSL Ubuntu with a user-space SDK if feasible; otherwise `template-test.yml` runs the build on ubuntu on every change, and the generated `ci.yml` can switch to `windows-latest` with one line. Severity: critical if unmitigated; mitigated and documented.
3. **Template repo is private** (it is, at the time of writing), so the documented `git clone` fails for adopters. Not fixable by this work. Reported to the user as a prerequisite. Severity: critical for adoption, outside scope.
4. **Docs drift**: the same fact (framework version, commands) in many places. Mitigation: one canonical page per fact, others link; `template-test.yml` checks the version agreement inside the template; the docs pass lists the places the version appears. Minor residual: framework docs and the template can still disagree after a framework release. Documented as a non-goal; the release how-to gets a checklist line to bump the template.
5. **MageQuit run damages the user's install or other mods.** Mitigation: work on a copy; fallback has backup and restore. Severity: critical; mitigated.

## Testing strategy

- Template: scaffold into a scratch folder, build, package, inspect the zip; run `check-tag-version.sh` with matching and mismatching tags; parse the YAML; run the workflow commands step by step locally (Windows) and in WSL Ubuntu if a user-space SDK installs.
- Docs: `dotnet build` then `docfx metadata` and `docfx build --warningsAsErrors`; grep sweeps for stale phrases and for the version string.
- Game: MageQuit run with the log lines, a screenshot of the overlay and the M11 result.

## Rollout

Local working trees only. The user reviews the diffs in both repos, commits and pushes, then makes `MQDTemplate` public if adopters are to clone it.
