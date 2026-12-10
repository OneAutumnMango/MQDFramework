---
title: Release the template
---

# Release the template

The template is published to nuget.org as the package `MQDModding.MQDTemplate` (package type Template), and it is released after the framework. Its version is the git tag on the template repository (MinVer), independent of the framework version. This page is for the template's maintainers; to install the published template, see [Install the template from NuGet](install-the-template-from-nuget.md).

## Release steps

Release the framework first (see [Release a new version](release.md)), then:

1. Bump the framework pin to the new framework version, in the same three places as in [Update the framework version](../reference/mod-template.md#update-the-framework-version), but in the template repository: `MQDFrameworkVersion` in `MyMod/MyMod.csproj`, `[BepInDependency]` in `MyMod/Plugin.cs`, the requirement line in `MyMod/README.md`. Update the snapshots under `tests/Template.Tests/Snapshots` (see [Contribute to this template](https://github.com/OneAutumnMango/MQDTemplate/blob/main/CONTRIBUTING.md#contribute-to-this-template)) and run `dotnet test tests/Template.Tests -c Release`.
2. Commit and push to `main`.
3. Tag the commit with the package version, exactly `X.Y.Z` with no `v` prefix, and push the tag:

   ```powershell
   git tag X.Y.Z
   git push origin X.Y.Z
   ```

   MinVer uses the tag as the package version. A tag such as `X.Y.Z-rc1` publishes as a prerelease. A tag that is not a version (`X.Y.Z`, optionally with a prerelease suffix such as `-rc1`) fails the version check before anything is pushed.

## The scaffold's Release workflow also starts on the tag

The template repository's root is also the scaffold, so the `release.yml` that every scaffolded mod gets lives there too and triggers on the same `?*.?*.?*` tags as `publish.yml`. Its tag check compares the tag with `PluginVersion` in `MyMod/Plugin.cs`, so a template tag makes the `Release` run fail at that check. This is expected: ignore the red `Release` run.

Never tag the template with the scaffold's current `PluginVersion`. The check would then pass and that workflow would create a GitHub release with a `MyMod-<version>-BepInEx.zip` attached. The failed run is harmless: it pushes nothing, and the package is published only by `publish.yml`.

## What publish.yml does

It runs on a pushed tag matching `?*.?*.?*`, and on manual runs (`workflow_dispatch`).

- Job `test` calls `template-test.yml`: the snapshot tests, the scaffold checks and the package check (its `package` job uploads the artifact `template-package-ci`).
- Job `pack` packs `pack/MQDModding.MQDTemplate.csproj`, runs `scripts/check-template-package.sh <nupkg> [<expected-version>]` (on a tag it also checks that the package version equals the tag), uploads the package as the artifact `template-package` and decides whether to push. It has `contents: read` only.
- Job `push` runs only for a tag, when `NUGET_USER` is set, and runs in the `nuget` environment. It downloads the `template-package` artifact, logs in with `NuGet/login@v1` (trusted publishing: an OIDC token exchanged for a one-hour temporary key) and runs `dotnet nuget push --skip-duplicate`, where the push step reads the temporary key from the login step's output named `NUGET_API_KEY`. It checks out no code and runs no repository script. It is the only job with `id-token: write`.
- A manual run tests, packs and checks only and never pushes. If `NUGET_USER` is not set, a tag run still tests, packs and checks, prints a warning and does not push.
- If only the `push` job fails, re-run that job: `--skip-duplicate` makes a re-run safe.

## One-time setup

Trusted publishing needs no API key: the login action returns a temporary key for each run. The setup mirrors the framework's. For the reasons behind each item and for the environment protection rules, see [Prerequisites](release.md#prerequisites) in "Release a new version"; only the template-specific values are given here.

1. On nuget.org, add a trusted publishing policy for the package ID `MQDModding.MQDTemplate` with owner `OneAutumnMango`, repository `MQDTemplate`, workflow file `publish.yml` and environment `nuget`.
2. Add the repository secret `NUGET_USER`: the nuget.org profile name that owns the policy (not the email address). It must be a repository secret, not a secret of the `nuget` environment: the `pack` job has no environment, so an environment-only secret looks unset and nothing is pushed.
3. Create the GitHub environment `nuget` and protect it before the first run.

## Check the package locally

Run in Git Bash from the root of the template repository (it needs Python 3):

```bash
dotnet pack pack/MQDModding.MQDTemplate.csproj -c Release -o nupkg
bash scripts/check-template-package.sh nupkg/MQDModding.MQDTemplate.*.nupkg
```

The check scaffolds a mod from the package with `--debug:custom-hive`, so the template installed on your machine is not touched.
