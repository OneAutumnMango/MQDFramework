# Documentation refinement across MQDFramework and MQDTemplate: design

Date: 2026-12-10. Status: approved design, awaiting spec review.

## Context

Two repositories share one documentation set:

- **MQDFramework** holds the runtime (BepInEx plugin, Core library, NuGet package `MQDModding.MQDFramework`, release zip) and the only docs site (DocFX, Diátaxis layout, GitHub Pages).
- **MQDTemplate** is the `dotnet new` template (`MQDModding.MQDTemplate`). Its own docs are `README.md`, `CONTRIBUTING.md` and `MyMod/README.md`; every user-facing topic is documented on the framework site.
- Releases run in order: framework first, then a template pin bump and tag.

After the 0.3.0 release (2026-12-10) the docs are stale and heavily duplicated: about 30 places still say 0.2.0, `PROGRESS.md` and `release.md` contradict the repository state, and the same procedures are written out in 3 to 5 places.

## Goals

1. Each topic has one canonical page; other pages link to it.
2. No statement contradicts the repository state (tags, releases, NuGet).
3. Exact versions appear only where they must.
4. History ("first run on GitHub", "lesson", "README still says not published") lives only in the status page and `CHANGELOG.md`.

## Non-goals

- No code, workflow or template changes; no template release.
- `docs/plans/`, `docs/specs/` and `.superpowers/` are not pruned. `PROGRESS.md` gets only the factual fix to item 12.
- `MyMod/README.md` and other snapshot-tested template files are not edited (the template pin stays 0.2.0 until a template bump is released).
- Explanation pages, generated API reference and in-game check results are not rewritten.
- No automated cross-repo link-check script.

## Design

### 1. Canonical homes

| Topic | Canonical home | Elsewhere |
|---|---|---|
| Install template, clone fallback, short-name clash | `docfx/how-to/install-the-template-from-nuget.md` | One command plus a link. Framework README, `docfx/index.md` and template README keep the two-line quickstart (install + `dotnet new`); the tutorial step 1 keeps one command. |
| Bump the framework pin (3 places) | `docfx/reference/mod-template.md#update-the-framework-version` | Link only, from `set-up-ci-for-your-mod`, `release.md` step 10 and template `CONTRIBUTING.md`. |
| `MQDLibsDir`, local feed | `docfx/how-to/reference-the-framework-from-nuget.md` | Link only, from `mod-template` and `set-up-ci` troubleshooting. |
| "Set only one deploy dir" | `docfx/reference/mod-template.md` | One sentence and a link in the tutorial and hot-reload how-to. |
| Scaffold release steps | `docfx/how-to/set-up-ci-for-your-mod.md` | `mod-template` CI section keeps workflow facts only. |
| Template release: steps, `publish.yml` jobs, trusted-publishing setup, scaffold `Release` run caveat | **New** `docfx/how-to/release-the-template.md` (contributors section, in `how-to/index.md` and `how-to/toc.yml`) | Template `CONTRIBUTING.md` keeps structure, snapshot tests, scaffold checks and a pointer. `release.md` step 10, `install-the-template-from-nuget` "For the template's maintainers" and the status page link to the new page. |
| Framework trusted-publishing setup | `docfx/how-to/release.md` | The new page states only the template-specific values (repository `MQDTemplate`, workflow `publish.yml`, environment `nuget`) and links. |

### 2. Versions

- Prose says "the latest release" or `<version>`; zip names become `MQDFramework-<version>-BepInEx.zip`; release example commands use `<version>`.
- One concrete `PackageReference` example lives in `reference-the-framework-from-nuget.md`; the framework README links to it instead of repeating it.
- Exact versions remain only in `CHANGELOG.md`, the status page, the template's pin places (`MyMod.csproj`, `Plugin.cs`, `MyMod/README.md`) and the reference page `update-the-framework-version` example.
- `tutorials/first-mod.md`: the "without the template" tab replaces the loose-DLL download with a `PackageReference` to `MQDModding.MQDFramework`; the release-0.2.0 download URLs and `Invoke-WebRequest` script go away.

### 3. History and staleness

- Remove first-run narratives, "lesson" text, "walkthrough was run on ..." paragraphs and "published README still says not published" notes from `mod-template`, `set-up-ci`, both tutorials, template `CONTRIBUTING.md`, `install-the-template-from-nuget`, `reference-the-framework-from-nuget` and `release.md`. Keep one dated record each in the status page and `CHANGELOG.md`.
- Condense the status page "Verification status" wall of text into per-area bullets (Verified locally, GitHub workflows, NuGet publishing, In a game) and add 0.3.0 (tag, release run 48555947962, GitHub release; NuGet status as verified below). Drop the "Phase 1" wording.
- `PROGRESS.md` item 12: state that 0.3.0 was tagged and released on 2026-12-10; M13 remains `NOT RUN`.
- `release.md`: replace "ran for the tags 0.1.0, 0.1.1 and 0.1.2" and "the first template tag is chosen at release time" with current statements.
- Reconcile the build output path (`CoolMod\CoolMod\bin\Release\net472` in the tutorial vs `CoolMod\bin\Release\net472` in `mod-template`) by scaffolding a mod and using the real path in both.
- `start-on-a-real-build` step 2 names `Directory.Build.props`; check that this is framework-repo only and label it accordingly.

### 4. Anchor and link safety

The published packages carry frozen READMEs that link to site anchors (for example `#install-from-a-clone`, `#update-the-framework-version`, `#releasing-the-template` on the template side). Rules:

- Existing canonical headings keep their text and slug.
- A section that moves leaves a one-line pointer under the old heading.
- Anchors referenced from the template repo and the framework README are listed and checked against the built site before finishing.

## Testing and verification

- `dotnet build MQDFramework.sln -c Release`, `docfx metadata docfx/docfx.json`, `docfx build docfx/docfx.json --warningsAsErrors` all pass (catches broken internal links and xrefs).
- Grep the template repo and both READMEs for `oneautumnmango.github.io/MQDFramework/...#anchor` links; each must resolve in `docfx/_site`.
- Grep the docs for remaining `0.2.0`, `0.1.x` and "not yet published" strings; each remaining hit must be on the allow-list in section 2.
- Scaffold a mod from the template checkout and confirm the build output path and deploy-dir behaviour stated in the docs.
- Check nuget.org and the `nuget-push` job result for 0.3.0; record the outcome on the status page.
- Template repo: run `dotnet test tests/Template.Tests -c Release` after editing `README.md` / `CONTRIBUTING.md` (neither is scaffolded, but packing reads the README).

## Rollout

One commit per repository: framework docs (including the new page and `PROGRESS.md`) in MQDFramework, and `README.md` / `CONTRIBUTING.md` in MQDTemplate. Nothing is committed or pushed without an explicit request. The template doc change ships in the next template release; the framework site updates on push to `main` through `docs.yml`. No coordination order is required, but the framework commit goes first so the template's new links resolve.

## Risks accepted

- Docs verified against 0.2.0 no longer name exact versions; the status page keeps the record of what was verified on which version.
- Template drift can recur because the README is frozen inside each package.
- Template maintainer steps are no longer readable offline from `CONTRIBUTING.md`.
