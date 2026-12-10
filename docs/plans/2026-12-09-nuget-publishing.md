# NuGet Publishing Implementation Plan (Phase 2)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers-optimized:subagent-driven-development (recommended) or superpowers-optimized:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Amendment 2026-12-10 (Task 12):** the framework package ID is `MQDModding.MQDFramework` (user decision; the template package ID is `MQDModding.MQDTemplate`). Only the NuGet package ID changed: the assemblies, plugin, namespaces, repository and `<Reference Include="MQDFramework">` keep the name `MQDFramework`. Task text below that says package ID `MQDFramework`, `MQDFramework.<version>.nupkg` or `MQDFramework.nuspec` is superseded by this note; the Release runbook is current.

**Goal:** Publish the framework (compile-time reference only) and the `mqd-mod` template to nuget.org, and make the template reference the framework through `PackageReference`, with every workflow written and rehearsed locally but nothing pushed, tagged or published until the user approves.

**Architecture:** A packaging-only project in the framework repo (`src/MQDFramework.Package`) wraps the already-built Release DLLs and XML docs into a `ref/net472` package with no dependencies, so nothing is copied into a mod's output and a mod's own BepInEx, HarmonyX and `UnityEngine.Modules` versions never clash. `release.yml` gains a `nuget` job that packs, checks and (tag + secret only) pushes. The template repo gains a `pack/` project (template package `MQDModding.MQDTemplate`, version from MinVer and the `X.Y.Z` tag), a `publish.yml` that runs the snapshot tests first, and its mod csproj swaps the `FetchMQDFramework` download for a `PackageReference` (the `MQDLibsDir` local override stays).

**Tech Stack:** MSBuild/NuGet pack, `dotnet new` template packs, MinVer 6.x, GitHub Actions, bash + python zipfile checks (no new test framework in the framework repo), xunit snapshot tests in the template repo.

**Spec:** `docs/specs/2026-12-08-peakmodding-ideas-design.md` (Phase 2, items 1-5, and the failure-mode table). Plan conflicts resolve against the spec.

**Assumptions:**
- Assumes the first NuGet framework release is **`0.2.0`** (plain `X.Y.Z`, no prerelease suffix): it is the first version with the NuGet package and the template pins it. Will NOT work as written if the user picks another version: change the one constant named in Task 3 and Task 5.
- Assumes package IDs `MQDModding.MQDFramework` (amended from `MQDFramework`, Task 12) and `MQDModding.MQDTemplate` are free or reserved by the user. Will NOT work if either is taken: both IDs live in exactly one csproj each (Task 1, Task 6) plus the docs.
- Assumes **NuGet trusted publishing** (OIDC; user decision 2026-12-09, no long-lived API key anywhere): a repository secret `NUGET_USER` (the nuget.org profile name, not the email), a GitHub environment named `nuget` in each repo, and a trusted publishing policy per repo on nuget.org (owner `OneAutumnMango`; repository `MQDFramework` / `MQDTemplate`; workflow file name `release.yml` / `publish.yml`; environment `nuget`). Without `NUGET_USER` the workflows pack, check and upload the `.nupkg` as an artifact and skip the push. Will NOT work if the push step is moved to a different workflow file than the one named in the policy (the policy matches the workflow file name).
- Assumes the author/owner shown on packages is `OneAutumnMango`, licence MIT (framework `LICENSE` file exists; the template repo gets a copy in Task 6, copyright line identical to the framework's: `Copyright (c) 2026 MQDFramework contributors`).
- Assumes `dotnet pack` for the template runs on a full git clone (MinVer needs tags and history: `fetch-depth: 0`). Will NOT work on a shallow checkout.
- Assumes nothing is pushed, tagged or published by any task. Pushing and tagging happen only in the **Release runbook** at the end, each step after explicit user approval.

## Global Constraints

- Tags are `X.Y.Z`, no `v` prefix (framework `release.yml` trigger `?*.?*.?*`; MinVer `MinVerTagPrefix` stays empty).
- `src/MQDFramework.Core` stays free of Unity, BepInEx and Harmony; the framework package has **no nuspec dependencies** (spec).
- Framework package contents: net472 `MQDFramework.dll`, `MQDFramework.Core.dll` and their XML docs, as compile-time reference only (spec).
- Mod target `net472`; SDK floor 9 (`global.json` rollForward latestMajor); template CSharpier pinned 1.3.0; scaffold must build with 0 warnings and 0 errors in Release and pass `dotnet csharpier check .`.
- No game files, game-specific code or game DLLs in either repo, any scaffold, zip or nupkg.
- Framework lint: `dotnet format MQDFramework.sln --verify-no-changes --severity warn` must stay clean; public API has XML doc comments.
- Docs: `docfx build docfx/docfx.json --warningsAsErrors` exits 0 and `bash scripts/check-docs-theme.sh docfx/_site` prints OK after docs edits.
- A global template `MQD-template` with the short name `mqd-mod` is installed on this machine: every `dotnet new` install/scaffold uses `--debug:custom-hive <tempdir>`; never touch the global install.
- Local game folder for GameDir checks (read-only): `C:\Program Files (x86)\Steam\steamapps\common\MageQuit`.
- Commits: framework repo on `main` (work in the working tree, one commit per task unless noted); template repo on a new branch `nuget-publishing` cut from `main`. Commit messages end with `Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>`. **Never** `git push`, `git tag`, or `dotnet nuget push` in any task.
- No long-lived NuGet API key: pushes use `NuGet/login@v1` (OIDC, one-hour temporary key). The `id-token: write` permission is granted only to the push job, which runs no build or repository code; the pack/check job has `contents: read` only.
- Workflow secrets (`NUGET_USER`) are never echoed or written into files; secrets are not used inside `if:` expressions (a job output carries the yes/no).

## Review Focus

- The nupkg lists a dependency, or the DLLs sit in `lib/` so they get copied into a mod's output: Task 1 asserts no `<dependency` in the nuspec, files only under `ref/net472`, and a consumer build whose `bin` holds no `MQDFramework*.dll`.
- Packaging a build that is stale or missing (pack runs before Release build): Task 1's project fails with a message naming the missing DLL instead of packing an empty package.
- Tag and package version disagree (`release.yml` pushes `0.2.0` but the plugin says `0.1.2`): Task 2's `nuget` job runs `check-tag-version.sh` first and `check-nuget-package.sh <nupkg> <version>` verifies the nuspec version; Task 6/7 do the same for the template with MinVer.
- Push without trusted-publishing set up, or a duplicate push on a re-run: Task 2 and Task 7 skip the push when `NUGET_USER` is empty and pass `--skip-duplicate`; a manual (`workflow_dispatch`) run never pushes.
- Trusted publishing details the Microsoft page does not settle (a tag-triggered run, a first publish of a brand-new package ID, the `nuget` environment name matching the policy): not testable offline; the runbook names them as first-release checks and gives the fallback.
- The template package ships repo-only files (`tests/`, `.superpowers/`, `libs/`, `pack/`, check scripts, `template-test.yml`) or scaffolds differently from the source install: Task 6's check compares the file list of a scaffold made from the nupkg with the Default snapshot.
- The template CI fails on GitHub until the framework package exists on nuget.org: the Release runbook orders framework publish before any template push, and Task 4 verifies against a local feed through `RestoreAdditionalProjectSources`.

---

## File Structure

Framework repo (`C:\msys64\home\david\mqd_modding\MQDFramework`):
- Create `src/MQDFramework.Package/MQDFramework.Package.csproj`: packs the built DLLs/XML as `ref/net472`; not in the `.sln`.
- Create `scripts/check-nuget-package.sh`: structural check of a framework `.nupkg`.
- Create `scripts/check-nuget-consumer.sh`: builds a throwaway net472 project that references the package from a local feed.
- Modify `.github/workflows/release.yml`: `nuget` job.
- Modify `src/MQDFramework/FrameworkPlugin.cs`, `CHANGELOG.md`, adopter docs under `docfx/`, `docfx/reference/post-release-gaps.md`, `docfx/reference/repository-layout.md`, `README.md` (as needed): version and docs.
- Create `docfx/how-to/reference-the-framework-from-nuget.md`, `docfx/how-to/install-the-template-from-nuget.md`.

Template repo (`C:\msys64\home\david\mqd_modding\MQDTemplate`):
- Modify `MyMod/MyMod.csproj`, `MyMod/README.md`, `MyMod/Plugin.cs`, `.github/workflows/ci.yml`, `README.md`, `.gitignore`: `PackageReference` instead of download.
- Create `pack/MQDModding.MQDTemplate.csproj`, `pack/Directory.Build.props`, `LICENSE`: the template package.
- Create `scripts/check-template-package.sh`: structural + scaffold-equivalence check of the template `.nupkg`.
- Create `.github/workflows/publish.yml`; modify `.github/workflows/template-test.yml` (adds `workflow_call` and a `package` job).
- Modify `.template.config/template.json` (excludes `pack/**`, `LICENSE`), `tests/Template.Tests/TemplateSnapshotTests.cs` (repo-only-file assertion), snapshot folders (csproj, ci.yml, .gitignore change).

---

### Task 1: Framework package project and package checks

**Files:**
- Create: `src/MQDFramework.Package/MQDFramework.Package.csproj`
- Create: `scripts/check-nuget-package.sh`
- Create: `scripts/check-nuget-consumer.sh`

**Interfaces:**
- Consumes: the Release build output `src/MQDFramework/bin/Release/net472/{MQDFramework.dll,MQDFramework.Core.dll,MQDFramework.xml,MQDFramework.Core.xml}` (the same four files `scripts/package.sh` reads); `LICENSE` and `README.md` at the repo root.
- Produces:
  - Package ID `MQDFramework`; command `dotnet pack src/MQDFramework.Package -c Release -p:PackageVersion=<version> -o <outdir>` writes `<outdir>/MQDFramework.<version>.nupkg` (no `.snupkg`).
  - `bash scripts/check-nuget-package.sh <nupkg> <version>` exits 0 and prints `OK: ...`, else prints one `FAIL: ...` line per problem and exits 1.
  - `bash scripts/check-nuget-consumer.sh <feed-dir> <version>` exits 0 and prints `OK: ...` when a throwaway net472 library referencing `MQDFramework <version>` from `<feed-dir>` builds and its output folder holds no `MQDFramework*.dll`; else `FAIL: ...` and exit 1.

**Security flag:** `none`

**Does NOT cover:** the `Version` value (always passed by the caller via `-p:PackageVersion`; the project has no default beyond `0.0.0`); pushing; symbol packages; the netstandard2.0 build of Core (it is not shipped, mods are net472).

- [x] **Step 1: Write the failing checks**

Write `scripts/check-nuget-package.sh` first (python3/python `zipfile` like `scripts/package.sh`; `set -uo pipefail`; collect failures, exit 1 at the end). Assertions, in order, each a `FAIL:` line when violated:
1. `<nupkg>` exists and is a zip.
2. The entry names are exactly: `MQDFramework.nuspec`, `[Content_Types].xml`, `_rels/.rels`, one `package/services/metadata/core-properties/*.psmdcp`, `LICENSE`, `README.md`, `ref/net472/MQDFramework.dll`, `ref/net472/MQDFramework.Core.dll`, `ref/net472/MQDFramework.xml`, `ref/net472/MQDFramework.Core.xml`. Nothing under `lib/`, `build/`, `contentFiles/`, `runtimes/`; no `.pdb`; no other file.
3. The nuspec has `<id>MQDFramework</id>`, `<version><version></version>` equal to the argument, **no `<dependency` and no `<dependencies` element**, `<license type="file">LICENSE</license>`, `<readme>README.md</readme>`, a `<repository` element whose `url` is `https://github.com/OneAutumnMango/MQDFramework`, and `<authors>OneAutumnMango</authors>`.

Write `scripts/check-nuget-consumer.sh`: create a temp dir (`mktemp -d`, removed by `trap`), write `NuGet.config` with source `<feed-dir>` plus `https://api.nuget.org/v3/index.json` (`<clear />` first), and a `Probe.csproj` (net472, `Microsoft.NETFramework.ReferenceAssemblies` 1.0.3 PrivateAssets all, `BepInEx.Core` 5.4.21 and `UnityEngine.Modules` 2018.4.0 with `PrivateAssets="all" ExcludeAssets="runtime"`, and `<PackageReference Include="MQDFramework" Version="<version>" />`) with one source file `Probe.cs` that uses `typeof(MQDFramework.FrameworkPlugin)` and `typeof(MQDFramework.Modding.ModManager)`. Run `dotnet build -c Release`; assert exit 0, and that `bin/Release/net472` contains no file matching `MQDFramework*.dll`.

Run both scripts against nothing yet (no project): Run `bash scripts/check-nuget-package.sh /nonexistent.nupkg 0.2.0`
Expected: prints `FAIL:` and exits 1.

- [x] **Step 2: Run to verify the failure is real**

Run: `dotnet build MQDFramework.sln -c Release` then `dotnet pack src/MQDFramework.Package -c Release -p:PackageVersion=0.2.0 -o $TMP/feed` (project does not exist yet)
Expected: FAIL ("MSB1009: Project file does not exist").

- [x] **Step 3: Implement `src/MQDFramework.Package/MQDFramework.Package.csproj`**

A project with no compile items: `TargetFramework` `netstandard2.0` (only so restore/pack have a TFM on any OS; nothing is compiled), `EnableDefaultCompileItems=false`, `IncludeBuildOutput=false`, `GenerateAssemblyInfo=false`, `SuppressDependenciesWhenPacking=true`, `DevelopmentDependency` unset, `NoWarn` `NU5128;NU5131` (ref assets with no matching dependency group), `PackageId` `MQDFramework`, `PackageVersion` defaults to `0.0.0` (`Condition="'$(PackageVersion)' == ''"`), `Authors` `OneAutumnMango`, `Description` one sentence ("Compile-time reference to the MQDFramework BepInEx 5 plugin and its Core library; the plugin itself ships through the GitHub and Nexus release."), `PackageTags` `bepinex;unity;modding`, `PackageLicenseFile` `LICENSE`, `PackageReadmeFile` `README.md`, `RepositoryUrl` `https://github.com/OneAutumnMango/MQDFramework`, `RepositoryType` `git`. Pack items (`Pack="true"`): the four files from `..\MQDFramework\bin\$(Configuration)\net472\` with `PackagePath="ref/net472"`, and `..\..\LICENSE` and `..\..\README.md` with `PackagePath="/"`. A `BeforeTargets="_GetPackageFiles;GenerateNuspec"` target with one `<Error>` per missing DLL/XML naming the file and saying to run `dotnet build MQDFramework.sln -c Release` first. The project is **not** added to `MQDFramework.sln` (so CI build/lint are unchanged).

- [x] **Step 4: Run the checks to verify they pass**

Run:
```bash
dotnet build MQDFramework.sln -c Release
dotnet pack src/MQDFramework.Package -c Release -p:PackageVersion=0.2.0 -o "$TMP/feed"
bash scripts/check-nuget-package.sh "$TMP/feed/MQDFramework.0.2.0.nupkg" 0.2.0
bash scripts/check-nuget-consumer.sh "$TMP/feed" 0.2.0
```
Expected: pack exits 0 with no warnings; both checks print `OK`. Then sabotage once and confirm the check catches it: delete `src/MQDFramework/bin/Release/net472/MQDFramework.xml` and re-pack: Expected: pack fails naming the missing file; rebuild. Also run `dotnet format MQDFramework.sln --verify-no-changes --severity warn` (exit 0).

- [x] **Step 5: Commit**

```bash
git add src/MQDFramework.Package scripts/check-nuget-package.sh scripts/check-nuget-consumer.sh
git commit -m "Add the MQDFramework compile-time NuGet package project and its checks"
```

---

### Task 2: `release.yml` builds, checks and (secret + tag only) pushes the package

**Files:**
- Modify: `.github/workflows/release.yml`

**Interfaces:**
- Consumes: `scripts/check-tag-version.sh <tag>`; `dotnet pack src/MQDFramework.Package -c Release -p:PackageVersion=<v> -o <dir>`; `scripts/check-nuget-package.sh <nupkg> <version>`; `scripts/check-nuget-consumer.sh <feed-dir> <version>`; the `build-output` artifact produced by `ci.yml`.
- Produces: jobs `nuget` (pack and check; output `push`) and `nuget-push` (OIDC login and push) in `release.yml`; repository secret name `NUGET_USER`; GitHub environment name `nuget`; the `.nupkg` is uploaded as the `nuget-package` workflow artifact on every run.

**Security flag:** `security` (handles publishing rights: OIDC token and a temporary NuGet key).

**Does NOT cover:** any run on GitHub (nothing is pushed); an API-key fallback (none exists by design); publishing on `workflow_dispatch` (a manual run never pushes); a prerelease/stable distinction.

- [x] **Step 1: Write the failing check**

No new script (PyYAML is unavailable here), so assert with `grep` after the edit: `grep -c "dotnet nuget push" .github/workflows/release.yml` is 1; `grep -c "NuGet/login@v1" .github/workflows/release.yml` is 1; the `nuget-push` job has `if:` containing `startsWith(github.ref, 'refs/tags/')` and `needs.nuget.outputs.push == 'true'`, `environment: nuget`, `permissions:` with `id-token: write` and `contents: read`; `id-token` appears nowhere else in the file; `--skip-duplicate` is present; no `secrets.` reference inside an `if:` line or a `run:` block; `NUGET_USER` is read only through `${{ secrets.NUGET_USER }}` on an `env:` mapping or the `user:` input; the string `NUGET_API_KEY` appears only as the login step output `steps.login.outputs.NUGET_API_KEY`.
Run now: `grep -c "dotnet nuget push" .github/workflows/release.yml`
Expected: `0` (fails the assertion).

- [x] **Step 2: Run to verify it fails**

Same command. Expected: `0`.

- [x] **Step 3: Implement the `nuget` job in `.github/workflows/release.yml`**

Add job `nuget` with `needs: ci`, `runs-on: ubuntu-latest` (the Windows build artifact holds the DLLs; packing is OS-independent), `permissions: contents: read`, and `outputs: push: ${{ steps.gate.outputs.push }}`. Steps: checkout; `actions/setup-dotnet@v4` 9.0.x; download the `build-output` artifact into `.`; read the plugin version exactly as the `package` job does (copy that step's logic into this job; no shared workflow); on tag runs `bash scripts/check-tag-version.sh "$REF_NAME"`; `dotnet pack src/MQDFramework.Package -c Release -p:PackageVersion="$VERSION" -o nupkg`; `bash scripts/check-nuget-package.sh nupkg/MQDFramework.$VERSION.nupkg "$VERSION"`; `bash scripts/check-nuget-consumer.sh nupkg "$VERSION"`; `actions/upload-artifact@v4` name `nuget-package` path `nupkg/*.nupkg`; then a step `id: gate` with `env: NUGET_USER: ${{ secrets.NUGET_USER }}` that writes `push=true` to `$GITHUB_OUTPUT` when the ref is a tag and `NUGET_USER` is non-empty, else `push=false`, and on a tag run with an empty `NUGET_USER` prints `::warning::NUGET_USER is not set; the package was built and checked but not pushed.`
Add job `nuget-push`: `needs: nuget`, `if: startsWith(github.ref, 'refs/tags/') && needs.nuget.outputs.push == 'true'`, `runs-on: ubuntu-latest`, `environment: nuget`, `permissions:` `id-token: write` and `contents: read`. Steps: `actions/setup-dotnet@v4` 9.0.x; `actions/download-artifact@v4` name `nuget-package` path `nupkg`; `NuGet/login@v1` with `id: login` and `user: ${{ secrets.NUGET_USER }}` (request the key in this job, right before pushing: it lives one hour); `dotnet nuget push nupkg/*.nupkg --api-key "$NUGET_API_KEY" --source https://api.nuget.org/v3/index.json --skip-duplicate` with step `env: NUGET_API_KEY: ${{ steps.login.outputs.NUGET_API_KEY }}`. The job checks out no code and runs no repository scripts. In the `package` job, no change; the nupkg is not attached to the GitHub release (nuget.org is its home).

- [x] **Step 4: Run to verify it passes**

Run: `grep -c "dotnet nuget push" .github/workflows/release.yml` (expect `1`) and re-run the other `grep` assertions from Step 1 (each expected true). Then rehearse the job's commands locally (the job body, minus upload and push) with version `0.2.0` after Task 3's version bump, or with a throwaway `-p:PackageVersion=0.0.1` now: pack, `check-nuget-package.sh`, `check-nuget-consumer.sh` exit 0. Confirm no `${{ secrets` appears inside any `run:` block.

- [x] **Step 5: Commit**

```bash
git add .github/workflows/release.yml
git commit -m "release.yml: pack, check and (tag + secret only) push the NuGet package"
```

---

### Task 3: Version 0.2.0, changelog and framework docs

**Files:**
- Modify: `src/MQDFramework/FrameworkPlugin.cs` (the `[BepInPlugin]` version string `0.1.2` becomes `0.2.0`)
- Modify: `CHANGELOG.md`
- Modify: `docfx/how-to/release.md`, `docfx/how-to/add-an-overlay-section.md` (the line "The framework is not on NuGet"), `docfx/how-to/install-framework.md`, `docfx/reference/post-release-gaps.md` (row "NuGet package for Core" moves from open to done), `docfx/reference/repository-layout.md` (new `src/MQDFramework.Package` and the two new scripts), `docfx/reference/status-and-known-issues.md` (NuGet package and `release.yml` `nuget` job: written, not yet run on GitHub), `docfx/how-to/toc.yml`
- Create: `docfx/how-to/reference-the-framework-from-nuget.md`
- Modify: every adopter-doc mention of framework `0.1.2` that means "the version a new mod builds against" (12 occurrences under `docfx/`; leave historical mentions such as changelog entries and "the release workflow has run for the tags 0.1.0, 0.1.1 and 0.1.2")

**Interfaces:**
- Consumes: package ID `MQDFramework`, the `nuget` and `nuget-push` jobs, `NUGET_USER` and the `nuget` environment from Task 2; scripts from Task 1.
- Produces: framework version `0.2.0` everywhere the framework itself declares it; a how-to page named `reference-the-framework-from-nuget.md` that Task 8 links to.

**Security flag:** `none`

**Does NOT cover:** bumping the template (Task 4); the template NuGet how-to (Task 8); Phase 3 changelog entries.

- [x] **Step 1: Write the failing check**

Run: `bash scripts/check-tag-version.sh 0.2.0`
Expected: FAIL (`Tag (0.2.0) does not match FrameworkPlugin version (0.1.2)`).

- [x] **Step 2: Confirm the failure**

Same command; exit code 1.

- [x] **Step 3: Implement**

- `FrameworkPlugin.cs`: version `0.2.0`. `CHANGELOG.md` under `## [Unreleased]` becomes `## [0.2.0] - <date of the release, filled by the user at tag time: write 2026-12-09 now and say in the report that the date must be checked at release>`, with `### Added`: "NuGet package `MQDFramework` (compile-time reference only: `ref/net472` DLLs and XML docs, no dependencies); `release.yml` packs it, checks it and pushes it through NuGet trusted publishing when `NUGET_USER` is set." and "Scripts `check-nuget-package.sh` and `check-nuget-consumer.sh`." Keep an empty `## [Unreleased]` above it.
- New how-to `reference-the-framework-from-nuget.md` (frontmatter `title:` like its neighbours; sections: When to use it; the `PackageReference` line `<PackageReference Include="MQDFramework" Version="0.2.0" />`; why the package adds nothing to your output (`ref/` assets, no dependencies; BepInEx loads the runtime DLLs from `BepInEx/plugins/MQDFramework/`); the local override: a folder of DLLs through `MQDLibsDir` in the template; offline/local feed: `dotnet pack` output + `RestoreAdditionalProjectSources`). Add it to `docfx/how-to/toc.yml` and the how-to index.
- `release.md`: extend the Steps list: after the tag push, the `nuget` job packs and checks the package, and the `nuget-push` job pushes it through NuGet trusted publishing when the `NUGET_USER` repository secret is set (otherwise a warning); add a "NuGet" prerequisite (nuget.org account, a trusted publishing policy for this repo: owner `OneAutumnMango`, repository `MQDFramework`, workflow file `release.yml`, environment `nuget`; the `NUGET_USER` secret; the `nuget` GitHub environment), and a one-line explanation that no API key is stored; add a manual-run note (the `nuget-package` artifact); add `check-nuget-package.sh` to the preview section; replace the "bump MQDTemplate" step's wording with: "bump the template: `MQDFrameworkVersion`, `[BepInDependency]` and the mod README, then release the template (see the template README)".
- Other docs: replace "The framework is not on NuGet; use the loose DLLs..." with the package reference line and a pointer to the new how-to (keep the loose-DLL option for offline use); `post-release-gaps.md` NuGet row done with "Done in 0.2.0".
- Run `bash scripts/check-tag-version.sh 0.2.0` (must now pass).

- [x] **Step 4: Verify**

Run:
```bash
bash scripts/check-tag-version.sh 0.2.0
dotnet build MQDFramework.sln -c Release
dotnet test tests/MQDFramework.Tests -c Release --no-build
dotnet format MQDFramework.sln --verify-no-changes --severity warn
docfx metadata docfx/docfx.json
docfx build docfx/docfx.json --warningsAsErrors
bash scripts/check-docs-theme.sh docfx/_site
grep -rn "0\.1\.2" docfx --include=*.md | grep -v _site
```
Expected: all exit 0 (metadata has the one known Core project-reference warning); the last grep lists only deliberate historical mentions (name each in the report).

- [x] **Step 5: Commit**

```bash
git add src/MQDFramework/FrameworkPlugin.cs CHANGELOG.md docfx
git commit -m "Version 0.2.0: NuGet package docs, release how-to and changelog"
```

---

### Task 4: Template references the framework through `PackageReference`

Work in `C:\msys64\home\david\mqd_modding\MQDTemplate` on a new branch: `git checkout -b nuget-publishing main`.

**Files:**
- Modify: `MyMod/MyMod.csproj`, `MyMod/README.md`, `MyMod/Plugin.cs`, `.github/workflows/ci.yml`, `.gitignore`, `README.md`, `scripts/check-template.sh` (only if its version extraction no longer matches), `tests/Template.Tests/Snapshots/**` (re-accepted)

**Interfaces:**
- Consumes: the local feed from Task 1 holding `MQDFramework.0.2.0.nupkg` (`$TMP/feed`).
- Produces:
  - MSBuild property `MQDFrameworkVersion` (kept; default `0.2.0`) used as `<PackageReference Include="MQDFramework" Version="$(MQDFrameworkVersion)" ExcludeAssets="runtime" />` when `MQDLibsDir` is empty;
  - `MQDLibsDir` is empty by default; when set (command line or `Config.Build.user.props`) the build uses `<Reference ... HintPath="$(MQDLibsDir)MQDFramework.dll" Private="false">` (and the `.Core` one) instead, exactly as today;
  - the `FetchMQDFramework` target and the `libs/` download are removed;
  - `[BepInDependency("com.mqdframework.core", "0.2.0")]` in `MyMod/Plugin.cs`, and the mod README line `MQDFramework 0.2.0 or later`, agree with `MQDFrameworkVersion` (checked by `check-template.sh`, unchanged contract: `bash scripts/check-template.sh <scaffold-dir> <Name>`).

**Security flag:** `none`

**Does NOT cover:** publishing; the template package (Task 6); `--library` packing behaviour (a `--library` mod's own nupkg must still carry no dependency on MQDFramework: verified in Step 4).

- [x] **Step 1: Write the failing tests**

Edit `scripts/check-game-refs.sh`? No: add to the snapshot test side. In `tests/Template.Tests/TemplateSnapshotTests.cs` add a `[Fact] ScaffoldReferencesFrameworkThroughPackage` using the same verifier pattern as `ScaffoldContainsNoRepoOnlyFiles` (custom directory verifier, `--name PkgRefTest`, default args) asserting on `PkgRefTest/PkgRefTest.csproj` text: contains `<PackageReference Include="MQDFramework"` (whitespace-insensitive after CSharpier reformatting: normalise runs of whitespace to one space before asserting `Include="MQDFramework" Version="$(MQDFrameworkVersion)"`), contains no `FetchMQDFramework`, no `DownloadFile`, and still contains `HintPath>$(MQDLibsDir)MQDFramework.dll`.
Run: `dotnet test tests/Template.Tests -c Release --filter ScaffoldReferencesFrameworkThroughPackage`
Expected: FAIL (csproj still has `FetchMQDFramework`).

- [x] **Step 2: Confirm**

Same command. Expected: FAIL on the `FetchMQDFramework` assertion.

- [x] **Step 3: Implement**

In `MyMod/MyMod.csproj`:
- `MQDFrameworkVersion` default `0.2.0`; remove the default `MQDLibsDir` value (leave the property unset so `Config.Build.user.props` or `-p:MQDLibsDir=` can set it); update the explanatory comment (inside the existing `!no-tutorial` conditional blocks, keeping `<!--#if/#endif-->` balanced) to say the framework comes from NuGet and `MQDLibsDir` points at a folder of loose DLLs instead.
- Replace the unconditional `<Reference Include="MQDFramework">`/`MQDFramework.Core` ItemGroup with two ItemGroups: one with `Condition="'$(MQDLibsDir)' == ''"` holding the `PackageReference` (comment: compile-time only; BepInEx loads the runtime copy from `BepInEx/plugins/MQDFramework/`), one with `Condition="'$(MQDLibsDir)' != ''"` holding the two `Reference` items with `HintPath` and `Private=false` (existing text).
- Delete the `FetchMQDFramework` target and its comment. If `MQDLibsDir` is set but a DLL is missing, the compiler errors as before; add a `Warning` target line to `WarnGameDir`: `'$(MQDLibsDir)' != '' And !Exists('$(MQDLibsDir)MQDFramework.dll')` with text `MQDLibsDir is set but MQDFramework.dll was not found in it.`.
- `Plugin.cs` `[BepInDependency]` version and the `MyMod/README.md` "or later" line: `0.2.0`.
- `ci.yml`: remove the `actions/cache@v4` step for `libs` and its comment; keep the NuGet cache (`setup-dotnet` `cache: true`).
- `.gitignore`: keep `libs/` (users may still use it with `MQDLibsDir`). Root `README.md`: replace the "first build downloads the framework DLLs" text (lines near 9, 15, 134-140, 214) with the PackageReference explanation and the `MQDLibsDir` override.
- Run CSharpier: `dotnet tool restore && dotnet csharpier format .` (also reformats XML), then re-accept the Default and AllFlags snapshots as in the previous plan (inspect each `*.received` folder; copy the differing files over the matching `*.verified` folder; only csproj, `ci.yml`, `Plugin.cs`, mod README lines change; line endings stay as Verify writes them; `*.received/` is gitignored).

- [x] **Step 4: Verify (against a local feed, because 0.2.0 is not on nuget.org yet)**

Run, with `$FEED` = the Task 1 feed and `export RestoreAdditionalProjectSources="$FEED"`:
```bash
dotnet test tests/Template.Tests -c Release            # 4/4
  # scaffold default + all flags via --debug:custom-hive <tmp>, then in each scaffold:
dotnet build <Name>.sln -c Release                      # 0 warnings, 0 errors
dotnet tool restore && dotnet csharpier check .
bash scripts/check-template.sh <scaffold> <Name>
bash scripts/check-game-refs.sh <scaffold> <Name>
bash scripts/package.sh 1.0.0 dist && bash scripts/check-package.sh dist/<Name>-1.0.0-BepInEx.zip <Name>
  # real game folder
dotnet build <Name>.sln -c Release -p:GameDir="C:\Program Files (x86)\Steam\steamapps\common\MageQuit"
  # MQDLibsDir override: copy MQDFramework*.dll/.xml from the Task 1 package (ref/net472) into $TMP/libs and build with -p:MQDLibsDir=$TMP/libs/
  # --library: dotnet pack <Name>/<Name>.csproj -o $TMP/modpack ; assert its nuspec has no MQDFramework dependency
```
Expected: all exit 0; bin holds no `MQDFramework*.dll` (neither package nor override copies them: `Private=false`/`ref` assets); the `--library` nuspec has no `MQDFramework` dependency; no game DLLs anywhere. `git status` shows no `*.received`.

- [x] **Step 5: Commit**

```bash
git add -A -- . ':!.superpowers'
git commit -m "Reference MQDFramework through PackageReference instead of downloading release DLLs"
```

---

### Task 5: Template CI and docs for the NuGet-based build (framework-repo docs)

**Files (MQDFramework repo, working tree):**
- Modify: `docfx/how-to/set-up-ci-for-your-mod.md`, `docfx/tutorials/mod-from-template.md`, `docfx/tutorials/first-mod.md` only where it says to download or reference the loose DLLs, `docfx/how-to/set-up-hot-reload.md` (the `MQDLibsDir` mention), `docfx/how-to/reference-the-framework-from-nuget.md`

**Interfaces:**
- Consumes: Task 4's contract (`MQDFrameworkVersion`, `MQDLibsDir` empty by default, `FetchMQDFramework` removed, no `libs/` CI cache).
- Produces: docs that match the template behaviour of Task 4.

**Security flag:** `none`

**Does NOT cover:** the template-from-NuGet install page (Task 8).

- [x] **Step 1: Write the failing check**

Run: `grep -rn "FetchMQDFramework\|downloads the framework DLLs\|libs/<version>\|caches the downloaded framework DLLs" docfx --include=*.md | grep -v _site`
Expected: lists the stale statements (non-empty = failing).

- [x] **Step 2: Confirm**

Same command; note each hit.

- [x] **Step 3: Implement**

Rewrite each hit: the template resolves `MQDFramework` from NuGet (`PackageReference`, restored on the first build; needs internet or a local feed); CI caches only the NuGet packages (the `libs/` cache is gone; the CI table row in `set-up-ci-for-your-mod.md` and the "keyed on the mod's csproj" text updated); `MQDLibsDir` is the override for loose DLLs. The "Change the framework version" section keeps the three places (csproj `MQDFrameworkVersion`, `[BepInDependency]`, mod README) and drops the "next build downloads that release into libs" sentence.

- [x] **Step 4: Verify**

Run: the grep from Step 1 (expect no hits except deliberate ones, named in the report), then `docfx build docfx/docfx.json --warningsAsErrors` (exit 0) and `bash scripts/check-docs-theme.sh docfx/_site` (OK).

- [x] **Step 5: Commit**

```bash
git add docfx
git commit -m "Docs: the template restores the framework from NuGet; CI no longer caches libs/"
```

---

### Task 6: Template package project and its check

Work in the template repo on branch `nuget-publishing`.

**Files:**
- Create: `pack/MQDModding.MQDTemplate.csproj`, `pack/Directory.Build.props` (empty `<Project />`, like `tests/Directory.Build.props`), `LICENSE`, `scripts/check-template-package.sh`
- Modify: `.template.config/template.json` (add `"pack/**"` and `"LICENSE"` to `sources.exclude`), `tests/Template.Tests/TemplateSnapshotTests.cs` (extend the repo-only-file assertion to `pack/` and `LICENSE`), `.gitignore` (nothing new needed: `*.nupkg` is already ignored), `.gitattributes` (`LICENSE text eol=lf`)

**Interfaces:**
- Consumes: the repo's files (`.template.config`, `.config`, `.github/workflows/ci.yml` and `release.yml`, `MyMod/**`, `scripts/**` minus the repo-only ones, `Directory.Build.props`, `Config.Build.user.props.template`, `global.json`, `nuget.config`, `MyMod.sln`, `.gitignore`, `.gitattributes`); the snapshot folder `tests/Template.Tests/Snapshots/Snapshot.Default.verified/mqd-mod`.
- Produces:
  - Package ID `MQDModding.MQDTemplate`, package type `Template`, version from MinVer (`MinVerTagPrefix` empty, `MinVerDefaultPreReleaseIdentifiers` `preview.0`): `dotnet pack pack/MQDModding.MQDTemplate.csproj -c Release -o <dir>` writes `<dir>/MQDModding.MQDTemplate.<MinVer version>.nupkg`;
  - `bash scripts/check-template-package.sh <nupkg> [<expected-version>]` exits 0 and prints `OK: ...`, else `FAIL: ...` lines and exit 1.

**Security flag:** `none`

**Does NOT cover:** the template's own version number policy beyond MinVer (first release tag is chosen in the runbook); the framework pin inside the scaffold (Task 4); publishing.

- [x] **Step 1: Write the failing check**

Write `scripts/check-template-package.sh` (bash + python zipfile; `$1` nupkg, optional `$2` version; run from the repo root; uses `--debug:custom-hive`). Assertions:
1. The nupkg is a zip whose nuspec has `<id>MQDModding.MQDTemplate</id>`, `<packageType name="Template"`, a license (`<license type="file">LICENSE` or `type="expression">MIT`), `<readme>README.md`, authors `OneAutumnMango`, repository url `https://github.com/OneAutumnMango/MQDTemplate`; if `$2` is given, the nuspec version equals it.
2. Every entry other than the package metadata is `LICENSE`, `README.md` or under `content/`. Under `content/`, none of these exist: `tests/`, `.superpowers/`, `pack/`, `libs/`, `dist/`, `.git/`, any `bin/` or `obj/`, `scripts/check-template.sh`, `scripts/check-game-refs.sh`, `.github/workflows/template-test.yml`, `.github/workflows/publish.yml`, `LICENSE`, `README.md`. And these exist: `content/.template.config/template.json`, `content/MyMod/MyMod.csproj`, `content/.github/workflows/ci.yml`, `content/.github/workflows/release.yml`, `content/scripts/package.sh`, `content/scripts/check-package.sh`.
3. `dotnet new install <nupkg> --debug:custom-hive <tmp>` succeeds; `dotnet new mqd-mod --name PkgScaf --guid com.test.pkgscaf --modDescription "Pkg test." -o <tmp>/scaf --debug:custom-hive <tmp>` succeeds; the sorted relative file list of `<tmp>/scaf` (renaming `PkgScaf` to `DefaultTest` and `com.test.pkgscaf` irrelevant for paths) equals the sorted file list of the Default snapshot's scaffold folder (`mqd-mod/`); and `bash scripts/check-template.sh <tmp>/scaf PkgScaf` exits 0.
Run with a nonexistent file: `bash scripts/check-template-package.sh /nonexistent.nupkg`
Expected: `FAIL:` and exit 1.

- [x] **Step 2: Confirm the real failure**

Run: `dotnet pack pack/MQDModding.MQDTemplate.csproj -c Release -o $TMP/tp`
Expected: FAIL (project does not exist).

- [x] **Step 3: Implement**

`pack/MQDModding.MQDTemplate.csproj` (decisions): `TargetFramework` `netstandard2.0`; `PackageType` `Template`; `PackageId` `MQDModding.MQDTemplate`; `Title` `MQDFramework Mod template`; `Description` (the template.json description text); `Authors` `OneAutumnMango`; `PackageTags` `dotnet-new;template;bepinex;unity;modding;mqd`; `PackageLicenseFile` `LICENSE`; `PackageReadmeFile` `README.md`; `RepositoryUrl` `https://github.com/OneAutumnMango/MQDTemplate`; `IncludeBuildOutput` false; `IncludeContentInPack` true; `ContentTargetFolders` `content`; `EnableDefaultItems` false; `NoWarn` `NU5128;NU5110;NU5111`; `MinVer` 6.0.0 PackageReference `PrivateAssets="all"` with `MinVerTagPrefix` empty. Content: `<Content Include="..\**\*" Exclude="..\.git\**;..\.superpowers\**;..\tests\**;..\pack\**;..\libs\**;..\dist\**;..\**\bin\**;..\**\obj\**;..\LICENSE;..\README.md;..\.github\workflows\template-test.yml;..\.github\workflows\publish.yml;..\scripts\check-template.sh;..\scripts\check-game-refs.sh;..\scripts\check-template-package.sh;..\*.nupkg" PackagePath="content\%(RecursiveDir)%(Filename)%(Extension)" />` plus `LICENSE` and `README.md` packed at `/`. MSBuild globs include dot-files; verify `.template.config`, `.config`, `.github`, `.gitignore`, `.gitattributes` are in the nupkg. `Config.Build.user.props` (the gitignored per-machine copy) must also be excluded. Add the same repo-only exclusions to `scripts/check-template-package.sh` as the assertions above (it is the guard against drift between this Exclude list and `template.json`).
`LICENSE`: MIT text with `Copyright (c) 2026 MQDFramework contributors`. `template.json`: add `"pack/**"` and `"LICENSE"` to `sources.exclude`. Extend the existing `ScaffoldContainsNoRepoOnlyFiles` offenders list with `pack/` prefix and `LICENSE`.

- [x] **Step 4: Verify**

Run:
```bash
dotnet test tests/Template.Tests -c Release                         # 4/4, snapshots unchanged
dotnet pack pack/MQDModding.MQDTemplate.csproj -c Release -o "$TMP/tp"
bash scripts/check-template-package.sh "$TMP"/tp/MQDModding.MQDTemplate.*.nupkg
dotnet new install . --debug:custom-hive "$TMP/hive"                 # source install still works; scaffold equals the snapshot file list
```
Expected: all exit 0; the packed version is a MinVer preview version (no tag yet, for example `0.0.0-preview.0.N`); the nupkg listing contains no entry from the forbidden list. Sabotage once: add a stray `tests/x.txt` entry path to the pack Include and confirm the check fails, then revert.

- [x] **Step 5: Commit**

```bash
git add pack LICENSE scripts/check-template-package.sh .template.config/template.json tests/Template.Tests/TemplateSnapshotTests.cs .gitattributes
git commit -m "Add the MQDModding.MQDTemplate package project (MinVer) and its package check"
```

---

### Task 7: Template `publish.yml` and a package job in `template-test.yml`

**Files:**
- Create: `.github/workflows/publish.yml`
- Modify: `.github/workflows/template-test.yml` (add `workflow_call:` trigger; add a `package` job)

**Interfaces:**
- Consumes: `dotnet pack pack/MQDModding.MQDTemplate.csproj -c Release -o <dir>`; `bash scripts/check-template-package.sh <nupkg> [<version>]`; the secret name `NUGET_USER` and environment name `nuget`; the `snapshots` and `scaffold` jobs of `template-test.yml`.
- Produces: a `publish.yml` (jobs `test`, `pack`, `push`) triggered by tag `?*.?*.?*` and `workflow_dispatch` (dry run).

**Security flag:** `security` (publishing rights: OIDC token and a temporary NuGet key).

**Does NOT cover:** any run on GitHub; publishing on `workflow_dispatch`; an API-key fallback (none exists by design).

- [x] **Step 1: Write the failing check**

Run: `grep -c "dotnet nuget push" .github/workflows/publish.yml`
Expected: FAIL ("No such file"). After implementation the assertions are: exactly one `dotnet nuget push`, in a `push` job that `needs` both `test` and `pack`, with `if:` containing `startsWith(github.ref, 'refs/tags/')` and `needs.pack.outputs.push == 'true'`, `environment: nuget`, `permissions` `id-token: write` and `contents: read` (and `id-token` nowhere else in the file), exactly one `NuGet/login@v1`, `--skip-duplicate` present, `fetch-depth: 0` in the pack job, no `secrets.` reference inside an `if:` line or a `run:` block.

- [x] **Step 2: Confirm**

Same command. Expected: error, file missing.

- [x] **Step 3: Implement**

`template-test.yml`: add `workflow_call:` to `on:`; add job `package` (ubuntu, `fetch-depth: 0` checkout, setup-dotnet 9.0.x, `dotnet pack pack/MQDModding.MQDTemplate.csproj -c Release -o nupkg`, `bash scripts/check-template-package.sh nupkg/MQDModding.MQDTemplate.*.nupkg`; upload artifact `template-package`). `permissions: contents: read` stays.
`publish.yml`: `on: push: tags: ['?*.?*.?*']` and `workflow_dispatch`; `permissions: contents: read`; job `test` = `uses: ./.github/workflows/template-test.yml` (snapshots, scaffold and package jobs run before anything is pushed); job `pack` (`needs: test`, ubuntu, `permissions: contents: read`, `fetch-depth: 0`, `outputs: push`): `dotnet pack` to `nupkg`, `check-template-package.sh nupkg/MQDModding.MQDTemplate.$TAG.nupkg "$TAG"` on tag runs (`TAG` = `github.ref_name`), upload artifact `template-package`, and a gate step exactly like Task 2's (`push=true` only on a tag with `NUGET_USER` non-empty; warning otherwise); job `push` (`needs: [test, pack]`, `if` as in Task 2 using `needs.pack.outputs.push`, `environment: nuget`, `permissions` `id-token: write` and `contents: read`): download artifact `template-package`, `NuGet/login@v1` (`id: login`, `user: ${{ secrets.NUGET_USER }}`), `dotnet nuget push nupkg/*.nupkg --api-key "$NUGET_API_KEY" --source https://api.nuget.org/v3/index.json --skip-duplicate` with `NUGET_API_KEY` taken from `steps.login.outputs.NUGET_API_KEY` through the step's `env:`. The push job is in `publish.yml` itself (not in a called workflow) because the nuget.org policy matches this file name. A manual run packs and checks but never pushes.

- [x] **Step 4: Verify**

Run the Step 1 assertions as `grep` commands; rehearse the `package` job commands locally (pack, check); confirm no `${{ secrets` inside a `run:` block; confirm the file is valid YAML with `python -c "import yaml"` if PyYAML is available, else by running `dotnet new` free check: `git diff --check` only. Report which method was used.

- [x] **Step 5: Commit**

```bash
git add .github/workflows/publish.yml .github/workflows/template-test.yml
git commit -m "Add publish.yml (tests first, push only on tag via trusted publishing) and a package check job"
```

---

### Task 8: Template README and framework docs for installing from NuGet

**Files:**
- Modify (template repo): `README.md` (primary install `dotnet new install MQDModding.MQDTemplate`; clone-and-install stays as the fallback; a "Releasing the template" section: bump the framework pin, tag `X.Y.Z`, the `publish.yml` behaviour and the trusted publishing setup (policy, `NUGET_USER` secret, `nuget` environment); the NuGet badge is NOT added until a package exists)
- Create (framework repo): `docfx/how-to/install-the-template-from-nuget.md`
- Modify (framework repo): `docfx/tutorials/mod-from-template.md` (step 1 uses the NuGet install, fallback via clone), `docfx/how-to/toc.yml`, `docfx/how-to/index.md`, `docfx/how-to/release.md` (checklist line: release the template after the framework), `docfx/reference/repository-layout.md`, `docfx/reference/status-and-known-issues.md` (both NuGet workflows written and rehearsed locally, not yet run on GitHub)

**Interfaces:**
- Consumes: package ID `MQDModding.MQDTemplate`; template short name `mqd-mod` and identity `MQDModding.MQDFrameworkModTemplate` (unchanged); Task 7 workflow names.
- Produces: docs only.

**Security flag:** `none`

**Does NOT cover:** any claim that the packages exist on nuget.org (the docs say what the commands do once the packages are published; the status page records that nothing has run on GitHub yet); screenshots.

- [x] **Step 1: Write the failing check**

Run: `grep -rn "dotnet new install MQDModding.MQDTemplate" docfx ../MQDTemplate/README.md --include=*.md | grep -v _site`
Expected: no hits (failing).

- [x] **Step 2: Confirm**

Same command; empty output.

- [x] **Step 3: Implement**

Write the pages with exact commands: `dotnet new install MQDModding.MQDTemplate` (and `dotnet new install MQDModding.MQDTemplate::<version>`), update with `dotnet new install MQDModding.MQDTemplate` again, uninstall `dotnet new uninstall MQDModding.MQDTemplate`, the short-name clash note (`dotnet new list mqd-mod` must show one row; exit 103 explanation kept from the tutorial), and the clone fallback unchanged. State in the status page: "NuGet publishing (framework 0.2.0 package, template package): workflows written and rehearsed locally with a local feed; not yet run on GitHub; the first push needs the nuget.org trusted publishing policy, the `NUGET_USER` secret and the `nuget` environment."

- [x] **Step 4: Verify**

Run (framework repo): `docfx build docfx/docfx.json --warningsAsErrors` (exit 0), `bash scripts/check-docs-theme.sh docfx/_site` (OK); Step 1 grep now lists the new pages and README. In the template repo: `dotnet test tests/Template.Tests -c Release` still passes (README is excluded from scaffolds).

- [x] **Step 5: Commit**

Framework repo: `git add docfx && git commit -m "Docs: install the template from NuGet; release how-to and status updated"`. Template repo: `git add README.md && git commit -m "README: install from NuGet, releasing the template"`.

---

### Task 9: Local end-to-end rehearsal (no push)

**Files:** none (verification only; the report is written to `.superpowers/sdd/2026-12-09-nuget-publishing/task-9-report.md` in the framework repo).

**Interfaces:**
- Consumes: everything above.
- Produces: a pass/fail record.

**Security flag:** `none`

**Does NOT cover:** GitHub Actions, nuget.org, in-game runs.

- [x] **Step 1: Run the whole chain from clean clones**

From fresh `git clone` of each repo's current state into temp dirs (framework `main` working tree committed; template branch `nuget-publishing`), with a temp local feed `$FEED` and `--debug:custom-hive`:
```bash
  # framework
dotnet build MQDFramework.sln -c Release
dotnet test tests/MQDFramework.Tests -c Release --no-build
dotnet pack src/MQDFramework.Package -c Release -p:PackageVersion=0.2.0 -o "$FEED"
bash scripts/check-nuget-package.sh "$FEED/MQDFramework.0.2.0.nupkg" 0.2.0
bash scripts/check-nuget-consumer.sh "$FEED" 0.2.0
bash scripts/check-tag-version.sh 0.2.0
  # template
dotnet test tests/Template.Tests -c Release
dotnet pack pack/MQDModding.MQDTemplate.csproj -c Release -o "$TP"
bash scripts/check-template-package.sh "$TP"/*.nupkg
  # install the template package, scaffold default + all flags, build with RestoreAdditionalProjectSources="$FEED"
  # check-template.sh, check-game-refs.sh, package.sh + check-package.sh, csharpier check, real MageQuit GameDir build
```
Expected: every command exits 0; scaffolds build 0 warnings/0 errors; no game DLLs in any scaffold, zip or nupkg; the framework nupkg has no dependencies; neither repo has untracked build artefacts (`git status` clean apart from ignored files); nothing was pushed (`git log origin/main..` shows only local commits; no tags created: `git tag` unchanged).

- [x] **Step 2: Record results**

Write the report: commands, exit codes, nupkg file lists (both), the list of things not verifiable here (GitHub Actions runs, nuget.org indexing, push, the trusted publishing policies, `NUGET_USER`, the `nuget` environment, tag-triggered OIDC login).

- [x] **Step 3: Commit**

Nothing to commit (report is under the gitignored `.superpowers/`).

---

## Release runbook (needs the user; not executed by any subagent)

Each step needs the user's explicit approval at the time. None is run by this plan's tasks. Nothing has been pushed, tagged or published, and neither repo's workflows have run on GitHub yet. Do the steps in this order.

1. **nuget.org (no API key is created).**
   - Sign in to nuget.org, username menu, **Trusted Publishing**, and add two policies (fields are case-insensitive; Workflow File is the file name only):
     - Framework policy, for the package `MQDModding.MQDFramework`: Repository Owner `OneAutumnMango`, Repository `MQDFramework`, Workflow File `release.yml`, Environment `nuget`;
     - Template policy, for the package `MQDModding.MQDTemplate`: Repository Owner `OneAutumnMango`, Repository `MQDTemplate`, Workflow File `publish.yml`, Environment `nuget`.
     There is one policy per repository, and each names only that repository's package ID.
     Each policy belongs to the individual account (or an organisation you belong to) and applies to the packages that owner owns; set the policy scope to allow new packages and new versions if the page offers the choice. A policy for a private repo is active for 7 days until a successful publish; public repos are unaffected.
   - Package IDs cannot be reserved one by one: an ID is claimed by the first push that creates it. Reserving a prefix (`MQDModding.`, which both package IDs now share) is a request to nuget.org support, not a setting. Until the first push, someone else could take `MQDModding.MQDFramework` or `MQDModding.MQDTemplate`; the window is the time between this step and step 3 or 5.
   - Fallback if a policy cannot create a brand-new package ID (see the first-release checks in step 4): push the first version of that package by hand once, with a short-lived key that you create (scoped to that package ID, a few hours of validity) and delete right afterwards. Trusted publishing then carries every later version. Nothing in this plan stores a key.
2. **GitHub, in both repos (`MQDFramework` and `MQDTemplate`).**
   - Settings, Secrets and variables, Actions: new **repository** secret `NUGET_USER` = your nuget.org profile name (not your email address). It must not be an environment secret.
   - Settings, Environments: create `nuget`. Add a deployment rule that limits it to tags matching `*.*.*` and (recommended) a required reviewer, which turns every publish into a one-click approval.
3. **Framework release (`MQDFramework`).**
   - `git checkout main && git merge --ff-only nuget-publishing` (a fast-forward is possible).
   - Set the CHANGELOG `[0.2.0]` date to the release date and commit.
   - `git push origin main`, then immediately `git tag 0.2.0` on that commit and `git push origin 0.2.0`. The docs deploy that runs on a push of `main` links to `releases/tag/0.2.0` and `download/0.2.0`, which exist only after the tag's release; pushing the tag straight after keeps the window with dead links short.
   - Pushing `main` also pushes the Phase 1 commit `5c89699`, which is not on origin yet.
   - Watch `Release`: `ci`, `package`, `nuget`, `nuget-push`; approve the `nuget` environment if a reviewer is set. Expected: GitHub release `0.2.0` with the loose files, and `MQDModding.MQDFramework 0.2.0` on nuget.org.
4. **Verify on nuget.org.** Indexing takes minutes: wait until the package page shows `0.2.0` and a restore from nuget.org finds it. Check the three things the Microsoft page does not settle: (a) the OIDC login works from a tag-triggered run; (b) the `nuget` environment name matches the policy; (c) the first publish of a brand-new package ID works through a trusted publishing policy. If (c) fails, use the fallback in step 1 and re-run only the `nuget-push` job (`--skip-duplicate` makes it safe).
5. **Template release (`MQDTemplate`), only after `MQDModding.MQDFramework 0.2.0` restores from nuget.org.**
   - The template is not built against a local feed in CI before the first publish (spec testing note): the first CI build of the template uses the real nuget.org package. That is why the framework goes first.
   - Push `nuget-publishing` and open a pull request into `main`. Pushing the branch alone starts nothing (`ci.yml` runs on a push only for `main` and `master`, `template-test.yml` only for `main`); the pull request runs both (they also run on `pull_request` and manually). This is the first GitHub run of the Phase 1 and Phase 2 jobs: template `main` is 17 commits ahead of origin. Get them green.
   - Then fast-forward local `main` to the branch (`git checkout main && git merge --ff-only nuget-publishing`), push `main`, and tag `0.1.0` on that commit: `git tag 0.1.0` and `git push origin 0.1.0`. The workflow file named in each nuget.org policy (`publish.yml` for the template) must exist at the tagged commit.
   - Expected: `publish.yml` runs the snapshot, scaffold and package jobs, then pushes `MQDModding.MQDTemplate 0.1.0`.
   - The scaffold's own `Release` workflow (`release.yml`) also starts on the template tag, fails at its tag check (the tag is not the scaffold's `PluginVersion`) and is harmless: it pushes nothing. Ignore that red run. Never tag the template with the scaffold's current `PluginVersion`, because the check would pass and that workflow would create a GitHub release with `MyMod-<version>-BepInEx.zip`.
6. **Smoke test from nuget.org** on a clean machine, or with `--debug:custom-hive <tempdir>` on every `dotnet new` call: a globally installed `mqd-mod` clashes with the package (exit code 103). Run `dotnet new install MQDModding.MQDTemplate`, scaffold a mod, `dotnet build`.
7. **After the first releases, update the docs** that still say "not published yet" or "has not run on GitHub", and record the dated result: template `README.md` and `CONTRIBUTING.md`, framework `docfx/index.md`, `docfx/how-to/install-the-template-from-nuget.md`, `docfx/how-to/reference-the-framework-from-nuget.md`, `docfx/how-to/set-up-ci-for-your-mod.md`, `docfx/tutorials/mod-from-template.md`, `docfx/reference/status-and-known-issues.md` and `docfx/reference/post-release-gaps.md`. A published package's README is fixed per version: a change to the template README text reaches nuget.org only with the next tag.
8. **Other local branches** (framework `docs/*`; template `chore/*`, `ci/*`, `docs/*`, `template-polish`) are unaffected by tagging. CI runs only on pushes to `main` and on pull requests (the framework's `docs.yml` also runs on pushes to `main` that touch docs or source), so pushing those branches starts nothing. Opening a pull request from one runs CI; for a template branch that restores `MQDModding.MQDFramework` from nuget.org, so open those only after the framework package is published (the framework's CI does not restore `MQDModding.MQDFramework` from nuget.org).
9. **Rollbacks:** a bad package is unlisted (not deleted) on nuget.org; a bad tag is deleted with `git push origin --delete <tag>` before re-tagging; because pushes use `--skip-duplicate`, a re-run never overwrites a published version.

---

## Self-review

- **Spec coverage:** item 1 (package, no deps, XML docs, `0.x`) = Tasks 1, 3; item 2 (template `PackageReference`, `MQDLibsDir` override, version agreement checked by `check-template.sh` + snapshots) = Task 4; item 3 (`release.yml` pack and push, skipped without key) = Task 2; item 4 (template package, MinVer, `publish.yml` runs snapshots first, NuGet install primary, clone fallback) = Tasks 6, 7, 8; item 5 (needs the user) = Release runbook; docs section ("install the template from NuGet", "reference the framework from NuGet", CHANGELOG, status page, gaps ledger, release how-to) = Tasks 3, 5, 8. The two Phase 3 how-tos (bundles, registry) are Phase 3's.
- **Type/name consistency:** `MQDFrameworkVersion`, `MQDLibsDir`, `check-nuget-package.sh <nupkg> <version>`, `check-nuget-consumer.sh <feed-dir> <version>`, `check-template-package.sh <nupkg> [<expected-version>]`, secret `NUGET_USER`, environment `nuget`, package IDs and artifact names are identical wherever they appear; every `Consumes` entry is a `Produces` entry of an earlier task (Task 5 consumes Task 4; Task 8 consumes Tasks 3 and 7).
- **Scope-reduction scan:** no "v1/basic/for now" wording that downgrades the spec; `0.2.0` and the author default are stated assumptions.
- **Proportion:** the plan is longer than the spec because the spec is a 7-line item list; the plan carries decisions, test assertions and file lists, with code limited to names, commands and csproj property values.
