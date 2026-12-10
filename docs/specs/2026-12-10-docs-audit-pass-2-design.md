# Documentation audit, pass 2: design

Date: 2026-12-10. Status: approved design, awaiting spec review. Follows `2026-12-10-docs-refinement-design.md` (pass 1), which covered onboarding, install, release and status pages and left the pages below unread or unchecked.

## Goals

1. No published page depends on an unpublished document (the design spec).
2. The in-game verification status is stated in one place; other pages link to it.
3. Docs-build instructions have one canonical page.
4. Pages written before NuGet publishing stop describing the old distribution picture.
5. Every checkable claim on the API-facing pages (names, defaults, messages, limits, anchors) matches `src/`.
6. Finished plans and specs no longer clutter `docs/`, with no dangling link left behind.

## Non-goals

- No code changes. A claim that is right in the docs but wrong in the code is reported to the user, not fixed.
- No new in-game runs; in-game claims are marked "not checkable from source".
- `.superpowers/` (gitignored local scratch) is not touched.
- No change to the two pass-1 documents' conclusions.

## Design

### 1. Spec references (published pages)

Pages: `explanation/architecture.md`, `error-handling.md`, `hot-reload.md`, `mods-and-modules.md`, `what-and-why.md`, `reference/status-and-known-issues.md`.

- Replace "the design spec says/states/records X" with X stated as the framework's rule or reason. No new claims are added.
- Remove the `## Spec drift` section of the status page. Move its three deviations (overlay not resizable; `StyleManager` values fixed; no module-toggle UI) into the status page's Known limitations list as plain bullets.
- `what-and-why.md` "Where it comes from" keeps the facts (derived from an earlier framework for another game, generic shell first, game code deferred) without citing the spec.

### 2. In-game status wording

- Check ranges (`M1-M10`, `M1-M11`, "M12 and M13 not run") appear only in `reference/status-and-known-issues.md` and `how-to/run-manual-checks.md`.
- `README.md`, `docfx/index.md`, `explanation/what-and-why.md`, `how-to/find-objects.md`, `reference/post-release-gaps.md` say the framework has run in at least one Unity 2018.4 Mono game, other games are untested, and link to the status page. `find-objects` keeps its statement that no in-game check covers `ObjectFinder` without citing a range.

### 3. Docs-build instructions

- Canonical: `how-to/publish-docs.md` (steps, DocFX version pin, the expected `docfx metadata` warning, the Git Bash exit-code note).
- `docfx/README.md` becomes a short pointer to that page plus the one-line folder layout it already shares with `repository-layout`.
- `reference/repository-layout.md` keeps the Commands table and replaces the "Documentation build" subsection with a link to the how-to.
- `CLAUDE.md` and the README/`index.md` quickstart blocks stay (single-line commands).

### 4. Distribution-era wording

- `how-to/publish-to-nexus.md`: replace "Nexus is the only distribution target for the framework" with a sentence naming Nexus as where players find it and the GitHub release and NuGet package as the other channels.
- `how-to/add-an-overlay-section.md` "Set up the project references": the `MQDModding.MQDFramework` package reference first, loose DLLs as the offline fallback.
- `reference/repository-layout.md`: add `check-docs-theme.sh` to the Scripts table.
- `how-to/troubleshoot.md`: `UnityVersion` is set in `Directory.Build.props` for framework contributors and in the mod's csproj for template mods; drop the history sentence at the end ("The `netstandard.dll`, ... entries above were seen in a game ...") only if the status page already records problems 1 to 3 (it does).

### 5. API cross-check

Four read-only verifier passes, one per page group, each against the matching `src/` code:

| Group | Pages |
| --- | --- |
| Modules and reload | `reference/modules-and-mods.md`, `how-to/write-a-module.md`, `how-to/make-a-mod-reload-safe.md`, `how-to/set-up-hot-reload.md` (claims about types only) |
| Overlay and settings | `reference/overlay-and-ui.md`, `reference/settings.md`, `how-to/work-with-settings.md`, `how-to/add-an-overlay-section.md` |
| Diagnostics, dumps, patching | `reference/diagnostics-formats.md`, `how-to/dump-a-scene.md`, `dump-a-type.md`, `find-objects.md`, `apply-a-patch-safely.md` |
| Bundles and content | `how-to/load-asset-bundles.md`, `how-to/use-the-content-registry.md`, the matching parts of `reference/modules-and-mods.md` (ReloadableMod content members) |

Each verifier returns a table of findings: page and line, claim, source location, verdict. Verdicts: `ok`, `doc-wrong` (docs disagree with the code; fix the docs), `code-wrong` (docs state sensible behaviour the code violates; report only), `not checkable` (needs a running game). `doc-wrong` findings are fixed in the docs; `code-wrong` and `not checkable` findings go in the final report.

### 6. Plans and specs

- Delete `docs/plans/*` (all nine, including `2026-12-10-docs-refinement.md`) and every `docs/specs/*` file except `2026-12-07-mqdframework-design.md` (kept as the design record that `CLAUDE.md` and `PROGRESS.md` link to) and the two `2026-12-10-*` specs of these refinement passes.
- Before deleting, grep the whole repository for `docs/plans`, `docs/specs` and each deleted file name. Update `CLAUDE.md` ("Plan: docs/plans/"), `PROGRESS.md`, `reference/repository-layout.md` (the `docs/` row), `README.md` and any docs page so nothing points at a deleted file.
- Git history keeps the deleted files.

## Testing and verification

- `dotnet build MQDFramework.sln -c Release`, then `docfx metadata` and `docfx build --warningsAsErrors`: no warnings (catches broken links and xrefs).
- After section 6: `git grep -nE "docs/(plans|specs)/"` returns only links to the kept files.
- After section 1: `grep -rniE "design spec" docfx` returns nothing.
- After section 2: `grep -rnE "M1[-–]M?1[0-9]|M1 to M1[0-9]" docfx README.md` hits only the status page and `run-manual-checks.md`.
- Frozen-anchor check from pass 1 re-run: the anchors listed in `frozen-anchors.txt` still resolve in the built site.
- Unit tests (`dotnet test tests/MQDFramework.Tests -c Release`) pass; a documentation test (`ConfigurationDocsTests`) compares the settings table with the code, so the settings page must keep its table format.

## Rollout

One commit in MQDFramework (docs plus the deletions); no MQDTemplate change expected unless a verifier finds a doc-wrong claim there. Nothing is committed or pushed without an explicit request.

## Risks accepted

- Verifiers can misread code; every `doc-wrong` fix is reviewed against the cited source line before it is applied.
- The status wording will need touching again when M12 and M13 are run.
- Deleted plans are recoverable only through git history.
