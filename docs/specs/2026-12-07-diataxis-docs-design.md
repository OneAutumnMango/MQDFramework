# Documentation restructure on the Diátaxis model: design

Date: 2026-12-07. Status: approved in conversation; pending spec review.

## Goal

Reorganise all MQDFramework documentation into the four Diátaxis quadrants (tutorials, how-to guides, reference, explanation) so every page has one purpose and one reader need. Primary reader: a mod author building on the framework. Contributor material is a smaller, secondary part of How-to and Reference.

## Scope

In scope:
- `docfx/` (site config, landing page, articles, generated API location).
- `README.md`: shrunk to a front door.
- `docs/manual-test.md` and `docs/known-issues.md`: moved into the site.
- Links in `CLAUDE.md`, `PROGRESS.md`, `docfx/README.md` that point at moved files (link fixes only).

Out of scope (non-goals):
- New tutorials that depend on a running game (none can be verified here).
- A redirect map (no site has been published, there is no remote).
- A docs version switcher.
- Rewriting XML doc comments in `src/`.
- Content changes to `CLAUDE.md`, `PROGRESS.md`, `CHANGELOG.md` beyond link fixes.
- `docs/specs` and `docs/plans` stay internal and unpublished.
- Filler pages: a quadrant stays small rather than padded.

## Rules for every page

1. One quadrant per page; front matter has `title` only (the folder is the quadrant).
2. One home per fact. Defaults, key names, file paths, command lines and outcome names are stated once, in Reference; other pages link to them.
3. The "not run in a game" caveat is stated once, in `reference/status-and-known-issues.md`. Other pages link to it instead of repeating a banner. Where a page describes in-game behaviour it says so in one clause and links to Status.
4. Tutorials: a fixed sequence, one path, no choices, no explanation beyond a link; the last step produces a result the reader can check by building or running `dotnet test`. Tutorials never claim in-game output.
5. How-to guides: goal in the title ("Add ..."), prerequisites, numbered steps, no background. Link to Explanation for "why".
6. Reference: neutral, complete, structured like the thing it describes (tables, lists); no instruction, no rationale.
7. Explanation: prose about context, design and trade-offs; no step lists.
8. Keep the existing mechanisms: `<xref:...>` for API links, code included from compiled projects (`samples/SampleMod`) wherever the current articles do so.

## Target layout

```
docfx/
  index.md                 landing page: four doors + one-paragraph summary
  toc.yml                  Tutorials | How-to guides | Reference | Explanation
  docfx.json               globs updated; metadata output -> reference/api
  README.md                docs build notes (paths updated)
  tutorials/   index.md toc.yml first-mod.md test-a-module.md
  how-to/      index.md toc.yml  (pages below)
  reference/   index.md toc.yml  (pages below) + api/ (generated, gitignored)
  explanation/ index.md toc.yml  (pages below)
```

Old `docfx/articles/` is removed once its content is placed.

### Tutorials (2)
| Page | Outcome the reader can check |
| --- | --- |
| `first-mod.md` Write your first mod | Project from the sample's package references compiles; DLL appears in the output folder (and in `DeployDir` if set). Ends with a link to the how-to for seeing it in the overlay. |
| `test-a-module.md` Unit-test a module without a game | A test using the Core fakes passes with `dotnet test`. |

### How-to guides
| Page | Source |
| --- | --- |
| `install-framework.md` Install BepInEx and the framework (release or source, confirm it loads, open the overlay) | getting-started |
| `deploy-automatically.md` Deploy with `DeployDir` | getting-started |
| `add-an-overlay-section.md` Add a section and widgets to the overlay | overlay-and-ui, writing-a-mod |
| `write-a-module.md` Write a module and apply patches through the patch context | modules |
| `work-with-settings.md` Read settings from code | configuration |
| `set-up-hot-reload.md` Set up ScriptEngine; use a mod without `ReloadableMod` | hot-reload, writing-a-mod |
| `make-a-mod-reload-safe.md` Reload-safe checklist | hot-reload |
| `find-objects.md` Find objects with `ObjectFinder` | debugging-helpers |
| `dump-a-scene.md` Dump a scene | debugging-helpers |
| `dump-a-type.md` Dump a type with `ReflectionDumper` | debugging-helpers |
| `apply-a-patch-safely.md` Apply a patch with `SafePatch` and read the report | debugging-helpers |
| `troubleshoot.md` Fix problems, organised by symptom, with "where to look" | troubleshooting |
| `start-on-a-real-build.md` Add game-specific code to `MQDFramework.Game` | first-day-with-a-real-build |
| `run-manual-checks.md` Run the in-game checklist (M1-M10, M3b) | testing, docs/manual-test.md |
| `run-unit-tests.md` Run and lint (contributors) | testing, contributing |
| `release.md` Cut a release (contributors) | contributing, CLAUDE.md release section |
| `publish-docs.md` Build and publish the docs site, enable GitHub Pages (contributors) | contributing, docfx/README.md |

### Reference
| Page | Source |
| --- | --- |
| `api/` generated API (moved from `docfx/api`) | `docfx metadata` |
| `compatibility.md` Supported Unity, Mono, BepInEx, .NET; prerequisites | getting-started |
| `settings.md` Config file location, every key and default, normalization, invalid `ToggleKey` | configuration |
| `modules-and-mods.md` Types, `BaseModule` lifecycle table, `ModuleManager` and `ModManager`, patch contexts | modules |
| `overlay-and-ui.md` Window, registry ordering, widgets, colours, log panel, draw-callback error behaviour, self-test entries, Tools panel | overlay-and-ui |
| `diagnostics-formats.md` SceneDumper text and JSON, limits and truncation footer, ReflectionDumper format, options, hard caps, collections, SafePatch outcomes and report | debugging-helpers |
| `repository-layout.md` Directories, scripts, workflows, commands, code style | contributing, README |
| `status-and-known-issues.md` Verification status plus the former known-issues list | known-issues.md, README "Status of verification", article banners |
| `glossary.md` | concepts |

### Explanation
| Page | Source |
| --- | --- |
| `what-and-why.md` What MQDFramework is, what it is not, design intent | README, docfx/index.md |
| `architecture.md` The three projects (type table), why Core is Unity-free, data flow | concepts |
| `mods-and-modules.md` Why two levels, lifecycle rationale | modules (rationale only) |
| `error-handling.md` Error-handling rules and why draw callbacks and patches are isolated | concepts, overlay-and-ui, debugging-helpers |
| `hot-reload.md` What `ReloadableMod` does, what is not cleaned up, reload order and why | hot-reload |

## Coverage map (heading level, old -> new)

Every old heading must land in the "new" column before the old file is deleted.

- getting-started: Prerequisites -> reference/compatibility; Install BepInEx, Install from a release, Build from source, Confirm it loads, Open the overlay -> how-to/install-framework; Deploy automatically -> how-to/deploy-automatically; Next steps -> section index pages.
- concepts: The three projects, Why Core is Unity-free, Data flow -> explanation/architecture; Error handling rules -> explanation/error-handling; Glossary -> reference/glossary.
- writing-a-mod: steps 1-6 -> tutorials/first-mod (seeing it in the overlay -> how-to/add-an-overlay-section); Without ReloadableMod -> how-to/set-up-hot-reload.
- modules: The types, Lifecycle of BaseModule, ModuleManager and ModManager -> reference/modules-and-mods (rationale to explanation/mods-and-modules); Patch contexts -> how-to/write-a-module plus reference; The sample module -> tutorials/first-mod; Testing modules without a game -> tutorials/test-a-module.
- overlay-and-ui: The window, registry and ordering, Colours, The log panel, Self-test entries, The Tools panel -> reference/overlay-and-ui; Widgets -> reference plus how-to/add-an-overlay-section; Errors in a draw callback -> reference (behaviour) plus explanation/error-handling (why).
- configuration: Where the file lives, Settings, Normalization, Invalid ToggleKey -> reference/settings; Reading settings from code -> how-to/work-with-settings.
- hot-reload: Setting up ScriptEngine -> how-to/set-up-hot-reload; What ReloadableMod does, What is not cleaned up, Reload order -> explanation/hot-reload; Reload-safe checklist -> how-to/make-a-mod-reload-safe.
- debugging-helpers: The Tools panel -> reference/overlay-and-ui; ObjectFinder -> how-to/find-objects; SceneDumper (use) -> how-to/dump-a-scene; ReflectionDumper (use) -> how-to/dump-a-type; SafePatch (use) -> how-to/apply-a-patch-safely; every format, limit, cap, outcome and rollback description -> reference/diagnostics-formats.
- testing: Core unit tests -> how-to/run-unit-tests; Manual in-game checks -> how-to/run-manual-checks; Writing tests against the fakes -> tutorials/test-a-module.
- contributing: Commands, Code style, Continuous integration -> reference/repository-layout; Enabling GitHub Pages -> how-to/publish-docs; Releasing -> how-to/release.
- troubleshooting: all sections -> how-to/troubleshoot.
- first-day-with-a-real-build: -> how-to/start-on-a-real-build.
- docs/manual-test.md -> how-to/run-manual-checks; docs/known-issues.md -> reference/status-and-known-issues.
- README.md: "What is built" -> explanation/what-and-why and architecture; "Build, test, deploy", "Documentation" -> shortened in README, full text in reference/repository-layout and how-to/publish-docs; "Status of verification" -> reference/status-and-known-issues, README keeps one sentence and a link.

## Mechanics

- `docfx.json`: content globs become `{tutorials,how-to,reference,explanation}/**/*.md`, `reference/api/**/*.yml`, `index.md`, and every `toc.yml`; metadata `output` becomes `reference/api`. `.gitignore` entry for the generated API path is updated.
- Top-level `toc.yml` has four entries; the Reference toc includes the generated API toc.
- Landing page keeps `_layout: landing` and the `xref:MQDFramework.Modding` link, now pointing from the Reference door.
- `docs.yml` and `docfx/README.md` are checked for paths (`docfx/api`, `articles/`) and updated.
- `README.md` becomes: one-paragraph summary, four links into the site (as repo-relative markdown), build/test commands, one-sentence status with a link. `CLAUDE.md` and `PROGRESS.md` links to `docs/manual-test.md` / `docs/known-issues.md` are repointed.
- Old files are deleted, not left as stubs.

## Error handling and risks

| Failure mode | Severity | Handling |
| --- | --- | --- |
| Facts dropped or duplicated and then diverging during the split | critical if unmanaged | Coverage map above; one-home-per-fact rule; grep check that settings defaults, key names and `SafePatch` outcome names appear in exactly one page |
| A tutorial implies behaviour never observed in a game | critical (honesty) | Tutorials end at build or test; in-game detail lives in how-tos with a Status link; no banner repeated |
| Build or link rot (globs, toc paths, workflow, README, CLAUDE.md) | important | `docfx build --warningsAsErrors` gates the result; all inbound paths updated; workflows remain unverified (never run) and Status says so |
| Four quadrants feel thin for the page count | minor | Accepted; no filler |

## Testing and verification

1. `dotnet restore MQDFramework.sln`, `docfx metadata docfx/docfx.json`, `docfx build docfx/docfx.json --warningsAsErrors` all pass (the one known benign metadata warning excepted, as documented today).
2. Coverage map: each old heading located in its new page (scripted `grep` of key terms per row; manual spot check).
3. Single-source check: grep for each settings key and default, and each `SafePatch` outcome name, shows one definition page.
4. Tutorial code: `first-mod.md` snippets match `samples/SampleMod` (included, not pasted, where currently included); the `test-a-module.md` test compiles and passes in `tests/`.
5. No remaining references to `docfx/articles` or the old `docs/` file paths anywhere in the repo (excluding `.superpowers/` history and `_site`).

## Rollout

Single change set on the existing repo. No migration for readers because nothing has been published. When a remote and Pages exist, the new URLs are the first public ones.
