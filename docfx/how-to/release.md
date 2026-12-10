---
title: Release a new version
---

# Release a new version

Publish a new version of the framework by bumping the version, moving the changelog entries, and pushing a tag that `release.yml` turns into a GitHub release and a NuGet package.

## Prerequisites

- Write access to the repository and its remote. The release workflow has run on GitHub for the tags `0.1.0`, `0.1.1` and `0.1.2`; see [Status and known issues](../reference/status-and-known-issues.md).
- A clean working tree on the commit you want to release, with the build, the unit tests and the lint check passing (see [Run the unit tests and the lint check](run-unit-tests.md)).
- The new version number, for example `0.2.0`.
- For the NuGet package. If `NUGET_USER` is not set, the `nuget-push` job is skipped with a warning and the release still succeeds. If `NUGET_USER` is set but the nuget.org policy or the `nuget` environment is missing or does not match, the `nuget-push` job runs and fails after the GitHub release already exists: the run turns red, so fix the setup and re-run only that job (`--skip-duplicate` makes a re-run safe).
  - A nuget.org account that owns or will create the package ID `MQDModding.MQDFramework`.
  - A trusted publishing policy for this repository on nuget.org: owner `OneAutumnMango`, repository `MQDFramework`, workflow file `release.yml`, environment `nuget`.
  - The `NUGET_USER` secret, set to the nuget.org user name (not an email address) that owns the policy. It must be a repository secret, not a secret of the `nuget` environment: the `nuget` job has no environment and reads it to decide whether to push, so an environment-only secret looks unset and nothing is ever pushed (only a warning is printed).
  - A GitHub environment named `nuget` in the repository settings, with a deployment rule that limits it to tags matching `*.*.*`, and preferably a required reviewer. GitHub creates an environment with no protection the first time a workflow names it. The tag rule stops a run on a branch (a manual run, or a workflow edited on a branch) from using the environment and its OIDC login; it does not stop someone with write access from pushing a matching tag. A required reviewer on the environment is what gates tag runs.

  No NuGet API key is stored anywhere. The `nuget-push` job asks GitHub for a short-lived OIDC token, `NuGet/login@v1` exchanges it for a temporary API key that lasts one hour, and the push uses that key. `NUGET_USER` is only a user name.

## Steps

1. Bump the version in the `[BepInPlugin]` attribute of <xref:MQDFramework.FrameworkPlugin> in `src/MQDFramework/FrameworkPlugin.cs`. This is the only place to change: the startup log message (`MQDFramework <version> loaded`) is built from it.
2. In `CHANGELOG.md`, move the entries under Unreleased to a heading for the new version.
3. Commit both changes.
4. Check that the tag you are about to create matches the plugin version: run `bash scripts/check-tag-version.sh 0.2.0` (with your version). It exits 0 when they are equal.
5. Tag the commit with exactly the plugin version, with no `v` prefix: `git tag 0.2.0`, not `git tag v0.2.0`.
6. Push the commit and then the tag: `git push` and `git push origin 0.2.0`.
7. Open the Actions tab of the repository. The `Release` workflow runs on the tag (it matches `?*.?*.?*`), runs the `ci.yml` jobs, checks that the tag equals the plugin version, and creates the GitHub release with the packaged files. It refuses a tag that differs from the plugin version.
   - The `nuget` job runs in the same workflow run. It packs `src/MQDFramework.Package` from the `ci.yml` build, runs `scripts/check-nuget-package.sh` and `scripts/check-nuget-consumer.sh`, and uploads the package as the `nuget-package` workflow artifact.
   - The `nuget-push` job runs only for a tag, and only when the `NUGET_USER` secret is set; otherwise the `nuget` job prints a warning and the package is built and checked but not pushed. It waits for the `package` job (the GitHub release), so a NuGet version is never published without its release. It runs in the `nuget` environment and pushes the package through NuGet trusted publishing.
8. Open the new release and check that its assets are the files described for `scripts/package.sh` under Scripts in [Repository layout](../reference/repository-layout.md).
9. Check that the `nuget-push` job succeeded (or was skipped on purpose), then check that the version appears on nuget.org.
10. Release the template after the framework: bump `MQDFrameworkVersion`, `[BepInDependency]` and the mod README in the template, then tag the template repository with its own `X.Y.Z` version (independent of the framework version; the first template tag is chosen at release time). See [Install the template from NuGet](install-the-template-from-nuget.md#for-the-templates-maintainers) and the "Releasing the template" section of the template repository's [CONTRIBUTING.md](https://github.com/OneAutumnMango/MQDTemplate/blob/main/CONTRIBUTING.md#releasing-the-template). The framework-side view of the places to bump is in [Set up CI and releases for your mod](set-up-ci-for-your-mod.md#change-the-framework-version).
    - A template tag must be a version (`X.Y.Z`, optionally with a prerelease suffix such as `-rc1`); any other tag fails the template's version check before anything is pushed.
    - The template repository's root is also the scaffold, so the scaffold's own `Release` workflow (`release.yml`, the one every scaffolded mod gets) starts on the same tag as the template's `Publish` workflow. Its tag check compares the tag with `PluginVersion` in `MyMod/Plugin.cs` and is expected to fail, so a red `Release` run on a template tag is normal and harmless: it pushes nothing, and the package is published only by `Publish`. Never tag the template with the scaffold's current `PluginVersion`: the check would pass and that workflow would create a GitHub release with `MyMod-<version>-BepInEx.zip`.
11. Record the release on [Status and known issues](../reference/status-and-known-issues.md) when it changes what has been verified (for example a first run of a job or path that had not run before). The first NuGet release, 0.2.0 on 2026-12-10, is already recorded there.

## Preview the release files without tagging

1. Build in Release with `dotnet build MQDFramework.sln -c Release`.
2. Run `bash scripts/package.sh <version> <outdir>` from the repository root. It writes the same files that the release contains into `<outdir>`.
3. To check the NuGet package, run `dotnet pack src/MQDFramework.Package -c Release -p:PackageVersion=<version> -o <nupkgdir>` after the build, then `bash scripts/check-nuget-package.sh <nupkgdir>/MQDModding.MQDFramework.<version>.nupkg <version>`. The check exits 0 when the layout is right. For a build test against the package, run `bash scripts/check-nuget-consumer.sh <nupkgdir> <version>`.
4. Alternatively, run the `Release` workflow manually from the Actions tab. A manual run is a dry run: it uploads the packaged files as the `release-assets` workflow artifact and the NuGet package as the `nuget-package` artifact, and creates no release and pushes nothing.

## If the release workflow fails

If the version check step fails, no release was created, because that step runs before the release is created. Delete the tag (`git tag -d <tag>`, `git push origin --delete <tag>`) and push the correct tag. If only the `nuget-push` job failed, re-run that job from the Actions tab; the push uses `--skip-duplicate`, so a version that is already on nuget.org is not an error. Re-running a failed tag release also fails on the existing release if a release was already created; see [Status and known issues](../reference/status-and-known-issues.md).
