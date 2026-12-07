---
title: Contributing
---

# Contributing

## Commands

Run these from the repository root.

| Task | Command |
| --- | --- |
| Build | `dotnet build MQDFramework.sln -c Release` |
| Test (Core only) | `dotnet test tests/MQDFramework.Tests -c Release` |
| Lint check | `dotnet format MQDFramework.sln --verify-no-changes --severity warn` |
| Lint fix | `dotnet format MQDFramework.sln --severity warn` |
| Docs: API metadata | `docfx metadata docfx/docfx.json` |
| Docs: site | `docfx build docfx/docfx.json --warningsAsErrors` |

Docs need DocFX 2.78.4 (`dotnet tool install -g docfx --version 2.78.4`) and `dotnet restore MQDFramework.sln` first. The build is two steps because `docfx build` does not extract metadata itself in this version. The output goes to `docfx/_site` and the API pages to `docfx/api`; both are gitignored. `docfx metadata` always prints one known Roslyn warning about the Core project reference, so `--warningsAsErrors` is used only on `build`. To read DocFX's exit code locally use PowerShell or `docfx.exe`; the shell shim in Git Bash returns 127. More detail is in `docfx/README.md`.

## Code style

- `.editorconfig` is authoritative: UTF-8, CRLF line endings, 4-space indentation for C#, block-scoped namespaces, `using` directives outside the namespace and unused usings reported. `dotnet format ... --severity warn` enforces it, and CI runs the same check.
- **Public API needs XML doc comments.** `CS1591` (missing comment) and the malformed-comment warnings `CS1570`, `CS1572`, `CS1573` and `CS1574` are errors in the `src` projects. Tests and samples are exempt.
- Core (`src/MQDFramework.Core`) targets `netstandard2.0` and must never reference Unity, BepInEx or Harmony.
- Use only language features that work on net472 and netstandard2.0: no `record`, `init`, ranges and indices, default interface members or `Span<T>`.
- No exception may escape a Unity callback (`Awake`, `Update`, `OnGUI`, `OnDestroy`) from framework code; catch and log with context.
- Bound anything that can grow: log lines, dump depth, node counts, value lengths.
- No game-specific code, names or DLLs in the repository. Game code belongs in `src/MQDFramework.Game`, and game assemblies only in the gitignored `lib/` folder.
- Article code samples are included from compiled files with `[!code-csharp[](../../path/File.cs#region)]`, not pasted. Every first mention of an API type in an article uses `<xref:Full.Type.Name>`.

## Continuous integration

There are three workflows in `.github/workflows/`. **None of them has run yet: the repository has no remote.** They are checked by reading and by running the same commands locally.

`ci.yml` (on push to `main`, pull requests, manual runs and as a reusable workflow) has three jobs on `windows-latest`:

- `lint`: restore, then `dotnet format --verify-no-changes --severity warn --no-restore`.
- `build`: build the solution in Release and upload every `bin/Release` folder as the `build-output` artifact.
- `test`: needs `build`; downloads `build-output` and runs `dotnet test --no-build`, so the tests run against exactly what was built.

`docs.yml` builds the documentation on Ubuntu (it installs Mono, which DocFX needs to read the net472 projects), pinned to DocFX 2.78.4. It fails on a non-zero `docfx metadata` exit code or any warning other than the one known warning, then runs `docfx build --warningsAsErrors`. On pull requests the site is uploaded as an artifact; on `main` it is published to GitHub Pages.

`release.yml` runs on a tag matching `?*.?*.?*` (or manually as a dry run). It reuses `ci.yml`, downloads its `build-output`, reads the version from `[BepInPlugin]`, checks that the tag equals it, and packages the release.

### Enabling GitHub Pages

Once a remote exists and the code is pushed: in the repository settings open Pages and set the source to GitHub Actions. The `deploy` job of `docs.yml` then publishes `docfx/_site` on every push to `main` that touches `docfx/**`, `src/**`, `samples/**`, `tests/**` or `.github/workflows/docs.yml` (the workflow's path filter).

## Releasing

1. Bump the version in the `[BepInPlugin]` attribute of <xref:MQDFramework.FrameworkPlugin> (`src/MQDFramework/FrameworkPlugin.cs`). That is the only place to change: the startup log message (`MQDFramework <version> loaded`) is built from it.
2. In `CHANGELOG.md`, move the Unreleased entries under a heading for the new version.
3. Commit.
4. Tag the commit with exactly the plugin version: **no `v` prefix** (tag `0.2.0`, not `v0.2.0`). `release.yml` refuses a tag that differs from the plugin version (`scripts/check-tag-version.sh`).
5. Push the tag.

The workflow publishes these release assets:

- `MQDFramework-<version>-BepInEx.zip`, with `BepInEx/plugins/MQDFramework/` containing `MQDFramework.dll`, `MQDFramework.Core.dll` and `LICENSE` (extract into the game folder)
- the loose `MQDFramework.dll`, `MQDFramework.Core.dll`, `MQDFramework.xml` and `MQDFramework.Core.xml`, for referencing from mod projects

`scripts/package.sh <version> <outdir>` builds the same files locally from a Release build.
