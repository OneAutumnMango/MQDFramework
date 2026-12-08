---
title: Release a new version
---

# Release a new version

Publish a new version of the framework by bumping the version, moving the changelog entries, and pushing a tag that `release.yml` turns into a GitHub release.

## Prerequisites

- Write access to the repository and its remote. The release workflow has run on GitHub for the tags `0.1.0`, `0.1.1` and `0.1.2`; see [Status and known issues](../reference/status-and-known-issues.md).
- A clean working tree on the commit you want to release, with the build, the unit tests and the lint check passing (see [Run the unit tests and the lint check](run-unit-tests.md)).
- The new version number, for example `0.2.0`.

## Steps

1. Bump the version in the `[BepInPlugin]` attribute of <xref:MQDFramework.FrameworkPlugin> in `src/MQDFramework/FrameworkPlugin.cs`. This is the only place to change: the startup log message (`MQDFramework <version> loaded`) is built from it.
2. In `CHANGELOG.md`, move the entries under Unreleased to a heading for the new version.
3. Commit both changes.
4. Check that the tag you are about to create matches the plugin version: run `bash scripts/check-tag-version.sh 0.2.0` (with your version). It exits 0 when they are equal.
5. Tag the commit with exactly the plugin version, with no `v` prefix: `git tag 0.2.0`, not `git tag v0.2.0`.
6. Push the commit and then the tag: `git push` and `git push origin 0.2.0`.
7. Open the Actions tab of the repository. The `Release` workflow runs on the tag (it matches `?*.?*.?*`), runs the `ci.yml` jobs, checks that the tag equals the plugin version, and creates the GitHub release with the packaged files. It refuses a tag that differs from the plugin version.
8. Open the new release and check that its assets are the files described for `scripts/package.sh` under Scripts in [Repository layout](../reference/repository-layout.md).
9. Bump the framework version in `MQDTemplate` (csproj, `BepInDependency`, `MyMod/README.md`), so that new mods build against the release you just made. The three places are listed in [Set up CI and releases for your mod](set-up-ci-for-your-mod.md#change-the-framework-version).

## Preview the release files without tagging

1. Build in Release with `dotnet build MQDFramework.sln -c Release`.
2. Run `bash scripts/package.sh <version> <outdir>` from the repository root. It writes the same files that the release contains into `<outdir>`.
3. Alternatively, run the `Release` workflow manually from the Actions tab. A manual run is a dry run: it uploads the packaged files as the `release-assets` workflow artifact and creates no release.

## If the release workflow fails

If the version check step fails, no release was created, because that step runs before the release is created. Delete the tag (`git tag -d <tag>`, `git push origin --delete <tag>`) and push the correct tag. Re-running a failed tag release also fails on the existing release if a release was already created; see [Status and known issues](../reference/status-and-known-issues.md).
