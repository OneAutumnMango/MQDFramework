# Docs Audit Pass 2 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers-optimized:subagent-driven-development (recommended) or superpowers-optimized:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Remove references to the unpublished design spec, state the in-game status in one place, give docs-build instructions one home, fix pre-NuGet wording, verify the API-facing pages against `src/`, and delete finished plans and specs without leaving a dangling link.
**Architecture:** Docs-only edits in `MQDFramework` (`docfx/`, root READMEs, `CLAUDE.md`, `PROGRESS.md`, `docs/`). Four read-only verifier tasks produce findings tables in the scratch folder; one fix task applies the `doc-wrong` rows. Deletion comes last so earlier tasks can still read the old plans.
**Tech Stack:** Markdown, DocFX 2.78.4 (`--warningsAsErrors`), bash, `dotnet`, `git grep`.
**Spec:** `MQDFramework/docs/specs/2026-12-10-docs-audit-pass-2-design.md`
**Assumptions:** Assumes `src/` is the source of truth for API claims — will NOT work if a doc describes intended behaviour the code does not yet have (such rows are `code-wrong` and are reported, not fixed). Assumes the first pass's frozen-heading rule still holds.

## Global Constraints

- Docs only: no change to `src/`, `tests/`, `.github/`, `scripts/`, `samples/`, and nothing in the `MQDTemplate` repo.
- Never delete or rename these headings (linked from published packages or other pages): `Install from a clone`, `Update the framework version`, `Change the framework version`, `For the template's maintainers`, `Framework package restore fails`, `Use a local feed (offline)`, `MageQuit run with the template`, `In-game check results`, `Verification status`, `Releasing the template` (template repo).
- The `Settings` table in `docfx/reference/settings.md` keeps its column layout (`Key | Default | Section | Meaning`): `ConfigurationDocsTests` parses it.
- Keep `docs/specs/2026-12-07-mqdframework-design.md`, `docs/specs/2026-12-10-docs-refinement-design.md`, `docs/specs/2026-12-10-docs-audit-pass-2-design.md`, and this plan file; delete the other plans and specs only in Task 6.
- Verifier verdicts are exactly: `ok`, `doc-wrong`, `code-wrong`, `not checkable`. Only `doc-wrong` is fixed; `code-wrong` is reported, never fixed by editing `src/`.
- Nothing is committed or pushed unless the user asks.
- Work in `C:\msys64\home\david\mqd_modding\MQDFramework`. SCRATCH = `C:\Users\david\AppData\Local\Temp\claude\s\909579359591\scratchpad`.
- Docs build: `dotnet build MQDFramework.sln -c Release`, then (PowerShell) `docfx metadata docfx/docfx.json` and `docfx build docfx/docfx.json --warningsAsErrors`; the single Core project-reference warning from `metadata` is pre-existing.

## Review Focus

- Dangling links after the deletions: any `docs/plans/…` or `docs/specs/…` link left in `CLAUDE.md`, `PROGRESS.md`, `README.md`, `docfx/**`, `src/**/README.md` (Task 6 greps all of them).
- Anchors: nothing links to the removed `#spec-drift` heading (Task 1 greps before removing it).
- `ConfigurationDocsTests` still passes after any `settings.md` edit (Task 5 runs the tests).
- A rewording that silently drops a real rule (Task 1 reviewer compares each rewritten sentence with the original).
- A `doc-wrong` fix that is itself wrong (Task 5 checks each fix against the cited source line).

---

### Task 1: Remove references to the unpublished design spec

**Files:**
- Modify: `docfx/explanation/architecture.md`, `docfx/explanation/error-handling.md`, `docfx/explanation/hot-reload.md`, `docfx/explanation/mods-and-modules.md`, `docfx/explanation/what-and-why.md`, `docfx/reference/status-and-known-issues.md`

**Interfaces:**
- Consumes: nothing
- Produces: nothing

**Security flag:** `none`

- [x] **Step 1: Find every reference.** Run `grep -rniE "design spec|the spec|spec drift|Deviations from this" docfx --include=*.md | grep -v reference/api` and `git grep -n "spec-drift" -- docfx README.md`. Record the list; the second command must show no inbound link to `#spec-drift` from any page other than the status page itself.
- [x] **Step 2: Reword each hit.** Replace "the design spec says/states/records/keeps/leaves/resolves X" with X stated as the framework's rule or reason, in the same place in the sentence. Examples of the required transformation: "The design spec's rule is that no exception leaves a Unity callback" → "The rule is that no exception leaves a Unity callback"; "The design spec states that `SafePatch` failures never abort other patches" → "`SafePatch` failures never abort other patches"; "The design spec describes the framework as derived from an earlier framework written for a different game" → "The framework is derived from an earlier framework written for a different game". Add no new claim and drop none; if a sentence only cites the spec and states nothing, delete it.
- [x] **Step 3: Status page.** Delete the section `## Spec drift` (heading and body). Add these three bullets to the end of the status page's existing limitations lists, under the `## Plugin` heading, in the same bullet style: `- The overlay window is not resizable.`, `- <xref:MQDFramework.UI.StyleManager> values are fixed.`, `- There is no module-toggle UI in the overlay (<xref:MQDFramework.HarmonyModule> does not use `SafePatch`).` Do not edit the verification sections.
- [x] **Step 4: Verify.** `grep -rniE "design spec|spec drift" docfx --include=*.md | grep -v reference/api` returns nothing; docs build passes with 0 warnings.

---

### Task 2: One home for the in-game status

**Files:**
- Modify: `README.md`, `docfx/index.md`, `docfx/explanation/what-and-why.md`, `docfx/how-to/find-objects.md`, `docfx/reference/post-release-gaps.md`

**Interfaces:**
- Consumes: nothing
- Produces: nothing

**Security flag:** `none`

- [x] **Step 1: List the range mentions.** `grep -rnE "M1[-–]M?1[0-9]|M1 to M1[0-9]|M1[0-9] (has|have|and M1)" README.md docfx --include=*.md | grep -v reference/api`. Expected hits outside `status-and-known-issues.md` and `how-to/run-manual-checks.md`: README line 5, `index.md` line 21, `what-and-why.md` last paragraph, `find-objects.md` line ~35, `post-release-gaps.md` the "In-game verification on the real game" row.
- [x] **Step 2: Replace each with the same pattern.** README and `index.md`: `Run in at least one Unity 2018.4 Mono game; other games are untested. See [Status and known issues](<existing link>).` (keep the existing absolute URL in the README, relative path in `index.md`). `what-and-why.md`: the sentence becomes `The framework has run in at least one Unity 2018.4 Mono game and other games are untested. See [Status and known issues](../reference/status-and-known-issues.md).` `find-objects.md`: `No in-game check covers `ObjectFinder`, so no in-game result is recorded for it` (keep the rest of the sentence unchanged). `post-release-gaps.md` row: `Re-run the checks in [Run the manual in-game checks](../how-to/run-manual-checks.md) on the real game; record results on the status page; recheck ScriptEngine and hot reload`.
- [x] **Step 3: Verify.** Re-run the Step 1 grep: hits only in `status-and-known-issues.md` and `run-manual-checks.md`. Docs build passes with 0 warnings.

---

### Task 3: Docs-build duplication and distribution-era wording

**Files:**
- Modify: `docfx/README.md`, `docfx/reference/repository-layout.md`, `docfx/how-to/publish-docs.md`, `docfx/how-to/publish-to-nexus.md`, `docfx/how-to/add-an-overlay-section.md`, `docfx/how-to/troubleshoot.md`

**Interfaces:**
- Consumes: nothing
- Produces: `how-to/publish-docs.md` heading `## Build the site locally` kept (canonical docs-build steps)

**Security flag:** `none`

- [x] **Step 1: `publish-docs.md` is canonical.** Make sure it contains, once each: the DocFX pin (`dotnet tool install -g docfx --version 2.78.4`), the `dotnet restore` prerequisite, the note that `docfx metadata` prints one known Core warning and `--warningsAsErrors` is only on `build`, the Git Bash exit-code (127) note, and the sentence that CI captures the metadata output and ignores only that known warning. Add any that are missing from the current text of `docfx/README.md` or `repository-layout.md#documentation-build`.
- [x] **Step 2: `docfx/README.md`.** Replace the body with: the title `# Docs build`, one sentence saying the site is generated with DocFX from XML doc comments in `src/` plus the hand-written pages in the four Diátaxis folders, a pointer sentence `Build and publish steps: [Build and publish the documentation](how-to/publish-docs.md).`, and the existing `## Layout` list unchanged. (This file is not published; the link is for repository readers.)
- [x] **Step 3: `repository-layout.md`.** Replace the whole `### Documentation build` subsection (heading and bullets) with one sentence linking `../how-to/publish-docs.md`; keep the `## Commands` table unchanged. In the `## Scripts` table add a row after `check-nuget-consumer.sh`: ``| `scripts/check-docs-theme.sh <site-dir>` | Checks a built documentation site for the PEAK-wiki theme (the extra template under `docfx/template/`). Prints `OK` and exits 0, or prints `FAIL` and exits 1. |`` (confirm the exit behaviour by reading the script and adjust the wording to what it does).
- [x] **Step 4: Nexus.** In `publish-to-nexus.md`, replace `Nexus is the only distribution target for the framework.` with `Nexus is where players find the framework; the GitHub release and the NuGet package are the other distribution channels.`
- [x] **Step 5: `add-an-overlay-section.md`.** In "Set up the project references" step 2, make the first option the package (`Reference the `MQDModding.MQDFramework` package (see [Reference the framework from NuGet](reference-the-framework-from-nuget.md))`) and move the loose-DLL option to "Offline, or without the package: reference `MQDFramework.dll` and `MQDFramework.Core.dll` from a release or from your own build as assembly references with `Private` set to `false`." Keep the sentence about `ProjectReference` inside this repository.
- [x] **Step 6: `troubleshoot.md`.** In "UnityEngine version mismatch", change "set by `UnityVersion` in `Directory.Build.props`" to "set by `UnityVersion` in `Directory.Build.props` for the framework itself, and in the mod's own `.csproj` for a mod made from the template". Delete the final history paragraph beginning "The `netstandard.dll`, `SymbolsNotFoundException` and `NullReferenceException` entries above were seen in a game" but keep its last sentence ("Known limitations and deferred items are listed in [Status and known issues](...).").
- [x] **Step 7: Verify.** `grep -rln "docfx metadata" . --include=*.md --exclude-dir=_site --exclude-dir=.superpowers --exclude-dir=docs` shows only `CLAUDE.md`, `docfx/README.md` (pointer only, no command), `docfx/how-to/publish-docs.md` and `docfx/reference/repository-layout.md` (Commands table row). Docs build passes with 0 warnings.

---

### Task 4a: Cross-check — modules and reload

**Files:**
- Create: `SCRATCH/xcheck-modules.md`

**Interfaces:**
- Consumes: nothing
- Produces: `SCRATCH/xcheck-modules.md`, a Markdown table with columns `Page:line | Claim | Source (file:line) | Verdict | Fix (for doc-wrong) or note`

**Security flag:** `none`

**Does NOT cover:** claims about running-game behaviour (verdict `not checkable`).

- [x] **Step 1: Read** `docfx/reference/modules-and-mods.md` fully, and the type-level claims (names, signatures, behaviours, messages) in `docfx/how-to/write-a-module.md`, `docfx/how-to/make-a-mod-reload-safe.md` and `docfx/how-to/set-up-hot-reload.md` ("Use a mod without ReloadableMod" section).
- [x] **Step 2: Verify each checkable claim against** `src/MQDFramework.Core/Modding/`, `src/MQDFramework/Reload/`, `src/MQDFramework/HarmonyModule.cs` and neighbours: type and member names, parameter lists, return values, which methods throw, exact log messages, Harmony id formats, duplicate-name behaviour, cleanup order, and every `[text](#anchor)` link target heading on the pages.
- [x] **Step 3: Write the table** to `SCRATCH/xcheck-modules.md`: one row per claim checked that is `doc-wrong`, `code-wrong` or `not checkable`, plus a final line `Checked N claims; M ok.` For each `doc-wrong` row give the exact replacement text. Do not edit any repository file.
- [x] **Step 4: Verify.** The file exists, every `doc-wrong` row has a source `file:line` that exists (spot-check three with `sed -n`).

---

### Task 4b: Cross-check — overlay and settings

**Files:**
- Create: `SCRATCH/xcheck-overlay.md`

**Interfaces:**
- Consumes: nothing
- Produces: `SCRATCH/xcheck-overlay.md` in the same table format as Task 4a

**Security flag:** `none`

**Does NOT cover:** claims about running-game behaviour (verdict `not checkable`).

- [x] **Step 1: Read** `docfx/reference/overlay-and-ui.md`, `docfx/reference/settings.md`, `docfx/how-to/work-with-settings.md`, `docfx/how-to/add-an-overlay-section.md` (after Task 3's edit).
- [x] **Step 2: Verify against** `src/MQDFramework/UI/`, `src/MQDFramework/Overlay*`, `src/MQDFramework/ConfigBinder.cs`, `src/MQDFramework.Core/Config/`, `src/MQDFramework.Core/UI/`: widget names and signatures, defaults and clamps in the settings table, section names (`Overlay`, `Logging`, `Debug`), the config file name, error-rate-limit interval, window behaviour, every `[text](#anchor)` target heading.
- [x] **Step 3: Write the table** to `SCRATCH/xcheck-overlay.md` as in Task 4a Step 3. Do not edit any repository file.
- [x] **Step 4: Verify.** As Task 4a Step 4.

---

### Task 4c: Cross-check — diagnostics, dumps, patching

**Files:**
- Create: `SCRATCH/xcheck-diagnostics.md`

**Interfaces:**
- Consumes: nothing
- Produces: `SCRATCH/xcheck-diagnostics.md` in the same table format as Task 4a

**Security flag:** `none`

**Does NOT cover:** claims about running-game behaviour (verdict `not checkable`).

- [x] **Step 1: Read** `docfx/reference/diagnostics-formats.md`, `docfx/how-to/dump-a-scene.md`, `docfx/how-to/dump-a-type.md`, `docfx/how-to/find-objects.md`, `docfx/how-to/apply-a-patch-safely.md`.
- [x] **Step 2: Verify against** `src/MQDFramework.Core/Diagnostics/`, `src/MQDFramework/Helpers/`, `src/MQDFramework/Patching/`: output formats and markers (`[inactive]`, truncation footer text), limits (`MaxNodes`, depth, value length, collection items, total lines), file name patterns and dump folder, `SafePatch` outcomes and log lines, `PatchReport` text, `ObjectFinder` method names and behaviour, every `[text](#anchor)` target heading.
- [x] **Step 3: Write the table** to `SCRATCH/xcheck-diagnostics.md` as in Task 4a Step 3. Do not edit any repository file.
- [x] **Step 4: Verify.** As Task 4a Step 4.

---

### Task 4d: Cross-check — bundles and content

**Files:**
- Create: `SCRATCH/xcheck-bundles.md`

**Interfaces:**
- Consumes: nothing
- Produces: `SCRATCH/xcheck-bundles.md` in the same table format as Task 4a

**Security flag:** `none`

**Does NOT cover:** claims about running-game behaviour, including Unity bundle file locking (verdict `not checkable`).

- [x] **Step 1: Read** `docfx/how-to/load-asset-bundles.md`, `docfx/how-to/use-the-content-registry.md`, and the `ReloadableMod` content members (`RegisterContent`, `Bundles`) described in `docfx/reference/modules-and-mods.md` and `docfx/reference/glossary.md`.
- [x] **Step 2: Verify against** `src/MQDFramework/Assets/BundleLoader.cs`, `src/MQDFramework.Core/Content/`, `src/MQDFramework/Reload/ReloadableMod*.cs`, and `samples/SampleMod/SampleModPlugin.cs`: method names and signatures, which loader (`LoadFromFile`, `LoadFromStream`, `LoadEmbedded`) takes over a bundle, `HeldByNewerGeneration`, generation ordering, exact log message texts, content id rules, cleanup behaviour, every `[text](#anchor)` target heading, and that every `[!code-csharp]` region name used on these pages exists in the sample.
- [x] **Step 3: Write the table** to `SCRATCH/xcheck-bundles.md` as in Task 4a Step 3. Do not edit any repository file.
- [x] **Step 4: Verify.** As Task 4a Step 4.

---

### Task 5: Apply the `doc-wrong` fixes

**Files:**
- Modify: the pages named in the `doc-wrong` rows of the four findings files

**Interfaces:**
- Consumes: `SCRATCH/xcheck-modules.md`, `SCRATCH/xcheck-overlay.md`, `SCRATCH/xcheck-diagnostics.md`, `SCRATCH/xcheck-bundles.md` (tables as defined in Task 4a)
- Produces: `SCRATCH/xcheck-summary.md` listing every `code-wrong` and `not checkable` row for the final report

**Security flag:** `none`

- [x] **Step 1: For each `doc-wrong` row**, open the cited source `file:line`, confirm it contradicts the claim, then apply the row's replacement text to the page (adjusting wording if the replacement does not fit the sentence). A row whose source citation does not confirm the finding is skipped and listed in the summary as `rejected`.
- [x] **Step 2: Keep invariants.** Do not rename a protected heading from Global Constraints; keep the `Settings` table layout; edit `settings.md` values only to match `new FrameworkSettings()` defaults.
- [x] **Step 3: Write `SCRATCH/xcheck-summary.md`**: counts per group (`ok`, `doc-wrong` fixed, `rejected`, `code-wrong`, `not checkable`), then every `code-wrong`, `rejected` and `not checkable` row verbatim.
- [x] **Step 4: Verify.** `dotnet test tests/MQDFramework.Tests -c Release` passes (this includes `ConfigurationDocsTests`); docs build passes with 0 warnings.

---

### Task 6: Delete finished plans and specs

**Files:**
- Delete: `docs/plans/2026-12-07-diataxis-docs.md`, `docs/plans/2026-12-07-mqdframework.md`, `docs/plans/2026-12-08-adopter-docs-and-template-ci.md`, `docs/plans/2026-12-08-magequit-walkthrough-report.md`, `docs/plans/2026-12-08-mqdapi-ports.md`, `docs/plans/2026-12-08-template-polish.md`, `docs/plans/2026-12-09-nuget-publishing.md`, `docs/plans/2026-12-10-content-helpers.md`, `docs/plans/2026-12-10-docs-refinement.md`, `docs/specs/2026-12-07-diataxis-docs-design.md`, `docs/specs/2026-12-08-adopter-docs-and-template-ci-design.md`, `docs/specs/2026-12-08-mqdapi-ports-design.md`, `docs/specs/2026-12-08-peakmodding-ideas-design.md`
- Modify: `CLAUDE.md`, `PROGRESS.md`, `README.md`, `docfx/reference/repository-layout.md`, and any file found by Step 1

**Interfaces:**
- Consumes: nothing
- Produces: nothing

**Security flag:** `none`

**Does NOT cover:** this pass's own plan file and the three kept specs, which stay.

- [x] **Step 1: Inventory references before deleting.** `git grep -nE "docs/(plans|specs)|2026-12-0[0-9]-[a-z-]+(-design)?\.md" -- . ':!docs/plans' ':!docs/specs'` and the same for `src/**/README.md`. Record every hit.
- [x] **Step 2: Delete** the 13 files above with `git rm`.
- [x] **Step 3: Fix each recorded reference.**
  - `CLAUDE.md` line 4: `Spec: docs/specs/. Plan: docs/plans/. Progress: PROGRESS.md.` → `Design: docs/specs/2026-12-07-mqdframework-design.md. Progress: PROGRESS.md.`
  - `PROGRESS.md`: keep its `Design:` link (kept file); remove any link to a deleted plan or spec, keeping the item text.
  - `docfx/reference/repository-layout.md` `docs/` row: `Internal design documents (`specs/`) that are not published.`
  - Any other hit: drop the link or reword so it does not point at a deleted file.
- [x] **Step 4: Verify.** `git grep -nE "docs/(plans|specs)/"` returns only links to `docs/specs/2026-12-07-mqdframework-design.md`, `docs/specs/2026-12-10-docs-refinement-design.md`, `docs/specs/2026-12-10-docs-audit-pass-2-design.md` and this plan; `ls docs/plans docs/specs` shows exactly the kept files; docs build passes with 0 warnings.

---

### Task 7: Final verification

**Files:**
- Read only

**Interfaces:**
- Consumes: edited docs from Tasks 1 to 6, `SCRATCH/xcheck-summary.md`
- Produces: a pass/fail report

**Security flag:** `none`

- [x] **Step 1: Build and test.** Docs build with 0 warnings; `dotnet test tests/MQDFramework.Tests -c Release` passes; `dotnet format MQDFramework.sln --verify-no-changes --severity warn` passes.
- [x] **Step 2: Greps from the spec.** `grep -rniE "design spec" docfx --include=*.md | grep -v reference/api` returns nothing; the M-range grep from Task 2 hits only the status page and `run-manual-checks.md`; the Task 6 Step 4 grep is clean.
- [x] **Step 3: Anchors.** For every `.md#anchor` link in `docfx/**/*.md` and every `oneautumnmango.github.io/MQDFramework/...#anchor` link in `README.md`, `docfx/index.md` and `../MQDTemplate/{README,CONTRIBUTING}.md`, confirm the id exists in the built `docfx/_site` HTML. Expected: zero misses.
- [x] **Step 4: Report.** `git status --short`; the `xcheck-summary.md` contents; list any `code-wrong` and `not checkable` rows for the user; wait for the user to ask for a commit.
