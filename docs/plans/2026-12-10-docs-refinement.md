# Docs Refinement Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers-optimized:subagent-driven-development (recommended) or superpowers-optimized:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Make each documentation topic live on one canonical page, remove contradictions with the repository state after the 0.3.0 release, and keep history only on the status page and `CHANGELOG.md`.
**Architecture:** Docs-only edits in two repos: `MQDFramework/docfx` (the site), `MQDFramework/README.md`, `MQDFramework/PROGRESS.md`, and `MQDTemplate/README.md` / `CONTRIBUTING.md`. A new page `how-to/release-the-template.md` takes over the template release procedure. Frozen NuGet READMEs link to site anchors, so existing headings and slugs are kept.
**Tech Stack:** Markdown, DocFX 2.78.4 (`--warningsAsErrors`), bash, `dotnet`, `gh`.
**Spec:** `MQDFramework/docs/specs/2026-12-10-docs-refinement-design.md`
**Assumptions:** Assumes the spec's decisions are final (framework site is the source of truth; template pin stays 0.2.0; `MyMod/README.md` is not edited because it is snapshot-tested). Will NOT work if the template pin is bumped in the same change: then `MyMod` files and snapshots change and the template needs its own release.

## Global Constraints

- Docs only: no change to `src/`, `tests/`, `.github/`, `scripts/`, template `MyMod/`, `pack/`, `.template.config/`.
- Existing headings that other pages or frozen packages link to keep their exact text and slug: `Install from a clone`, `Update the framework version`, `Change the framework version`, `For the template's maintainers`, `Releasing the template` (template `CONTRIBUTING.md`), `Framework package restore fails`, `Use a local feed (offline)`, `MageQuit run with the template`. A moved section leaves a one-line pointer under the old heading.
- Allowed remaining exact versions: `CHANGELOG.md`, `status-and-known-issues.md`, `reference/mod-template.md#update-the-framework-version` example, `reference-the-framework-from-nuget.md` (one concrete `PackageReference`), template pin files, `PROGRESS.md`.
- Tags are `X.Y.Z` with no `v` prefix. Docs are Windows/PowerShell oriented; keep `powershell` fences.
- Nothing is committed or pushed unless the user asks. Task "Commit" steps below mean: show the `git status` and wait for the user.
- Work in `C:\msys64\home\david\mqd_modding`. Scratch files go in `C:\Users\david\AppData\Local\Temp\claude\s\464791434105\scratchpad` (called SCRATCH below).

## Review Focus

- Frozen README links: framework 0.2.0 / 0.3.0 READMEs and template 0.1.0 README link to site anchors; every one must still resolve in `docfx/_site` (Task 1 builds the list, Task 8 checks it).
- `first-mod.md` uses DocFX tab syntax (`# [Title](#tab/id)` ... `***`); a broken tab block fails `--warningsAsErrors` or silently drops a tab. Task 4 checks the built HTML contains both tabs.
- `status-and-known-issues.md` anchors (`#magequit-run-with-the-template`) are linked from the tutorial; condensing must keep that heading.
- The new page must be reachable from `how-to/toc.yml` and `how-to/index.md` or DocFX builds it orphaned.
- A `0.2.0` string left in prose after Task 3 contradicts the released state; Task 8 greps for it.

---

### Task 1: Baseline, facts and frozen-anchor list

**Files:**
- Create: `SCRATCH/docs-facts.md`, `SCRATCH/frozen-anchors.txt`

**Interfaces:**
- Consumes: nothing
- Produces: `SCRATCH/docs-facts.md` (facts used by Tasks 3 and 6), `SCRATCH/frozen-anchors.txt` (one `page#anchor` per line, used by Task 8)

**Security flag:** `none`

- [x] **Step 1: Build the site as a baseline.** From `MQDFramework`: `dotnet build MQDFramework.sln -c Release`, `docfx metadata docfx/docfx.json`, `docfx build docfx/docfx.json --warningsAsErrors` (run `docfx` from PowerShell). Expected: build succeeds with no warnings. If it fails before any edit, stop and report.
- [x] **Step 2: Record NuGet and release facts** in `SCRATCH/docs-facts.md`, one line each:
  - `gh run view 48555947962 --json jobs --jq '.jobs[]|[.name,.conclusion]|@tsv'` in `MQDFramework` (the `nuget-push` conclusion: `success` or `skipped`).
  - `curl -s https://api.nuget.org/v3-flatcontainer/mqdmodding.mqdframework/index.json` (is `0.3.0` listed).
  - GitHub release 0.3.0 date: `gh release view 0.3.0 --json publishedAt`.
- [x] **Step 3: Verify the scaffold output path.** Run `dotnet new list mqd-mod`; if it is empty, run `dotnet new install C:\msys64\home\david\mqd_modding\MQDTemplate` (and remember to uninstall it). Then scaffold with `dotnet new mqd-mod --name CoolMod --guid com.test.coolmod --modDescription "t" -o SCRATCH\scaffold`, `cd SCRATCH\scaffold`, `dotnet build -c Release`, and record in `docs-facts.md` the exact `CoolMod -> <path>` line (expected to end in `CoolMod\CoolMod\bin\Release\net472\CoolMod.dll`). Afterwards `dotnet new uninstall` the path you installed (only if you installed it) and delete `SCRATCH\scaffold`.
- [x] **Step 4: Build the frozen-anchor list.** Collect every link containing `oneautumnmango.github.io/MQDFramework/` from: `MQDFramework/README.md`, `MQDTemplate/README.md`, `MQDTemplate/CONTRIBUTING.md`, and the READMEs as released (`git -C MQDFramework show 0.2.0:README.md`, `git -C MQDFramework show 0.3.0:README.md`, `git -C MQDTemplate show 0.1.0:README.md`). Write each as `<path>.html#<anchor>` (anchor omitted if none), sorted unique, to `SCRATCH/frozen-anchors.txt`.
- [x] **Step 5: Verify.** Both scratch files exist and are non-empty. Commit: none (scratch only).

---

### Task 2: New page `how-to/release-the-template.md` and wiring

**Files:**
- Create: `MQDFramework/docfx/how-to/release-the-template.md`
- Modify: `MQDFramework/docfx/how-to/index.md`, `MQDFramework/docfx/how-to/toc.yml`, `MQDFramework/docfx/how-to/release.md`, `MQDFramework/docfx/how-to/install-the-template-from-nuget.md`

**Interfaces:**
- Consumes: the "Releasing the template" section of `MQDTemplate/CONTRIBUTING.md` (lines 215-303: First-run paragraph, Release steps, tag caveat, `publish.yml` jobs, one-time setup, local package check)
- Produces: page `how-to/release-the-template.md` with these H2 headings (Tasks 5, 6, 7 link to them): `## Release steps`, `## The scaffold's Release workflow also starts on the tag`, `## What publish.yml does`, `## One-time setup`, `## Check the package locally`

**Security flag:** `none`

**Does NOT cover:** the framework's own release procedure (stays in `release.md`) and the framework's trusted-publishing prerequisites (the new page links to them).

- [x] **Step 1: Create the page** with front matter `title: Release the template`, an H1, and a one-paragraph intro: the template is released after the framework; its version is the git tag (MinVer), independent of the framework version; this page is for the template's maintainers. Then the five H2 sections above, filled from `MQDTemplate/CONTRIBUTING.md` "Releasing the template", with these changes: (a) drop the "First run on GitHub (2026-12-10)" paragraph and the "Lesson" sentence (history goes to the status page, Task 6); (b) in `One-time setup` give only the template-specific values (owner `OneAutumnMango`, repository `MQDTemplate`, workflow file `publish.yml`, environment `nuget`, repository secret `NUGET_USER`) and link to `release.md#prerequisites` for the reasons and the environment protection rules instead of repeating them; (c) in `Release steps` step 1, link the pin bump to `../reference/mod-template.md#update-the-framework-version` and say "but in the template repository: `MQDFrameworkVersion` in `MyMod/MyMod.csproj`, `[BepInDependency]` in `MyMod/Plugin.cs`, the requirement line in `MyMod/README.md`; update snapshots and run `dotnet test tests/Template.Tests -c Release`"; (d) no concrete version numbers except `X.Y.Z`.
- [x] **Step 2: Wire it in.** In `how-to/index.md` add under "For framework contributors": `- [Release the template](release-the-template.md): bump the framework pin, tag the template repository and publish the template package.` In `how-to/toc.yml` add the matching entry after `release.md`'s entry, in the same YAML style as its neighbours.
- [x] **Step 3: Replace duplicates with links.**
  - `release.md` step 10: replace the whole item (and its two nested bullets) with `10. Release the template after the framework: follow [Release the template](release-the-template.md).`
  - `install-the-template-from-nuget.md` section `## For the template's maintainers` (keep this heading): replace the body with `The template is released separately, after the framework. The steps, the `publish.yml` workflow and the one-time setup are in [Release the template](release-the-template.md).`
- [x] **Step 4: Build the site** (commands as in Task 1 step 1). Expected: no warnings; `docfx/_site/how-to/release-the-template.html` exists.

---

### Task 3: Replace hardcoded versions with placeholders

**Files:**
- Modify: `MQDFramework/README.md`, `MQDFramework/docfx/how-to/install-framework.md`, `reference-the-framework-from-nuget.md`, `release.md`, `publish-to-nexus.md`, `add-an-overlay-section.md`, `install-the-template-from-nuget.md`, `MQDFramework/docfx/reference/mod-template.md`, `MQDFramework/docfx/tutorials/mod-from-template.md`, `MQDFramework/docfx/how-to/set-up-ci-for-your-mod.md`

**Interfaces:**
- Consumes: `SCRATCH/docs-facts.md` (not needed here)
- Produces: the allow-list rule from Global Constraints satisfied for these files

**Security flag:** `none`

- [x] **Step 1: `install-framework.md`.** Release-zip step: file name `MQDFramework-<version>-BepInEx.zip`, link to the [latest release](https://github.com/OneAutumnMango/MQDFramework/releases/latest); the `Expand-Archive` example uses `.\MQDFramework-<version>-BepInEx.zip`. In "Compile a mod against the framework" replace the inline `<PackageReference ... Version="0.2.0" />` with a sentence linking to `reference-the-framework-from-nuget.md` (no XML).
- [x] **Step 2: `reference-the-framework-from-nuget.md`.** Keep exactly one concrete `PackageReference` in "Add the reference" (use the current released version from `SCRATCH/docs-facts.md` that is on nuget.org). Elsewhere in the page: "default `0.2.0`" becomes "default is the framework version the template was released with (`MQDFrameworkVersion` in the csproj)"; `-p:PackageVersion=0.2.0` and "finds ... 0.2.0 in the folder" become `<version>`.
- [x] **Step 3: `release.md`.** The three step examples and the prerequisite example `0.2.0` become `<version>`. Remove the clause "The release workflow has run on GitHub for the tags `0.1.0`, `0.1.1` and `0.1.2`; see Status..." and write "Write access to the repository and its remote." Remove the last sentence of step 11 ("The first NuGet release, 0.2.0 on 2026-12-10, is already recorded there.").
- [x] **Step 4: Other pages.** `publish-to-nexus.md` line "for example `0.2.0`" → "for example `1.0.1`". `install-the-template-from-nuget.md` example `0.1.0` stays only inside `::<version>` text: write "for example the version shown on nuget.org". `add-an-overlay-section.md` line 18: replace the version with `<version>` or a link, whichever the sentence needs. `mod-template.md` line 190 and `set-up-ci-for-your-mod.md`: keep `x.y.z` form (set-up-ci already does); in `mod-template.md#update-the-framework-version` keep one concrete example, the current released version.
- [x] **Step 5: Tutorial and README.** `mod-from-template.md` "version `0.2.0`, set by" → "the version set by `MQDFrameworkVersion` in `CoolMod.csproj`"; `framework README.md`: replace the `PackageReference` block under "NuGet package" with one sentence linking to `reference-the-framework-from-nuget.html`.
- [x] **Step 6: Verify.** `grep -rnE "0\.2\.0|0\.1\.[0-2]" docfx README.md --include=*.md | grep -v reference/api` shows hits only in `status-and-known-issues.md`, `first-mod.md` (Task 4), `mod-template.md` (one example), `reference-the-framework-from-nuget.md` (one example) and `install-the-template-from-nuget.md` (none). Build the site; expected no warnings.

---

### Task 4: `first-mod.md` — package reference instead of loose DLLs

**Files:**
- Modify: `MQDFramework/docfx/tutorials/first-mod.md`

**Interfaces:**
- Consumes: nothing
- Produces: tutorial without release-version URLs

**Security flag:** `none`

- [x] **Step 1: Intro sentence (line 12).** Replace "the two framework DLLs from the [0.2.0 release](...), the version this tutorial's code is written for (see [Compatibility](...) for supported versions)" with "the framework package `MQDModding.MQDFramework`, which NuGet restores for you (see [Compatibility](../reference/compatibility.md) for supported versions)".
- [x] **Step 2: Step 1 heading text.** Replace the opening "Choose how you get the framework DLLs ... both built for `net472`" with: "Choose how you get the framework. Either way your mod compiles against `MQDFramework.dll` and `MQDFramework.Core.dll`, built for `net472`."
- [x] **Step 3: Rewrite the `Without the template` tab** to: "Nothing to download. Step 2 adds a `PackageReference` to `MQDModding.MQDFramework`; NuGet restores it on the first build (internet access or a local feed, see [Reference the framework from NuGet](../how-to/reference-the-framework-from-nuget.md))." Delete the `New-Item`/`Invoke-WebRequest` block and the paragraph about release assets.
- [x] **Step 4: Step 2 `.csproj`.** Replace the two `<Reference Include="MQDFramework...">` HintPath items with `<PackageReference Include="MQDModding.MQDFramework" Version="<current released version>" PrivateAssets="all" />` placed in the first `ItemGroup`; the version is the one used in the single example in `reference-the-framework-from-nuget.md`. Update the "Skip steps 2 to 6" note only if it mentions `lib`.
- [x] **Step 5: Verify.** `grep -nE "lib\\\\|HintPath|Invoke-WebRequest|0\.2\.0" docfx/tutorials/first-mod.md` returns nothing except the single `PackageReference` version. Build the site; open `docfx/_site/tutorials/first-mod.html` and confirm both tabs ("With the template (recommended)", "Without the template") render (`grep -c 'data-tab' ...` ≥ 2). Expected: no build warnings.

---

### Task 5: De-duplicate procedures

**Files:**
- Modify: `MQDFramework/docfx/tutorials/mod-from-template.md`, `docfx/how-to/set-up-ci-for-your-mod.md`, `docfx/reference/mod-template.md`, `docfx/how-to/set-up-hot-reload.md`, `docfx/index.md`, `MQDFramework/README.md`

**Interfaces:**
- Consumes: canonical homes from the spec (table in section 1)
- Produces: pages that link instead of restating

**Security flag:** `none`

- [x] **Step 1: Template install and clone fallback.** In `mod-from-template.md` step 1 keep the `dotnet new install MQDModding.MQDTemplate` command and the Check line; delete the bold "Fallback: install from a clone" paragraph, its code block and the following short-name-clash paragraph, and replace them with: `Without access to nuget.org, or if `dotnet new list mqd-mod` shows two rows, see [Install the template from NuGet](../how-to/install-the-template-from-nuget.md#install-from-a-clone).` In `docfx/index.md` and `README.md` replace the "Without access to nuget.org, install from a clone instead" block (framework README) / inline parenthesis (index.md) with a link to the same anchor; keep the two quickstart commands.
- [x] **Step 2: MQDLibsDir.** In `mod-template.md` section "Framework package" shorten the second paragraph to: "To use loose DLLs instead, set `MQDLibsDir`; see [Use a folder of DLLs instead](../how-to/reference-the-framework-from-nuget.md#use-a-folder-of-dlls-instead)." In `set-up-ci-for-your-mod.md#framework-package-restore-fails` keep the heading and the two bullets but replace the `MQDLibsDir` bullet's body with the same link. The canonical text in `reference-the-framework-from-nuget.md` is unchanged.
- [x] **Step 3: Deploy-dir rule.** The full explanation stays in `mod-template.md` ("Set only one of the two deploy folders ..."). In `mod-from-template.md` step 4, the last long paragraph keeps its first two sentences (copy the props template; where it goes) and then `Set only one of `ScriptsDeployDir` and `PluginsDeployDir`; see [Mod template reference](../reference/mod-template.md#run-it-in-a-game).` Read `set-up-hot-reload.md` for any third restatement of the rule and replace it with the same sentence and link.
- [x] **Step 4: Scaffold release steps.** In `mod-template.md` "Continuous integration": keep the intro sentence about the two workflows and the `ci.yml` / `release.yml` bullets; delete the "Release steps." numbered list, the `git tag` block and the paragraph beginning "The zip, `CoolMod-1.0.1-BepInEx.zip`"; replace them with `To release, see [Release a version](../how-to/set-up-ci-for-your-mod.md#release-a-version).` Keep the local-packaging bash block and the `ubuntu-latest` note.
- [x] **Step 5: Version bump.** In `set-up-ci-for-your-mod.md` section `## Change the framework version` (keep heading) replace the numbered list with `Change the three places listed in [Update the framework version](../reference/mod-template.md#update-the-framework-version), then rebuild; the NuGet cache key is a hash of the csproj, so the next CI run restores the new package.`
- [x] **Step 6: Verify.** Build the site; expected no warnings. `grep -rn "git clone https://github.com/OneAutumnMango/MQDTemplate" docfx README.md` shows exactly one hit (`install-the-template-from-nuget.md`).

---

### Task 6: Strip history, fix stale statements, condense the status page

**Files:**
- Modify: `MQDFramework/docfx/reference/status-and-known-issues.md`, `reference/mod-template.md`, `how-to/set-up-ci-for-your-mod.md`, `how-to/install-the-template-from-nuget.md`, `how-to/reference-the-framework-from-nuget.md`, `tutorials/mod-from-template.md`, `docfx/how-to/start-on-a-real-build.md`, `MQDFramework/PROGRESS.md`

**Interfaces:**
- Consumes: `SCRATCH/docs-facts.md` (nuget-push conclusion, NuGet listing, release date), `SCRATCH/docs-facts.md` scaffold path
- Produces: status page headings `## Verification status` (kept), `### In-game check results`, `### MageQuit run with the template` (kept; both linked from elsewhere)

**Security flag:** `none`

- [x] **Step 1: Remove history from non-status pages.**
  - `mod-template.md` "Continuous integration": delete the sentence from "On GitHub, the template's CI ran for the first time ..." to "... has not yet published a GitHub release for a real mod tag." Replace with: `Their verification status is on [Status and known issues](status-and-known-issues.md).`
  - `set-up-ci-for-your-mod.md` intro: delete the clause "The template's own workflows have run on GitHub (...), but the scaffold's `release.yml` has not yet published a GitHub release for a real mod tag, so if a first run fails, see [Troubleshoot](#troubleshoot)." and end the intro with "If a run fails, see [Troubleshoot](#troubleshoot)."
  - `install-the-template-from-nuget.md` intro: delete "Version 0.1.0 was published on 2026-12-10 (see Status...)." Keep the clone-fallback sentence.
  - `reference-the-framework-from-nuget.md` "When to use it": delete "version 0.2.0 was published on 2026-12-10 (see ...)" and keep the `NU1101` failure sentence.
  - `set-up-ci-for-your-mod.md` first bullet of "Framework package restore fails": delete "Version 0.2.0 is on nuget.org (see Status...)."
  - `mod-from-template.md`: delete from "This walkthrough was run on 2026-12-08" to "(see Status...)" in the intro paragraph and the sentence "The package is published when ... (version 0.1.0 was published on 2026-12-10)" in step 1's Check paragraph.
- [x] **Step 2: Fix the build-output path** in `mod-template.md` "Build output" to the path recorded in Task 1 (`CoolMod\CoolMod\bin\Release\net472\CoolMod.dll`, inside the solution folder `CoolMod`), phrased the same way as the tutorial.
- [x] **Step 3: `start-on-a-real-build.md` step 2.** Prefix with `In the framework repository,` so it reads as framework-repo only: "In the framework repository, if the game is not net472-compatible, change `UnityTargetFramework` and `UnityVersion` in `Directory.Build.props`. They are defined only there."
- [x] **Step 4: Condense `## Verification status`** in `status-and-known-issues.md` into four bold-labelled bullet groups, each a short list, preserving every fact and run id, dropping repetition: **Verified locally**; **Run on GitHub** (workflows `ci.yml`, `release.yml`, `docs.yml`; tags and run ids; the template's CI first run and the two Linux defects in one bullet; `Not yet run on GitHub:` list once); **NuGet publishing** (framework 0.2.0 run 48445959498; template 0.1.0 run 48449505842; framework 0.3.0 tag, run 48555947962, GitHub release date and the `nuget-push` result and nuget.org listing from `docs-facts.md`; the scaffold `Release` run failing on a template tag as expected, linking `../how-to/release-the-template.md#the-scaffolds-release-workflow-also-starts-on-the-tag`; the one-line lesson "a workflow that passes in a local Windows rehearsal can still fail on its first Linux run"); **Run in a game** (unchanged content). Delete the "Published README wording" bullet and the sentence "and the Phase 1 `release.yml` for a scaffolded mod" (replace "Phase 1" mention with nothing). Keep the heading `### In-game check results` table and `### MageQuit run with the template` untouched.
- [x] **Step 5: `PROGRESS.md` item 12.** Replace the tail "Unit tests pass; M13 ... `NOT RUN`. Not yet tagged or published." with "Unit tests pass; M13 (bundle loading and content registry in a game) `NOT RUN`. Released as 0.3.0 on 2026-12-10."
- [x] **Step 6: Verify.** `grep -rniE "first (run|time)|not yet published|first-run" docfx --include=*.md | grep -v reference/api` has hits only in `status-and-known-issues.md` and `release-the-template.md` (if any). Build the site; expected no warnings.

---

### Task 7: Template repo docs

**Files:**
- Modify: `MQDTemplate/CONTRIBUTING.md`, `MQDTemplate/README.md`

**Interfaces:**
- Consumes: page `how-to/release-the-template.md` and its anchors from Task 2; the unchanged anchors `#install-from-a-clone` and `#update-the-framework-version`
- Produces: `CONTRIBUTING.md` heading `## Releasing the template` kept (frozen link target), body is a pointer

**Security flag:** `none`

**Does NOT cover:** the packed README text of already published versions (frozen); `MyMod/README.md`.

- [x] **Step 1: `CONTRIBUTING.md`.** Keep the intro, `## Template structure` and `## Contribute to this template` unchanged. Replace everything under `## Releasing the template` (keep the heading) with: `The template is released after the framework, by pushing an `X.Y.Z` tag that runs `publish.yml`. The steps, the workflow, the one-time trusted-publishing setup and the expected red `Release` run on a template tag are in [Release the template](https://oneautumnmango.github.io/MQDFramework/how-to/release-the-template.html).` The "To check the package locally" block is deleted here; it now lives in the new page's `Check the package locally` section.
- [x] **Step 2: Intro sentence.** Change "how the template is released to NuGet, how the repository is laid out and how to test a change" to "how the repository is laid out and how to test a change; the release procedure is on the framework site".
- [x] **Step 3: `README.md`.** Keep as is except the clone sentence stays a link to `#install-from-a-clone` (already is). No other edit.
- [x] **Step 4: Verify.** `dotnet test tests/Template.Tests -c Release` in `MQDTemplate`. Expected: all pass (README/CONTRIBUTING are not scaffolded). `git -C MQDTemplate status --short` lists only `CONTRIBUTING.md`.

---

### Task 8: Final verification

**Files:**
- Read only

**Interfaces:**
- Consumes: `SCRATCH/frozen-anchors.txt`; edited docs from Tasks 2-7
- Produces: a pass/fail report to the user

**Security flag:** `none`

- [x] **Step 1: Full docs build** (Task 1 step 1 commands). Expected: success, no warnings.
- [x] **Step 2: Frozen anchors resolve.** For each line `page.html#anchor` in `frozen-anchors.txt`: the file `MQDFramework/docfx/_site/<page>.html` exists and contains `id="<anchor>"`. Expected: zero misses. Fix by restoring the heading or adding a pointer heading.
- [x] **Step 3: Version allow-list.** `grep -rnE "0\.2\.0|0\.1\.[0-2]|not (yet )?published" MQDFramework/docfx MQDFramework/README.md --include=*.md | grep -v reference/api` has hits only in the Global Constraints allow-list.
- [x] **Step 4: Duplicate checks.** `grep -rn "git clone https://github.com/OneAutumnMango/MQDTemplate" MQDFramework MQDTemplate --include=*.md` shows one hit in `install-the-template-from-nuget.md` (the frozen template README links, it does not clone); `grep -rn "NUGET_USER" MQDFramework/docfx MQDTemplate --include=*.md` shows the setup explained in `release.md` and named (not explained) in `release-the-template.md`.
- [x] **Step 5: Report.** `git status --short` in both repos; summarise changed files, any `NOT RUN` item, and wait for the user to ask for a commit (framework commit first, then template).
