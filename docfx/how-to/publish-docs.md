---
title: Build and publish the documentation
---

# Build and publish the documentation

Build the documentation site on your machine, browse it with working search, and publish it with GitHub Pages.

## Prerequisites

- The framework source and the .NET SDK (see [Compatibility](../reference/compatibility.md)).
- DocFX 2.78.4, the pinned version (CI pins the same version in `.github/workflows/docs.yml`), installed as a global tool: `dotnet tool install -g docfx --version 2.78.4`.
- `dotnet restore MQDFramework.sln` run once first, because DocFX loads the `.csproj` files through MSBuild.
- To publish: the repository pushed to a GitHub remote, and admin access to its settings. The workflows have run on GitHub (build and Pages deploy passed); see [Status and known issues](../reference/status-and-known-issues.md).

## Build the site locally

1. From the repository root, run these three commands in this order: `dotnet build MQDFramework.sln -c Release` (the metadata step needs Core's `net472` build output; a clean checkout has none), `docfx metadata docfx/docfx.json`, and `docfx build docfx/docfx.json --warningsAsErrors`. `docfx build` does not extract metadata itself in this version, so the build is two DocFX steps. The other commands are listed under Commands in [Repository layout](../reference/repository-layout.md).
2. Read the output of `docfx metadata`. It always prints one known warning about the Core project reference ("Found project reference without a matching metadata reference" for `MQDFramework.Core`), which is expected. `--warningsAsErrors` is therefore only on `build`, not on `metadata`.
3. Read the output of `docfx build`. It must finish without warnings, because `--warningsAsErrors` turns them into a failure; broken links, broken `cref` and xref targets and invalid front matter are reported here. To see its exit code, run it from PowerShell or call `docfx.exe`; the shell shim in Git Bash returns 127.
4. Check that `docfx/_site` now contains `index.html`. The folder and the generated API pages in `docfx/reference/api` are gitignored.

CI does the same on Ubuntu: it captures the output of `docfx metadata`, fails on a non-zero exit code or on any warning other than the known one, and ignores only that known warning.

## Browse the site

1. Run `docfx serve docfx/_site`.
2. Open the address it prints in a browser.
3. Try the search box. Search works only through a web server: if you open `docfx/_site/index.html` straight from disk, the pages show but search does not work.
4. Stop the server with Ctrl+C when you are done.

## Publish the site with GitHub Pages

1. Push the code to the GitHub repository.
2. In the repository, open Settings, then Pages, and set the source to GitHub Actions.
3. Push a change to `main` that touches `docfx/**`, `src/**`, `samples/**`, `tests/**` or `.github/workflows/docs.yml` (the path filter of `docs.yml`), or run the `Docs` workflow manually from the Actions tab on `main`.
4. Open the Actions tab and wait for the `Docs` run. Its `build` job builds the site and its `deploy` job publishes `docfx/_site`.
5. Open the page URL shown on the `deploy` job, or in Settings under Pages, and check that the site loads and search works.

On a pull request, `docs.yml` builds the site but does not publish it: it uploads the result as the `docs-site` workflow artifact, which you can download to preview the change.
