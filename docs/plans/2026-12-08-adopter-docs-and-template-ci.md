# Adopter-first docs and template CI Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers-optimized:subagent-driven-development (recommended) or superpowers-optimized:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Make the MQDFramework docs and the MQDTemplate README adopter-first and consistent, ship working CI inside every scaffolded mod, add CI that tests the template, and prove the template in MageQuit.
**Architecture:** Two repos, edited in place and left uncommitted. `MQDTemplate` gains three workflows plus two small scripts; `MQDFramework/docfx` gains a template tutorial and a CI how-to and has its landing pages, section indexes and stale claims reworked. A game worker then follows the docs against a copy of MageQuit and its findings are fed back.
**Tech Stack:** GitHub Actions, bash, MSBuild/`dotnet new` templating, DocFX 2.78.4 (Markdown), .NET SDK 9.0.x.
**Spec:** `docs/specs/2026-12-08-adopter-docs-and-template-ci-design.md` (in the `MQDFramework` repo). Plan conflicts resolve against the spec.
**Assumptions:** Assumes `dotnet new` copies dotfolders such as `.github` and renames `MyMod` in file contents and names (`sourceName`), will NOT work if it skips hidden folders (Task 1 verifies). Assumes framework release `0.1.1` stays downloadable at `https://github.com/OneAutumnMango/MQDFramework/releases/download/0.1.1/`. Assumes `ubuntu-latest` builds `net472` with the `Microsoft.NETFramework.ReferenceAssemblies` package, will NOT work if the runner image lacks a usable SDK 9.

## Global Constraints

- Repos: `C:\msys64\home\david\mqd_modding\MQDFramework` and `C:\msys64\home\david\mqd_modding\MQDTemplate`. No commits, no pushes, no GitHub API writes, no repo creation.
- No framework code changes under `src/`, `tests/`, `samples/` (docs and `docs/` only).
- Framework version shown to adopters everywhere: `0.1.1`. Workflow action versions: `actions/checkout@v4`, `actions/setup-dotnet@v4`, `actions/upload-artifact@v4`, `actions/download-artifact@v4`, `actions/cache@v4`, `ncipollo/release-action@v1`; dotnet `9.0.x`.
- Generated workflows use only the default `GITHUB_TOKEN`; `contents: read` at workflow level, `contents: write` only on the release publishing job. No secrets.
- Release tag format: exactly `X.Y.Z`, no `v` prefix, equal to `PluginVersion` in `Plugin.cs`.
- Packaged zip: `<Name>-<version>-BepInEx.zip` containing `BepInEx/plugins/<Name>/<Name>.dll` (plus `LICENSE` when present). No game files in it.
- Docs style: Diataxis folders kept; PowerShell code blocks and Windows paths for adopter steps; terms as in `docfx/reference/glossary.md` (mod, module, patch context, overlay entry); docs page front matter `title:`; `docfx build docfx/docfx.json --warningsAsErrors` must pass.
- MageQuit: work on a copy of `C:\Program Files (x86)\Steam\steamapps\common\MageQuit` (1.1 GB) first; if the real install is touched, back up `BepInEx/plugins` and `BepInEx/config` first and restore them afterwards. Kill the game by PID when done.
- No game files, decompiled code or game DLLs are copied into either repo.

## Review Focus

- A scaffolded mod with a name containing digits or an underscore (`Cool_Mod2`): `sourceName` replacement must still produce a building project and a matching zip name.
- Tag `v1.0.0` or `1.0` pushed: release workflow must fail early with a message naming the expected form, not publish.
- `libs/` cache hit with a different framework version: the cache key includes `MQDFrameworkVersion`, so a bump re-downloads.
- Docs page that still says "unverified" for something the status page records as passed (or the reverse).
- Template README and docs site giving different commands for the same step.

---

## File Structure

`MQDTemplate`:
- Create `.github/workflows/ci.yml`, `release.yml` (ship), `.github/workflows/template-test.yml` (does not ship)
- Create `scripts/plugin-version.sh`, `scripts/check-tag-version.sh`, `scripts/check-template.sh` (assertions used by `template-test.yml`; does not ship)
- Modify `.template.config/template.json` (excludes), `README.md`

`MQDFramework`:
- Create `docfx/tutorials/mod-from-template.md`, `docfx/how-to/set-up-ci-for-your-mod.md`
- Modify `README.md`, `docfx/index.md`, `docfx/*/index.md`, `docfx/*/toc.yml`, `docfx/tutorials/first-mod.md`, `docfx/how-to/publish-to-nexus.md`, `docfx/how-to/release.md`, stale-claim pages, `docfx/reference/status-and-known-issues.md`, `docfx/reference/post-release-gaps.md`, `CHANGELOG.md`, `PROGRESS.md`

## Execution waves

Wave 1, in parallel (different repos): Tasks 1-2 (template agent), Tasks 3-4 (docs agent, sequential: same files). Wave 2: Task 5 (game worker; needs Tasks 1-3). Wave 3: Task 6.

---

### Task 1: Generated CI, release workflow and scripts (template)

**Files:**
- Create: `MQDTemplate/.github/workflows/ci.yml`, `MQDTemplate/.github/workflows/release.yml`, `MQDTemplate/scripts/plugin-version.sh`, `MQDTemplate/scripts/check-tag-version.sh`
- Modify: `MQDTemplate/.template.config/template.json`

**Interfaces:**
- Consumes: nothing (existing `scripts/package.sh <version> <outdir>` and `MyMod.sln`).
- Produces: `scripts/plugin-version.sh` (no args; prints the `PluginVersion` value from `MyMod/Plugin.cs` to stdout, exit 1 with a message on stderr if not found); `scripts/check-tag-version.sh <tag>` (exit 0 when `<tag>` equals the plugin version; else exit 1 with `Tag '<tag>' does not match PluginVersion '<ver>' in MyMod/Plugin.cs (tags are X.Y.Z, no v prefix)`); `ci.yml` (triggers: push to `main`, `pull_request`, `workflow_dispatch`, `workflow_call`; uploads artifact named `package` holding `dist/*.zip`); `release.yml` (trigger: tag `?*.?*.?*` and `workflow_dispatch`).

**Security flag:** `none`

**Does NOT cover:** pre-release tags such as `1.0.0-beta.1` (they match the tag glob and are accepted only if `PluginVersion` is identical); Windows runners (generated CI is ubuntu only; the spec documents the one-line switch).

- [ ] **Step 1: Write the failing check.** In a scratch copy of the template, run `bash scripts/check-tag-version.sh 1.0.0`.
  Expected: FAIL, script missing.

- [ ] **Step 2: Write `scripts/plugin-version.sh`.** `set -euo pipefail`; extract the string in `public const string PluginVersion = "...";` from `MyMod/Plugin.cs` located relative to the script (`$(dirname "${BASH_SOURCE[0]}")/..`); use `grep -oP` or `sed`, whichever works in Git Bash and Ubuntu; error to stderr and exit 1 when empty.

- [ ] **Step 3: Write `scripts/check-tag-version.sh <tag>`** as specified in Interfaces, calling `plugin-version.sh`. Test: `bash scripts/check-tag-version.sh 1.0.0` exits 0; `1.0.1` and `v1.0.0` each exit 1 with the message naming both values.

- [ ] **Step 4: Write `ci.yml`.** Job `build` on `ubuntu-latest` with steps in this order: checkout; setup-dotnet `9.0.x` with `cache: true` and `cache-dependency-path: MyMod/MyMod.csproj`; `actions/cache@v4` on path `libs` with key `mqd-libs-${{ hashFiles('MyMod/MyMod.csproj') }}` (the version lives in the csproj, so any csproj change that bumps it busts the cache); `dotnet build MyMod.sln -c Release`; read version into `$GITHUB_OUTPUT` via `bash scripts/plugin-version.sh`; `bash scripts/package.sh "$VERSION" dist`; upload `dist/*.zip` as artifact `package` (`if-no-files-found: error`, 14 days). Top-level `permissions: contents: read`; `concurrency` cancels superseded PR runs.

- [ ] **Step 5: Write `release.yml`.** Triggers `push: tags: ['?*.?*.?*']` and `workflow_dispatch`. Job `check` (runs only on tag pushes): `bash scripts/check-tag-version.sh "$REF_NAME"` with `REF_NAME` passed through `env`, not interpolated into the script. Job `ci` needs `check`, `uses: ./.github/workflows/ci.yml` (on `workflow_dispatch` runs skip `check` via `if`, so `ci` must tolerate a skipped need: use `if: ${{ !failure() && !cancelled() }}`). Job `publish` needs `ci`, `permissions: contents: write`, only on tag refs: download artifact `package` into `dist`, then `ncipollo/release-action@v1` with `tag: ${{ github.ref_name }}`, `artifacts: "dist/*.zip"`, `generateReleaseNotes: true`. A dispatch run therefore ends with the zip as the `package` artifact and publishes nothing.

- [ ] **Step 6: Edit `template.json`.** Add to `sources[0].exclude`: `.github/modernize/**`, `.github/workflows/template-test.yml`, `scripts/check-template.sh`.

- [ ] **Step 7: Verify by scaffolding.** In `$env:TEMP\mqd-t1` (new empty folder; scripts in another folder): `dotnet new install C:\msys64\home\david\mqd_modding\MQDTemplate`, then `dotnet new mqd-mod --name Cool_Mod2 --guid com.test.coolmod2 --modDescription "Test mod."` and confirm: `.github/workflows/ci.yml` and `release.yml` exist; `template-test.yml`, `check-template.sh` and `modernize` do not; `grep -ri "MyMod" .` finds nothing (excluding `libs`, `bin`, `obj`); then run the CI commands by hand in order (`dotnet build Cool_Mod2.sln -c Release`, `bash scripts/package.sh $(bash scripts/plugin-version.sh) dist`) and check `dist/Cool_Mod2-1.0.0-BepInEx.zip` contains `BepInEx/plugins/Cool_Mod2/Cool_Mod2.dll`. Parse both YAML files with `python -c "import yaml,sys;yaml.safe_load(open(sys.argv[1]))"`. Finish with `dotnet new uninstall` of the template path.
  Expected: every check passes. If `.github` was not copied, record it and stop: report back, do not work around it.

- [ ] **Step 8: Linux build check (best effort).** Install a user-space SDK in WSL (`wsl -d Ubuntu-26.04`, `curl -sSL https://dot.net/v1/dotnet-install.sh | bash -s -- --channel 9.0 --install-dir ~/dotnet`), scaffold again inside WSL and run the same build and package commands. Record the result; if the SDK cannot install, say so in the report rather than skipping silently.

- [ ] **Step 9: Report** the exact files changed and results. No commit.

### Task 2: Template self-test workflow and README (template)

**Files:**
- Create: `MQDTemplate/.github/workflows/template-test.yml`, `MQDTemplate/scripts/check-template.sh`
- Modify: `MQDTemplate/README.md`

**Interfaces:**
- Consumes: Task 1's `ci.yml` and `release.yml` file names, `package` artifact name, `scripts/plugin-version.sh`, `scripts/check-tag-version.sh`; `package.sh <version> <outdir>`.
- Produces: `scripts/check-template.sh <scaffold-dir> <Name> <guid>` (exit 0 when all assertions hold; each failure prints one line and the script exits 1 at the end).

**Security flag:** `none`

**Does NOT cover:** running the generated `release.yml` end to end (needs a tag and write token; only its tag check script is tested).

- [ ] **Step 1: Write `scripts/check-template.sh`.** Assertions, in order: no file under `<scaffold-dir>` (excluding `bin`, `obj`, `libs`, `dist`) contains `MyMod` or `com.author.mymod`; `<scaffold-dir>/<Name>/Plugin.cs` contains the guid; `ci.yml` and `release.yml` exist in the scaffold and `template-test.yml` does not; the `MQDFrameworkVersion` in `<Name>/<Name>.csproj`, the `[BepInDependency("com.mqdframework.core", "x.y.z")]` version in `Plugin.cs` and the version in the `MQDFramework ... or later` line of `<Name>/README.md` are identical; `scripts/check-tag-version.sh` accepts the plugin version and rejects `v<version>`.
  Expected: run against the Task 1 scaffold: exit 0; run against a scaffold with `0.1.1` edited to `0.1.2` in the csproj only: exit 1 naming the mismatch.

- [ ] **Step 2: Write `template-test.yml`.** Triggers: push to `main`, `pull_request`, `workflow_dispatch`; `permissions: contents: read`. Matrix `os: [ubuntu-latest, windows-latest]`, `shell: bash` for all steps. Steps: checkout; setup-dotnet 9.0.x; `dotnet new install .`; `dotnet new mqd-mod --name Cool_Mod2 --guid com.test.coolmod2 --modDescription "Test mod." -o "$RUNNER_TEMP/scaffold"`; `bash scripts/check-template.sh "$RUNNER_TEMP/scaffold" Cool_Mod2 com.test.coolmod2`; in the scaffold `dotnet build Cool_Mod2.sln -c Release`, then `bash scripts/package.sh` with the plugin version, then assert the zip lists `BepInEx/plugins/Cool_Mod2/Cool_Mod2.dll` using `python -m zipfile -l`.

- [ ] **Step 3: Rewrite `README.md`** keeping all verified facts of the current file (parameters table, framework DLLs, deploy options, make-it-yours table) and restructuring for adopters: (1) one-paragraph "what you get"; (2) Quick start in three commands (install template, scaffold, build) with the prerequisite "public clone"; (3) "Run it in a game" with a two-line summary linking to the docs site pages (install framework, set up hot reload, mod-from-template tutorial `tutorials/mod-from-template.html`); (4) "Continuous integration" section: what `ci.yml` and `release.yml` do, the exact release steps (bump `PluginVersion`, commit, `git tag 1.0.1`, `git push origin 1.0.1`), where the zip appears, how to switch the runner to Windows, link to `how-to/set-up-ci-for-your-mod.html`; (5) "Update the framework version" (csproj property, `BepInDependency`, `MyMod/README.md` requirement line); (6) template structure tree updated for `.github/workflows` and the two scripts; (7) "Contribute to this template" (what `template-test.yml` checks, how to run `check-template.sh` locally). Remove duplicated how-to detail that the docs site owns (deploy folders stay: they are template-specific).

- [ ] **Step 4: Verify.** Run `check-template.sh` against a fresh scaffold (expected exit 0); markdown sanity: every relative link and URL in the README resolves (docs URLs may 404 until the docs deploy; list them in the report).

- [ ] **Step 5: Report** files changed and the outputs. No commit.

### Task 3: New adopter pages and landing pages (framework docs)

**Files:**
- Create: `MQDFramework/docfx/tutorials/mod-from-template.md`, `MQDFramework/docfx/how-to/set-up-ci-for-your-mod.md`
- Modify: `MQDFramework/README.md`, `MQDFramework/docfx/index.md`, `MQDFramework/docfx/{tutorials,how-to,reference,explanation}/index.md`, `MQDFramework/docfx/{tutorials,how-to}/toc.yml`, `MQDFramework/docfx/tutorials/first-mod.md`, `MQDFramework/docfx/how-to/publish-to-nexus.md`, `MQDFramework/docfx/how-to/release.md`

**Interfaces:**
- Consumes (facts from the spec and Task 1, fixed contract): template repo `https://github.com/OneAutumnMango/MQDTemplate`; `dotnet new mqd-mod --name X --guid G --modDescription D`; workflows `ci.yml`, `release.yml`; artifact `package`; zip `X-<version>-BepInEx.zip`; tag `X.Y.Z` equals `PluginVersion`.
- Produces: page paths `tutorials/mod-from-template.md` and `how-to/set-up-ci-for-your-mod.md` (Task 4 and Task 5 link to them); the audience headings "For mod makers" and "For framework contributors" used in all four section indexes.

**Security flag:** `none`

**Does NOT cover:** claims about in-game behaviour of the scaffolded mod; the tutorial states its in-game result only after Task 5 confirms it (Task 6 adds that).

- [ ] **Step 1: Baseline.** Run `dotnet build MQDFramework.sln -c Release`, `docfx metadata docfx/docfx.json`, `docfx build docfx/docfx.json --warningsAsErrors` from `MQDFramework`. Expected: pass; record any pre-existing warnings.

- [ ] **Step 2: Write `tutorials/mod-from-template.md`** (front matter `title: Make a mod from the template`). Sections: what you will have at the end; prerequisites (.NET SDK 9, git, a Unity Mono game with BepInEx 5 and the framework installed, link to `install-framework.md`); 1 install the template (`git clone`, `dotnet new install`); 2 scaffold (`dotnet new mqd-mod --name CoolMod --guid com.yourname.coolmod --modDescription "..."`); 3 build (`dotnet build -c Release`; expected output line `CoolMod -> ...\bin\Release\net472\CoolMod.dll`); 4 deploy with `-p:PluginsDeployDir=...` and see `CoolMod v1.0.0 ready.` in `BepInEx/LogOutput.log`; 5 open the overlay with F6; 6 next steps (links to write-a-module, set-up-hot-reload, set-up-ci-for-your-mod, publish-to-nexus). Each step has a checkable result.

- [ ] **Step 3: Write `how-to/set-up-ci-for-your-mod.md`** (`title: Set up CI and releases for your mod`). Sections: prerequisites (mod pushed to a GitHub repo); what `ci.yml` does and when it runs; where to download the zip (Actions run, artifact `package`); how to release (the four commands from Task 2's README, plus what `release.yml` checks and the error you get on mismatch); change the framework version (three places); switch to Windows runner; troubleshooting (download of framework DLLs fails: `MQDLibsDir`; tag rejected; Actions disabled on forks). Link to `publish-to-nexus.md` for the Nexus upload.

- [ ] **Step 4: Rework `publish-to-nexus.md`** so the page leads with the mod-maker case (upload the zip a template-made mod's release produced; layout `BepInEx/plugins/<Name>/<Name>.dll`; requirements BepInEx 5 and MQDFramework), and keep the framework's own upload as a clearly labelled second section. Keep every existing fact; keep the AI-disclosure and "no game files" checks.

- [ ] **Step 5: Landing pages.** `README.md` and `docfx/index.md`: order = "Make a mod" (three template commands and the tutorial link), "Learn the framework" (tutorials, how-to, reference, explanation), "Contribute to the framework" (build/test/format commands, link to `repository-layout.md` and `release.md`). Remove the sentence "nothing here has been verified in a running game yet"; replace with: `Verified in one Unity 2018.4 Mono game on 2026-12-08 (checks M1-M10); see [Status and known issues]`. Each section `index.md`: split its page list into "For mod makers" and "For framework contributors" (contributors: `release`, `publish-docs`, `run-unit-tests`, `run-manual-checks`, `deploy-automatically`, `repository-layout`; everything else for mod makers); add the two new pages. Update the two `toc.yml` files with the new pages, new tutorial first. `first-mod.md`: retitle intro to "from scratch", add a callout at the top pointing to the template tutorial, change nothing else. `release.md`: add a final checklist line "bump the framework version in `MQDTemplate` (csproj, `BepInDependency`, `MyMod/README.md`)".

- [ ] **Step 5b: Verify.** `docfx metadata` then `docfx build docfx/docfx.json --warningsAsErrors`. Expected: exit 0, no new warnings relative to Step 1. Also `grep -rn "nothing here has been verified" README.md docfx --include=*.md` finds nothing.

- [ ] **Step 6: Report** files changed. No commit.

### Task 4: Stale-claim sweep and consistency pass (framework docs)

**Files:**
- Modify: every `docfx/**/*.md` that matches the sweeps below (except generated `reference/api/**` and `_site/**`), `docfx/reference/status-and-known-issues.md`

**Interfaces:**
- Consumes: Task 3's page paths and headings; `docfx/reference/status-and-known-issues.md` as the single source of verification state.
- Produces: nothing later tasks rely on except the cleaned pages.

**Security flag:** `none`

**Does NOT cover:** rewriting content that is correct; reference pages' technical tables; generated API docs.

- [ ] **Step 1: Stale-claim sweep.** `grep -rniE "unverified|not been verified|has not been verified" docfx --include=*.md` (excluding `_site`, `reference/api`). For each hit decide against the status page: if the status page records the behaviour as PASS in game (M1-M10), delete the per-page disclaimer and keep one link to the status page; if still unverified (M11, M12, `ReflectionDumper` dumps, other games, `DeployToGame`), keep the claim but name the exact check or item. The `Unverified surface` section of the status page stays authoritative. Expected afterwards: remaining hits each name an item that the status page lists as `NOT RUN` or unverified.

- [ ] **Step 2: Version consistency.** `grep -rnE "0\.1\.[0-9]|0\.2\.[0-9]" docfx README.md --include=*.md`; every adopter-facing mention of the current framework version reads `0.1.1`; historical mentions (changelog, status history) stay.

- [ ] **Step 3: Structure consistency.** Every how-to page under `docfx/how-to` (except `index.md`) has a "Prerequisites" heading (or an explicit sentence that none are needed) and ends with a checkable result or "Next steps"; add what is missing without changing facts. Link text equals the target page's `title:` (list and fix mismatches). Shell blocks in how-to pages use fenced ```` ```powershell ```` for commands meant for Windows.

- [ ] **Step 4: Terminology.** `grep -rnEi "plugin" docfx/tutorials docfx/how-to` where "plugin" is used for a mod made with the framework: use "mod" unless the BepInEx plugin class or `BepInEx/plugins` is meant. Check "overlay entry", "section", "module", "patch context" against the glossary and fix drift.

- [ ] **Step 5: Verify.** Full docs build as in Task 3 Step 1. Expected: exit 0. Report counts: claims removed, claims kept (with reason), links fixed, pages given Prerequisites.

- [ ] **Step 6: Report** with a list of any factual doubt found (a statement that looked wrong but could not be checked). No commit.

### Task 5: Prove the template in MageQuit (game worker)

**Files:**
- Create: `MQDFramework/docs/plans/2026-12-08-magequit-walkthrough-report.md` (findings); scratch work under `C:\Users\david\AppData\Local\Temp\claude\s\429617598870\scratchpad`
- Modify: nothing in the repos (findings only)

**Interfaces:**
- Consumes: finished Tasks 1-3 (template with CI, `tutorials/mod-from-template.md`, `how-to/install-framework.md`, `how-to/set-up-hot-reload.md`, `how-to/run-manual-checks.md` M1, M2, M11); the `universal-modder:game-automation` skill for launching, window capture and killing by PID.
- Produces: the report file with, per step, PASS/FAIL, the log lines seen, a screenshot path for the overlay, the real `Application.version` string, M11 result, and a list titled "Doc and template defects" (each: file, what was wrong, suggested fix).

**Security flag:** `none`

**Does NOT cover:** MageQuit gameplay behaviour; other mods in its `BepInEx/plugins` (they must stay unchanged); multiplayer.

- [ ] **Step 1: Make a game copy.** Copy `C:\Program Files (x86)\Steam\steamapps\common\MageQuit` to `<scratchpad>\MageQuitCopy` (1.1 GB, 45 GB free). Confirm `steam_appid.txt` is in the copy. Try launching `MageQuit.exe` from the copy windowed; if it does not run (Steam check), fall back to the real install with the Global Constraints backup and restore, and say so in the report.

- [ ] **Step 2: Follow the docs as an adopter, literally.** From `install-framework.md` install the framework release zip `0.1.1` into the game folder (download the zip from the GitHub release into its own empty folder; list its contents first and confirm it holds only `BepInEx/plugins/MQDFramework/*` and `LICENSE`). Then `tutorials/mod-from-template.md`: install the template from `C:\msys64\home\david\mqd_modding\MQDTemplate`, scaffold `MageProbe` with a real GUID, build, deploy with `-p:PluginsDeployDir`.

- [ ] **Step 3: Launch and verify.** Expected log lines in `BepInEx/LogOutput.log`: `MQDFramework 0.1.1 loaded`, a `Game version ..., Unity 2018.4.0f1` line, `MageProbe v1.0.0 ready.`. Press F6 (game-automation skill) and capture a screenshot showing the "MageProbe" section. Check the existing MageQuit mods in `plugins` did not break the load (note any exceptions in the log that name them).

- [ ] **Step 4: Game version check (M11).** Set `ExpectedGameVersion` to the observed `Application.version`, rebuild, relaunch: no mismatch warning. Set it to `0.0.0`: exactly one warning naming both values. Record both.

- [ ] **Step 5: Hot reload.** Follow `set-up-hot-reload.md` with ScriptEngine (download the release the docs name into its own folder; record its version): deploy with `-p:ScriptsDeployDir`, rebuild twice while the game runs, confirm one "MageProbe" section after each reload and no exceptions. If ScriptEngine cannot be obtained, mark this step `NOT RUN` with the reason.

- [ ] **Step 6: Clean up.** Kill the game by PID; if the real install was touched, restore `BepInEx/plugins` and `BepInEx/config` from the backup and diff to confirm identical. Leave the copy in the scratchpad.

- [ ] **Step 7: Write the report** at the path in Files, including the defects list. Be strict: every point where an adopter would have been stuck, mis-led or had to guess is a defect.

### Task 6: Apply findings, record status, final verification

**Files:**
- Modify: files named in Task 5's defects list; `docfx/reference/status-and-known-issues.md`, `docfx/reference/post-release-gaps.md`, `docfx/tutorials/mod-from-template.md`, `CHANGELOG.md`, `PROGRESS.md`; template files if the defects name them
- Test: the full verification block below

**Interfaces:**
- Consumes: Task 5's report; Tasks 1-4 outputs.
- Produces: nothing.

**Security flag:** `none`

**Does NOT cover:** framework code bugs found by the walkthrough (recorded as known issues, not fixed).

- [ ] **Step 1: Fix each defect** from the report in the file it names. Defects naming template files go to `MQDTemplate`; re-run `scripts/check-template.sh` after.

- [ ] **Step 2: Record results.** Status page: add the MageQuit run (date 2026-12-08, game, BepInEx and ScriptEngine versions, M1/M2/M11 results, hot reload result, the observed `Application.version`), update the "Run in a game" paragraph to say two games ran it, mark M11 `PASS` or `FAIL`, leave M12 `NOT RUN`. `post-release-gaps.md`: drop or amend the rows the run settled (for example "Unity version and runtime profile unknown" is not MQD-specific and stays). `mod-from-template.md`: add the in-game result sentence it was waiting for. `CHANGELOG.md` Unreleased: Added (template tutorial, CI how-to), Changed (docs restructured for mod makers; Nexus how-to covers mods). `PROGRESS.md`: add item 11 for this work.

- [ ] **Step 3: Final verification.** From `MQDFramework`: `dotnet build MQDFramework.sln -c Release`; `dotnet test tests/MQDFramework.Tests -c Release`; `dotnet format MQDFramework.sln --verify-no-changes --severity warn`; `docfx metadata docfx/docfx.json`; `docfx build docfx/docfx.json --warningsAsErrors`. From a fresh scaffold of the template: `scripts/check-template.sh` exit 0 and the build and package commands pass. Expected: all exit 0. Also grep both repos for `TBD|TODO|PLACEHOLDER` introduced by this work (the scaffolded `MyMod/README.md` placeholders are intentional and stay).

- [ ] **Step 4: Review.** Dispatch one reviewer subagent over both repos' diffs against the spec; fix confirmed findings.

- [ ] **Step 5: Report to the user** (no commit): what changed per repo, what was verified and how, what could not be (GitHub Actions has not run; the workflows were exercised command by command locally and in WSL if available), the private-template-repo prerequisite, and the diffs' location for review.

---

## Self-review notes

- Spec coverage: A (Tasks 1-2), B items 1-7 (Tasks 3, 4, 6), C (Task 5), non-goals honoured (no commit, no lint gate, no NuGet).
- Interfaces: Task 2 consumes names produced in Task 1 (`ci.yml`, `release.yml`, artifact `package`, the two scripts); Task 3 consumes the same contract from the spec; Task 5 consumes Task 3 page paths; Task 6 consumes Task 5's report. Names match.
- Proportion: workflows are described by decisions, not full YAML; content steps carry exact structure where prose is the deliverable.
