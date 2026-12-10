# MQDFramework

Game-agnostic BepInEx 5 / Harmony modding framework for a Unity Mono game. Design: docs/specs/2026-12-07-mqdframework-design.md. Progress: PROGRESS.md.

- Build: `dotnet build MQDFramework.sln -c Release`
- Test (Core only): `dotnet test tests/MQDFramework.Tests -c Release` (CI runs it with `--no-build` against the `build` job's artifact)
- Lint (also run in CI): `dotnet format MQDFramework.sln --verify-no-changes --severity warn`; fix locally with `dotnet format MQDFramework.sln --severity warn`
- `src/MQDFramework.Core` builds for netstandard2.0 (compile-time guard) and net472 (what ships; a Unity game may lack netstandard.dll) and must never reference Unity, BepInEx or Harmony.
- No game-specific code, names or DLLs in this repo. Game code goes in `src/MQDFramework.Game` after decompiling a real build.
- Local deploy: copy `Directory.Build.props.user.example` to `Directory.Build.props.user` and set `DeployDir`.
- Manual in-game checks: docfx/how-to/run-manual-checks.md.
- Docs: build the solution first (docfx metadata needs the Core net472 output), then `docfx metadata docfx/docfx.json` and `docfx build docfx/docfx.json --warningsAsErrors` (needs `dotnet tool install -g docfx --version 2.78.4`); output in docfx/_site, gitignored. Public API needs XML doc comments.

## Release

To release: bump the version in [BepInPlugin] (src/MQDFramework/FrameworkPlugin.cs), move CHANGELOG.md Unreleased entries under the new version, commit, tag with exactly that version (no v prefix) and push the tag. release.yml refuses a tag that differs from the plugin version.
