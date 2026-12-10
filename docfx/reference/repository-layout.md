---
title: Repository layout
---

# Repository layout

## Directories

| Path | Contents |
| --- | --- |
| `src/MQDFramework.Core` | The Unity-free library (`netstandard2.0` and `net472`). |
| `src/MQDFramework` | The BepInEx plugin (`net472`, GUID `com.mqdframework.core`). |
| `src/MQDFramework.Core/Content` | The `ContentRegistry` and its `ContentRegistration` result (Unity-free; ids and owners only). |
| `src/MQDFramework/Assets` | The `BundleLoader` that loads and unloads Unity asset bundles (plugin only). |
| `src/MQDFramework.Game` | The placeholder for game-specific code (`net472`); only <xref:MQDFramework.Game.IGameBridge> and <xref:MQDFramework.Game.GameBridge>, with no members. |
| `src/MQDFramework.Package` | The NuGet package project (package ID `MQDModding.MQDFramework`). It compiles nothing: it packs the Release output of `src/MQDFramework` as `ref/net472` assets with no dependencies. Build the solution first. |
| `samples/SampleMod` | An example mod, compiled with the solution and included into the documentation. |
| `tests/MQDFramework.Tests` | Unit tests of Core, including the tests that check the documentation. |
| `scripts/` | `package.sh`, `check-tag-version.sh`, `check-nuget-package.sh`, `check-nuget-consumer.sh` and `check-docs-theme.sh`. |
| `.github/workflows/` | `ci.yml`, `docs.yml` and `release.yml`. |
| `docfx/` | The documentation site sources. |
| `docs/` | Internal documents (`specs/`, `plans/`) that are not published. |
| `lib/` | Game assemblies for local builds. Gitignored; the only place game assemblies belong. |

Other files at the root: `MQDFramework.sln`, `Directory.Build.props`, `Directory.Build.props.user.example` (copied to the gitignored `Directory.Build.props.user` to set `DeployDir`), `.editorconfig`, `CHANGELOG.md`, `PROGRESS.md` and `LICENSE`. `.vscode/tasks.json` holds the VS Code tasks (build, test, format and coverage) and `.config/dotnet-tools.json` pins the dotnet tools (ReportGenerator for the coverage report).

### The docfx directory

| Path | Contents |
| --- | --- |
| `docfx.json` | DocFX configuration. Only `docfx/` content and the generated API are part of the site. |
| `template/` | The site theme: an extra DocFX template listed after `modern` in `docfx.json`. `template/public/main.css` carries the PEAK-wiki palette and layout; no custom font is shipped. `scripts/check-docs-theme.sh <site-dir>` checks a built site for it. |
| `toc.yml`, `index.md` | Top-level navigation and landing page. |
| `tutorials/`, `how-to/`, `reference/`, `explanation/` | The hand-written pages, one folder per Diátaxis quadrant, each with its own `toc.yml` and `index.md`. |
| `reference/api/` | Generated API pages. Gitignored. |
| `_site/` | The built site. Gitignored. |

## Scripts

| Script | Behaviour |
| --- | --- |
| `scripts/package.sh <version> <outdir>` | Builds the release files from a Release build into `<outdir>`: `MQDFramework-<version>-BepInEx.zip`, with `BepInEx/plugins/MQDFramework/` containing `MQDFramework.dll`, `MQDFramework.Core.dll` and `LICENSE`, plus the loose `MQDFramework.dll`, `MQDFramework.Core.dll`, `MQDFramework.xml` and `MQDFramework.Core.xml`. |
| `scripts/check-tag-version.sh <tag>` | Exits 0 if the tag equals the version in the `[BepInPlugin]` attribute of <xref:MQDFramework.FrameworkPlugin> (`src/MQDFramework/FrameworkPlugin.cs`). |
| `scripts/check-nuget-package.sh <nupkg> <version>` | Checks the layout of a packed `MQDModding.MQDFramework` package: the `ref/net472` DLLs and XML docs, no dependencies, the version. Prints `OK` and exits 0, or prints `FAIL` and exits 1. |
| `scripts/check-nuget-consumer.sh <feed-dir> <version>` | Builds a throwaway `net472` library that references the package from `<feed-dir>` and checks that the framework DLLs are not copied to its output. Prints `OK` and exits 0, or prints `FAIL` and exits 1. |

## Commands

Run from the repository root.

| Task | Command |
| --- | --- |
| Build | `dotnet build MQDFramework.sln -c Release` |
| Test (Core only) | `dotnet test tests/MQDFramework.Tests -c Release` |
| Lint check | `dotnet format MQDFramework.sln --verify-no-changes --severity warn` |
| Lint fix | `dotnet format MQDFramework.sln --severity warn` |
| Docs: restore | `dotnet restore MQDFramework.sln` |
| Docs: API metadata | `docfx metadata docfx/docfx.json` |
| Docs: site | `docfx build docfx/docfx.json --warningsAsErrors` |

The build writes the plugin and Core DLLs to `src/MQDFramework/bin/Release/net472/`. With `DeployDir` set in `Directory.Build.props.user`, a build also copies `MQDFramework.dll` and `MQDFramework.Core.dll` into that folder when it exists; if it does not exist the copy is skipped silently. The optional `ScriptsDeployDir` in the same file deploys the sample mod for hot reload.

### Documentation build

- DocFX 2.78.4 is the pinned version (`dotnet tool install -g docfx --version 2.78.4`); `dotnet restore` runs first because DocFX loads the `.csproj` files through MSBuild.
- `docfx build` does not extract metadata itself in this version, so the build is two steps. The site goes to `docfx/_site` and the API pages to `docfx/reference/api`; both are gitignored.
- `docfx metadata` always prints one known Roslyn warning about the Core project reference ("Found project reference without a matching metadata reference"), so `--warningsAsErrors` is used only on `build`. Broken links, broken `cref` and xref targets and invalid front matter are reported by `build`.
- DocFX's exit code is read from PowerShell or `docfx.exe`; the shell shim in Git Bash returns 127.

## Code style

- `.editorconfig` is authoritative: UTF-8, CRLF line endings, 4-space indentation for C#, block-scoped namespaces, `using` directives outside the namespace and unused usings reported. `dotnet format ... --severity warn` enforces it, and CI runs the same check.
- Public API needs XML doc comments. `CS1591` (missing comment) and the malformed-comment warnings `CS1570`, `CS1572`, `CS1573` and `CS1574` are errors in the `src` projects. Tests and samples are exempt.
- Core (`src/MQDFramework.Core`) targets `netstandard2.0` (the compile-time guard) and `net472` (what the plugin ships), and never references Unity, BepInEx or Harmony.
- Only language features that work on net472 and netstandard2.0 are used: no `record`, `init`, ranges and indices, default interface members or `Span<T>`.
- No exception escapes a Unity callback (`Awake`, `Update`, `OnGUI`) from framework code, nor from the `ReloadableMod` `OnDestroy` cleanup; it is caught and logged with context.
- Anything that can grow is bounded: log lines, dump depth, node counts, value lengths.
- No game-specific code, names or DLLs are in the repository. Game code belongs in `src/MQDFramework.Game`, and game assemblies only in the gitignored `lib/` folder.
- Documentation code samples are included from compiled files with `[!code-csharp[](../../path/File.cs#region)]`, not pasted. The first mention of an API type on a page uses `<xref:Full.Type.Name>`.

## Workflows

Which of these have run on GitHub is recorded in [Status and known issues](status-and-known-issues.md).

| Workflow | Trigger | Behaviour |
| --- | --- | --- |
| `ci.yml` | Push to `main`, pull requests, manual runs, and as a reusable workflow | Three jobs on `windows-latest`. `lint`: restore, then `dotnet format --verify-no-changes --severity warn --no-restore`. `build`: builds the solution in Release and uploads every `bin/Release` folder as the `build-output` artifact. `test`: needs `build`, downloads `build-output` and runs `dotnet test --no-build`. |
| `docs.yml` | Push to `main` and pull requests that touch `docfx/**`, `src/**`, `samples/**`, `tests/**` or `.github/workflows/docs.yml`; manual runs | Builds the documentation on Ubuntu, with Mono installed because DocFX needs it to read the net472 projects, pinned to DocFX 2.78.4. Fails on a non-zero `docfx metadata` exit code or any warning other than the one known warning, then runs `docfx build --warningsAsErrors`. On pull requests the site is uploaded as an artifact; on `main` it is published to GitHub Pages by the `deploy` job. |
| `release.yml` | A tag matching `?*.?*.?*`; manual runs (dry run) | Reuses `ci.yml`, then runs three jobs. `package` downloads `build-output`, reads the version from `[BepInPlugin]`, checks that the tag equals it, packages the release with `scripts/package.sh` and creates the GitHub release. `nuget` packs `src/MQDFramework.Package` from the same `build-output`, runs the two NuGet check scripts, uploads the `nuget-package` artifact and sets the output that says whether to push. `nuget-push` (tags only, when `NUGET_USER` is set) logs in to nuget.org with `NuGet/login@v1` and pushes the package. |

## The template repository

The `MQDTemplate` project template lives in its own repository (https://github.com/OneAutumnMango/MQDTemplate), not in this one. It is published as the NuGet package `MQDModding.MQDTemplate` (see [Install the template from NuGet](../how-to/install-the-template-from-nuget.md)). The parts that matter for publishing:

| Path in the template repository | Contents |
| --- | --- |
| `pack/MQDModding.MQDTemplate.csproj` | The package project (package type `Template`, version from MinVer, so the version is the tag). It compiles nothing: it packs the template files, minus the repository-only files, under `content/`. |
| `scripts/check-template-package.sh <nupkg> [<expected-version>]` | Checks the packed package: its metadata, that no repository-only file is packed, and that it installs into a throw-away template hive and scaffolds a mod that matches the default snapshot. Prints `OK` and exits 0, or prints `FAIL` lines and exits 1. |
| `.github/workflows/publish.yml` | Runs on a tag matching `?*.?*.?*` (`X.Y.Z`, no `v` prefix) and on manual runs. Jobs: `test` (calls `template-test.yml`), `pack` and `push`. A manual run tests, packs and checks only and never pushes. `push` runs only for a tag, in the `nuget` environment, and logs in with `NuGet/login@v1` (trusted publishing). |
| `LICENSE` | MIT; packed into the package. |
| `README.md` | A short overview with links to this documentation; packed into the package as its readme, not copied into a scaffold. |
| `CONTRIBUTING.md` | The maintainer documentation: the template structure, and how to run the snapshot tests and scaffold checks. The release steps are in [Release the template](../how-to/release-the-template.md). Not copied into a scaffold and not packed. |

The template version is independent of the framework version.
