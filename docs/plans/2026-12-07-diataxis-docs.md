# Diátaxis Documentation Restructure Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers-optimized:subagent-driven-development (recommended) or superpowers-optimized:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace `docfx/articles/` and the loose `docs/` files with a four-quadrant (tutorials / how-to / reference / explanation) DocFX site, with no fact lost and one home per fact.
**Architecture:** Four folders under `docfx/`, each with `index.md` and `toc.yml`. The generated API moves to `docfx/reference/api`. Old articles stay in place (and orphaned) until the last task so every task starts from a working repo; the last task deletes them and gates the whole site with `--warningsAsErrors`.
**Tech Stack:** Markdown, DocFX 2.78.4 (`modern` template), xUnit (one docs test), `dotnet` 9 SDK, PowerShell/Git Bash.
**Spec:** `docs/specs/2026-12-07-diataxis-docs-design.md` (its page tables and "Coverage map" decide what goes where; where this plan and the spec conflict, the spec wins).
**Assumptions:** Assumes the in-game checks stay NOT RUN and no game is available — will NOT work if a tutorial step needs a running game (none may). Assumes `docfx` 2.78.4 can be installed (`dotnet tool install -g docfx --version 2.78.4`). Run docfx from PowerShell, not Git Bash (the Git Bash shim returns 127).

## Global Constraints

- Page folders and file names are exactly those in the spec's tables. Front matter is `---\ntitle: <Title>\n---` only.
- Quadrant rules (spec "Rules for every page"): tutorials = one fixed path ending in a build/test result; how-to = goal title + prerequisites + numbered steps, no background; reference = neutral description, no instruction or rationale; explanation = prose, no step lists.
- One home per fact: defaults, setting names, file paths, command lines, `SafePatch` outcome names, dump formats are stated in Reference only; other pages link.
- The "not run in a game" caveat is written once, in `reference/status-and-known-issues.md`. Elsewhere a page says in one clause that behaviour is unverified in-game and links `../reference/status-and-known-issues.md`. No `> [!NOTE]`/`[!IMPORTANT]` banners repeating it.
- Cross-page links target a page (relative `.md` path), never an anchor on another page. In-page anchors are fine.
- First mention of an API type on a page uses `<xref:Full.Type.Name>`. Code is included with `[!code-csharp[](../../path/File.cs#region)]` from compiled files (same relative depth as the old `articles/` pages), never pasted.
- Settings table rows keep the shape `| \`Name\` | \`default\` | ... |` (the docs test parses it).
- Commit trailer on every commit: `Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>`.
- Moving files: use `git mv` for the four 1:1 moves (named in Tasks 7 and 8) so history follows; then edit.

## Review Focus

1. A moved page keeps a link to a deleted path (`articles/...`, `docs/manual-test.md`, `docs/known-issues.md`). Expected: Task 9 grep finds none outside `.superpowers/`, `docfx/_site`, `docs/plans`, `docs/specs`.
2. Stale generated output: old `docfx/api` and `docfx/_site` left behind confuse the build. Expected: both deleted before the first verifying build (Task 1) and ignored via `.gitignore`.
3. The docs test silently stops guarding the settings table after the move. Expected: it fails with "Missing ..." until `reference/settings.md` exists (Task 2, Step 2) and checks that file afterwards.
4. A fact now duplicated across pages and drifting (setting defaults, outcome names). Expected: Task 9 single-source greps find definitions in one page only.
5. Moved checklist keeps its own `PASS/FAIL/NOT RUN` status lines, giving two status homes. Expected: status lines live only in `reference/status-and-known-issues.md`.

---

## File Structure

New: `docfx/{tutorials,how-to,reference,explanation}/` (each `index.md`, `toc.yml`, pages per the spec). Modified: `docfx/docfx.json`, `docfx/toc.yml`, `docfx/index.md`, `docfx/README.md`, `.gitignore`, `README.md`, `CLAUDE.md`, `PROGRESS.md`, `tests/MQDFramework.Tests/Docs/ConfigurationDocsTests.cs`. Deleted (Task 9): `docfx/articles/`. Moved: `docs/manual-test.md` → `docfx/how-to/run-manual-checks.md`, `docs/known-issues.md` → `docfx/reference/status-and-known-issues.md`, `docfx/articles/troubleshooting.md` → `docfx/how-to/troubleshoot.md`, `docfx/articles/first-day-with-a-real-build.md` → `docfx/how-to/start-on-a-real-build.md`.

### Task 1: Scaffold the four sections and the build config

**Files:**
- Modify: `docfx/docfx.json`, `docfx/toc.yml`, `.gitignore`, `docfx/README.md`
- Create: `docfx/{tutorials,how-to,reference,explanation}/index.md`, `docfx/{tutorials,how-to,reference,explanation}/toc.yml`

**Interfaces:**
- Consumes: nothing
- Produces: the four folders and toc files that later tasks add entries to; metadata output at `docfx/reference/api`.

**Security flag:** `none`

- [ ] **Step 1: Confirm the baseline build.** Remove old output (`docfx/api`, `docfx/_site`), then in PowerShell: `dotnet restore MQDFramework.sln; docfx metadata docfx/docfx.json; docfx build docfx/docfx.json --warningsAsErrors`. If `docfx` is missing, run `dotnet tool install -g docfx --version 2.78.4` first. Expected: build succeeds (metadata prints one known "without a matching metadata reference" warning).
- [ ] **Step 2: Edit `docfx/docfx.json`.** Metadata `output` → `reference/api`. Build `content.files` → `["articles/**/*.md","{tutorials,how-to,reference,explanation}/**/*.md","reference/api/**/*.yml","index.md","toc.yml","articles/toc.yml","{tutorials,how-to,reference,explanation}/toc.yml"]` (the `articles` entries are temporary, removed in Task 9). Add `reference/api/` to `.gitignore` and remove the `docfx/api/` line.
- [ ] **Step 3: Replace `docfx/toc.yml`** with four entries: `Tutorials` → `tutorials/`, `How-to guides` → `how-to/`, `Reference` → `reference/`, `Explanation` → `explanation/`.
- [ ] **Step 4: Create each `index.md` and `toc.yml`.** `index.md`: title and a two-sentence statement of the quadrant's purpose (tutorials: learn by doing a fixed path; how-to: steps for a specific goal; reference: facts to look up; explanation: background and design reasoning), then an empty "Pages" list to be filled by later tasks. `toc.yml`: first entry `- name: Overview` / `href: index.md`. `reference/toc.yml` also ends with `- name: API reference` / `href: api/`.
- [ ] **Step 5: Update `docfx/README.md`** paths (`docfx/api` → `docfx/reference/api`; layout list now names the four folders; `articles/` entry removed in Task 9).
- [ ] **Step 6: Verify.** Rerun the Step 1 commands. Expected: succeeds; `docfx/_site/reference/api/` exists; four section tabs in `docfx/_site/toc.html`.
- [ ] **Step 7: Commit** `git add -A docfx .gitignore && git commit -m "Docs: scaffold Diátaxis sections"` (plus trailer).

### Task 2: Reference — settings, and the docs test follows it

**Files:**
- Create: `docfx/reference/settings.md`
- Modify: `tests/MQDFramework.Tests/Docs/ConfigurationDocsTests.cs`, `docfx/reference/toc.yml`, `docfx/reference/index.md`

**Interfaces:**
- Consumes: nothing
- Produces: `reference/settings.md` containing the only settings table (rows `| \`Name\` | \`default\` | ...`), sections for config file location, normalization, invalid `ToggleKey`.

**Security flag:** `none`

- [ ] **Step 1: Retarget the test.** In `ConfigurationDocsTests`, change `ArticleParts` to `{ "docfx", "reference", "settings.md" }` and the class summary and failure message to say `settings.md`.
- [ ] **Step 2: Run to verify it fails.** `dotnet test tests/MQDFramework.Tests -c Release --filter FullyQualifiedName~ConfigurationDocsTests`. Expected: FAIL with "Missing ...settings.md".
- [ ] **Step 3: Write `reference/settings.md`** from `articles/configuration.md` sections "Where the file lives", "Settings", "Normalization", "Invalid ToggleKey" (keep the table byte-for-byte, same defaults). Reference voice only: describe, do not instruct. Add toc and index entries.
- [ ] **Step 4: Run to verify it passes.** Same command. Expected: PASS (2 tests). Then full `dotnet test tests/MQDFramework.Tests -c Release`: all pass.
- [ ] **Step 5: Commit** `Docs: reference/settings.md and retarget docs test`.

### Task 3: Reference — remaining pages

**Files:**
- Create: `docfx/reference/{compatibility,modules-and-mods,overlay-and-ui,diagnostics-formats,repository-layout,glossary}.md`
- Modify: `docfx/reference/toc.yml`, `docfx/reference/index.md`

**Interfaces:**
- Consumes: nothing
- Produces: the reference pages other tasks link to (`../reference/<name>.md`). `repository-layout.md` is the single home of build/test/format commands, workflows, code style, and the docs-build commands.

**Security flag:** `none`

- [ ] **Step 1: `compatibility.md`** from getting-started "Prerequisites" (Mono vs IL2CPP, BepInEx 5.4.x, .NET SDK/targets) as a table plus the `netstandard.dll` requirement.
- [ ] **Step 2: `modules-and-mods.md`** from modules: "The types", "Lifecycle of BaseModule" (as a table), "ModuleManager and ModManager", "Patch contexts" (description only). Rationale sentences go to Task 4's explanation page; leave them out here.
- [ ] **Step 3: `overlay-and-ui.md`** from overlay-and-ui (window, registry and ordering, widgets list, colours, log panel, behaviour when a draw callback throws, self-test entries, Tools panel) and the Tools panel part of debugging-helpers. Keep the code includes. State behaviours, drop the "has not been run" sentences (they live in Status).
- [ ] **Step 4: `diagnostics-formats.md`** from debugging-helpers: SceneDumper output location, text format, JSON format, limits and truncation footer; ReflectionDumper output format, options, hard caps, collections; SafePatch outcomes, rollback, report fields. Drop the usage steps (Task 7).
- [ ] **Step 5: `repository-layout.md`** from contributing "Commands", "Code style", "Continuous integration", README "Build, test, deploy" and "Documentation" (commands), `docfx/README.md` layout; directories, scripts, the three workflows.
- [ ] **Step 6: `glossary.md`** from concepts "Glossary", unchanged entries.
- [ ] **Step 7: Add the six pages to `reference/toc.yml` and the Pages list in `reference/index.md`** (order: compatibility, settings, modules-and-mods, overlay-and-ui, diagnostics-formats, repository-layout, status-and-known-issues, glossary, then API reference).
- [ ] **Step 8: Verify.** Rebuild (PowerShell, no `--warningsAsErrors`): `docfx metadata docfx/docfx.json; docfx build docfx/docfx.json`. Expected: only warnings are invalid links to pages created in later tasks (Task 4–8 pages) — list them and confirm each target is in the spec's tables. No pages in `reference/` contain a numbered step list: `Select-String -Path docfx/reference/*.md -Pattern '^\d+\. '` returns nothing.
- [ ] **Step 9: Commit** `Docs: reference pages`.

### Task 4: Explanation pages

**Files:**
- Create: `docfx/explanation/{what-and-why,architecture,mods-and-modules,error-handling,hot-reload}.md`
- Modify: `docfx/explanation/toc.yml`, `docfx/explanation/index.md`

**Interfaces:**
- Consumes: reference page paths from Task 3 (link targets only).
- Produces: nothing later tasks depend on beyond link targets.

**Security flag:** `none`

- [ ] **Step 1: `what-and-why.md`** from README intro and `docfx/index.md` summary: what the framework is, what it deliberately is not (no game code, Mono only), design intent from `docs/specs/2026-12-07-mqdframework-design.md`'s goals (read it; summarise, do not copy).
- [ ] **Step 2: `architecture.md`** from concepts "The three projects" (keep the dependency diagram and the type table with `<xref>`s), "Why Core is Unity-free", "Data flow".
- [ ] **Step 3: `mods-and-modules.md`**: the reasons for two levels and the lifecycle design, taken from the rationale sentences in modules.
- [ ] **Step 4: `error-handling.md`** from concepts "Error handling rules" plus the reasons draw callbacks and patches are isolated (overlay-and-ui "Errors in a draw callback", SafePatch). Link to Reference for exact behaviour.
- [ ] **Step 5: `hot-reload.md`** from hot-reload "What ReloadableMod does", "What is not cleaned up", "Reload order" (explain both orders and why `RegisterOrReplace` and per-build Harmony ids make it safe). Prose only; the checklist goes to Task 6.
- [ ] **Step 6: Verify.** No numbered lists in `docfx/explanation/*.md` (same `Select-String`); rebuild; only link warnings to Tasks 5–8 pages.
- [ ] **Step 7: Commit** `Docs: explanation pages`.

### Task 5: Tutorials

**Files:**
- Create: `docfx/tutorials/{first-mod,test-a-module}.md`
- Modify: `docfx/tutorials/toc.yml`, `docfx/tutorials/index.md`

**Interfaces:**
- Consumes: `samples/SampleMod/SampleModPlugin.cs` regions `register-mod`, `draw-ui`, `harmony-module`; `tests/MQDFramework.Tests/Helpers/{RecordingLog,FakePatchContextFactory}.cs`; `tests/.../Modding/BaseModuleTests.cs#failing-load-test`.
- Produces: nothing.

**Security flag:** `none`

- [ ] **Step 1: Write `first-mod.md`** from writing-a-mod steps 1–6 as one fixed path: create project (csproj as in the old article), declare plugin, register mod, draw section, build. The final step is "build succeeds and `<Name>.dll` exists in `bin/Release/net472`". Replace "see it in the overlay" with one sentence linking `../how-to/add-an-overlay-section.md` and `../reference/status-and-known-issues.md`. No choices, no rationale (link `../explanation/architecture.md`).
- [ ] **Step 2: Walk the tutorial literally** in a fresh directory under the scratchpad (copy `NuGet.config` and `Directory.Build.props` from the repo root if the csproj needs them; point the `HintPath`s at `src/MQDFramework*/bin/Release/...` after `dotnet build MQDFramework.sln -c Release`). Run `dotnet build -c Release`. Expected: `0 Error(s)`. Fix the page until the literal steps work.
- [ ] **Step 3: Write `test-a-module.md`**: create an xunit project referencing `MQDFramework.Core.dll`, copy the two fakes (included), write one test of a small module that throws in load, run `dotnet test`. Ends with the test passing. Package versions copied from `tests/MQDFramework.Tests/MQDFramework.Tests.csproj`; no `record`/`init`/ranges.
- [ ] **Step 4: Walk it literally** the same way. Expected: `Passed!  - Failed: 0, Passed: 1`.
- [ ] **Step 5: Update `tutorials/toc.yml` and `index.md`; rebuild; commit** `Docs: tutorials`.

### Task 6: How-to — install, deploy, settings, overlay, modules, hot reload

**Files:**
- Create: `docfx/how-to/{install-framework,deploy-automatically,work-with-settings,add-an-overlay-section,write-a-module,set-up-hot-reload,make-a-mod-reload-safe}.md`
- Modify: `docfx/how-to/toc.yml`, `docfx/how-to/index.md`

**Interfaces:**
- Consumes: reference page paths (links only).
- Produces: `how-to/install-framework.md` (linked from tutorials and troubleshoot).

**Security flag:** `none`

- [ ] **Step 1: `install-framework.md`**: install BepInEx, install from a release, build from source, confirm it loads, open the overlay (getting-started). Prerequisites link `../reference/compatibility.md`; "Confirm" steps name the log line and link Status for verification state.
- [ ] **Step 2: `deploy-automatically.md`**: `DeployDir` setup (getting-started "Deploy automatically").
- [ ] **Step 3: `work-with-settings.md`**: reading settings from code (configuration "Reading settings from code"); verify the described API against `src/MQDFramework.Core/Config` and the config binder before writing. Link `../reference/settings.md` for keys; do not restate defaults.
- [ ] **Step 4: `add-an-overlay-section.md`** from overlay-and-ui "Widgets" and writing-a-mod steps 4 and 6: register a UI entry, use widgets, what to expect (one clause + Status link).
- [ ] **Step 5: `write-a-module.md`** from modules: subclass `BaseModule`, register with `ModuleManager`, apply patches through the patch context; include `harmony-module` region.
- [ ] **Step 6: `set-up-hot-reload.md`** from hot-reload "Setting up ScriptEngine" and writing-a-mod "Without ReloadableMod"; `make-a-mod-reload-safe.md` from the "Reload-safe checklist". Link `../explanation/hot-reload.md`; no description of internals.
- [ ] **Step 7: Update `how-to/toc.yml` and `index.md`; check** every page opens with prerequisites and uses numbered steps; titles start with a verb (Install, Deploy, Work with, Add, Write, Set up, Make). Rebuild.
- [ ] **Step 8: Commit** `Docs: how-to guides (setup, settings, overlay, modules, hot reload)`.

### Task 7: How-to — debugging helpers, troubleshooting, real build

**Files:**
- Create: `docfx/how-to/{find-objects,dump-a-scene,dump-a-type,apply-a-patch-safely}.md`
- Move+edit: `docfx/articles/troubleshooting.md` → `docfx/how-to/troubleshoot.md`; `docfx/articles/first-day-with-a-real-build.md` → `docfx/how-to/start-on-a-real-build.md`
- Modify: `docfx/how-to/toc.yml`, `docfx/how-to/index.md`

**Interfaces:**
- Consumes: `../reference/diagnostics-formats.md`, `../reference/overlay-and-ui.md` (links only).
- Produces: nothing.

**Security flag:** `none`

- [ ] **Step 1: Four helper how-tos** from the usage parts of debugging-helpers: each states the goal, prerequisites, numbered steps (via the Tools panel or code), and links the format/limit details to `../reference/diagnostics-formats.md`. `apply-a-patch-safely.md` tells how to read the report but names outcomes only by linking Reference.
- [ ] **Step 2: `git mv` and edit `troubleshoot.md`**: keep the symptom headings; replace the `docs/known-issues.md` mentions with a link to `../reference/status-and-known-issues.md`; the `netstandard.dll` fallback text stays here as the fix, linking Status for its unverified state.
- [ ] **Step 3: `git mv` and edit `start-on-a-real-build.md`**: steps stay; `docs/manual-test.md` mentions become a link to `run-manual-checks.md`; results are recorded in `../reference/status-and-known-issues.md`.
- [ ] **Step 4: Update toc/index; rebuild; commit** `Docs: how-to guides (debugging, troubleshooting, real build)`.

### Task 8: How-to — manual checks and contributor guides; Status page

**Files:**
- Move+edit: `docs/manual-test.md` → `docfx/how-to/run-manual-checks.md`; `docs/known-issues.md` → `docfx/reference/status-and-known-issues.md`
- Create: `docfx/how-to/{run-unit-tests,release,publish-docs}.md`
- Modify: `docfx/how-to/toc.yml`, `docfx/how-to/index.md`, `docfx/reference/toc.yml`

**Interfaces:**
- Consumes: `../reference/repository-layout.md` (commands live there).
- Produces: `reference/status-and-known-issues.md` — the one home of the caveat, containing a results table (one row per check M1–M10, M3b with status `NOT RUN`) followed by the former known-issues content.

**Security flag:** `none`

- [ ] **Step 1: `git mv docs/manual-test.md docfx/how-to/run-manual-checks.md`.** Add front matter, keep setup and each check's steps, delete every per-check `PASS/FAIL/NOT RUN` status line and the sentences claiming status; add "record the result in `../reference/status-and-known-issues.md`". Fix its link to the old hot-reload article → `../explanation/hot-reload.md`.
- [ ] **Step 2: `git mv docs/known-issues.md docfx/reference/status-and-known-issues.md`.** Add front matter; prepend a "Verification status" section: what is verified locally (build, unit tests, format, docs build), what has never run (three workflows, no remote), the results table (statuses taken from the old per-check lines — read them before deleting; all are currently `NOT RUN`). Replace `docs/manual-test.md` mentions with links.
- [ ] **Step 3: Contributor how-tos.** `run-unit-tests.md` (run tests, lint; what the tests do and do not cover, from testing "Core unit tests"); `release.md` (CLAUDE.md "Release" steps and contributing "Releasing"); `publish-docs.md` (build locally, enable GitHub Pages; commands link to `repository-layout.md`, not repeated beyond the numbered step needed).
- [ ] **Step 4: Update toc/index; rebuild; commit** `Docs: manual checks, status page, contributor guides`.

### Task 9: Landing page, README, inbound links, remove old articles, final gate

**Files:**
- Modify: `docfx/index.md`, `README.md`, `CLAUDE.md`, `PROGRESS.md`, `docfx/README.md`, `docfx/docfx.json`
- Delete: `docfx/articles/` (all remaining files)

**Interfaces:**
- Consumes: every page from Tasks 2–8.
- Produces: the finished site.

**Security flag:** `none`

- [ ] **Step 1: `docfx/index.md`**: keep `_layout: landing`; one-paragraph summary; four doors (Tutorials, How-to guides, Reference, Explanation) each with one line and a link to its `index.md`; `[API reference](xref:MQDFramework.Modding)` in the Reference door.
- [ ] **Step 2: `README.md`**: one-paragraph summary; four repo-relative links (`docfx/tutorials/index.md`, ...); the build/test commands block; one sentence on status linking `docfx/reference/status-and-known-issues.md`. Remove "What is built", "Documentation" and "Status of verification" sections (content already placed per the spec's coverage map).
- [ ] **Step 3: Repoint links.** `CLAUDE.md` line "Manual in-game checks" → `docfx/how-to/run-manual-checks.md`; `PROGRESS.md` known-issues link → `docfx/reference/status-and-known-issues.md`; `docfx/README.md` layout lists the four folders, drop `articles/`.
- [ ] **Step 4: Coverage check.** For every row of the spec's "Coverage map", confirm each old heading's key terms appear in its new page (`Select-String` one distinctive term per old heading against the named new page; list any miss and fix the page). Do this before deleting.
- [ ] **Step 5: `git rm -r docfx/articles`**; in `docfx/docfx.json` remove the `articles/**/*.md` and `articles/toc.yml` entries.
- [ ] **Step 6: Gate.** In PowerShell from the repo root: delete `docfx/_site` and `docfx/reference/api`; `dotnet restore MQDFramework.sln; docfx metadata docfx/docfx.json; docfx build docfx/docfx.json --warningsAsErrors; dotnet build MQDFramework.sln -c Release; dotnet test tests/MQDFramework.Tests -c Release; dotnet format MQDFramework.sln --verify-no-changes --severity warn`. Expected: docfx build with 0 warnings and 0 errors; build 0 errors; all tests pass; format clean.
- [ ] **Step 7: Single-source and stale-path greps.** (a) For each public member name in `FrameworkSettings` and each `SafePatch` outcome name, `Select-String -Path docfx/tutorials,docfx/how-to,docfx/reference,docfx/explanation -Pattern <name> -Recurse`: any default value or format detail must appear only in `reference/settings.md` / `reference/diagnostics-formats.md`; fix duplicates. (b) `Select-String -Pattern 'docfx/articles|articles/|docs/manual-test|docs/known-issues|docfx/api\b'` over the repo excluding `.superpowers`, `docfx/_site`, `docs/plans`, `docs/specs`, `.git`, `bin`, `obj`: expected no output. (c) `Select-String -Pattern 'NOT RUN|not been run|has not been exercised'` over the four folders: expected hits only in `reference/status-and-known-issues.md` and single-clause links elsewhere (no banners).
- [ ] **Step 8: Read the site.** Open `docfx/_site/index.html` via `docfx serve docfx/_site` in the built-in browser; check the four tabs, one page per quadrant, and a search for `ToggleKey` returning the Reference page first.
- [ ] **Step 9: Update `PROGRESS.md`** with a line "10. Docs restructured on Diátaxis"; commit `Docs: restructure on the Diátaxis model` (plus trailer).
