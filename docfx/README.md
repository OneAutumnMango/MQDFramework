# Docs build

The documentation site is generated with [DocFX](https://dotnet.github.io/docfx/) from the XML doc comments in `src/` plus the hand-written pages in the four Diátaxis folders under `docfx/`.

Build and publish steps: [Build and publish the documentation](how-to/publish-docs.md).

## Layout

- `docfx.json`: DocFX configuration. Only `docfx/` content and the generated API are part of the site, so specs and plans under `docs/` are never published.
- `toc.yml`, `index.md`: top-level navigation and landing page.
- `tutorials/`: learn by doing a fixed path.
- `how-to/`: steps for a specific goal.
- `reference/`: facts to look up; the generated API pages land in `reference/api`.
- `explanation/`: background and design reasoning.
