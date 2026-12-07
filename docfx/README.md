# Docs build

The documentation site is generated with [DocFX](https://dotnet.github.io/docfx/) from the XML doc comments in `src/` plus the hand-written pages in the four Diátaxis folders under `docfx/`.

- DocFX version: **2.78.4** (CI pins the same version in `.github/workflows/docs.yml`)
- Install: `dotnet tool install -g docfx --version 2.78.4`
- Prerequisite: `dotnet restore MQDFramework.sln` (DocFX loads the `.csproj` files through MSBuild)

## Local build

From the repository root:

```
dotnet restore MQDFramework.sln
docfx metadata docfx/docfx.json
docfx build docfx/docfx.json --warningsAsErrors
```

`docfx metadata` extracts the API pages into `docfx/reference/api`; `docfx build` (which does not extract metadata itself in this version) renders them together with the hand-written pages into `docfx/_site`. Both directories are generated and gitignored. Open `docfx/_site/index.html` through a local web server (for example `docfx serve docfx/_site`) to browse the site with working search.

`--warningsAsErrors` is only on the `build` step. `docfx metadata` always reports one benign Roslyn workspace warning ("Found project reference without a matching metadata reference" for `MQDFramework.Core`), which would fail the step, so locally it is not gated (CI captures the output, fails on a non-zero exit code or on any other warning, and ignores only that known one); broken links, broken `cref`/xref targets and invalid article front matter are all reported by `build` and do fail it.

## Layout

- `docfx.json`: DocFX configuration. Only `docfx/` content and the generated API are part of the site, so specs and plans under `docs/` are never published.
- `toc.yml`, `index.md`: top-level navigation and landing page.
- `tutorials/`: learn by doing a fixed path.
- `how-to/`: steps for a specific goal.
- `reference/`: facts to look up; the generated API pages land in `reference/api`.
- `explanation/`: background and design reasoning.
- `articles/`: the previous flat articles, kept until the migration finishes.
