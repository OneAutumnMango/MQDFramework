---
title: Set up CI and releases for your mod
---

# Set up CI and releases for your mod

Build and package your mod on GitHub on every push, and publish a GitHub release with the Nexus zip when you push a version tag. A mod made from the `MQDTemplate` template already contains the two workflows, so there is nothing to write: push the mod to GitHub and they run. The template's own workflows (`ci.yml` and `template-test.yml`) passed on GitHub before the 2026-12-09 changes; the new `snapshots` job, the CSharpier steps and the flag scaffold have not run on GitHub yet, and `release.yml` has not yet run on a real tag, so if a first run fails, see [Troubleshoot](#troubleshoot).

## Prerequisites

- A mod created from the template (see [Make a mod from the template](../tutorials/mod-from-template.md)) that builds locally with `dotnet build -c Release`.
- The mod pushed to a GitHub repository, with GitHub Actions enabled for it.
- No secrets and no repository settings to change: the workflows use only the default `GITHUB_TOKEN`.

## What the workflows do

The template puts two workflow files in `.github/workflows/` of your mod. They carry your mod's name, because the template renames the placeholder `MyMod` everywhere, including these files. The Actions tab shows them as `CI` and `Release`.

| Workflow | Runs when | What it does |
| --- | --- | --- |
| CI (`ci.yml`) | A push to `main` or `master`, a pull request, or a manual run from the Actions tab | Restores packages and the pinned tools, checks the code format with CSharpier, builds `<Name>.sln` in Release, packages the Nexus zip with `scripts/package.sh` and uploads it as the workflow artifact `package`. It caches the downloaded framework DLLs (`libs/`) and the NuGet packages. Both caches are keyed on the mod's csproj. |
| Release (`release.yml`) | A push of a tag `X.Y.Z`, or a manual run from the Actions tab | Checks that the tag equals `PluginVersion` in `Plugin.cs`, runs `ci.yml`, then creates a GitHub release with the zip attached. The run also uploads the zip as the `package` artifact. A manual run is a dry run: it builds and packages, uploads the `package` artifact and creates no release. |

Both run on `ubuntu-latest` with .NET SDK `9.0.x`. `release.yml` has `contents: write` permission only on the job that creates the release; everything else has `contents: read`.

## Download the zip from a CI run

1. Open the Actions tab of your repository and select a run of the CI workflow (`ci.yml`). A run of the Release workflow (`release.yml`) uploads the same `package` artifact.
2. Under Artifacts, download `package`.
3. Open the downloaded archive. Check that it holds `<Name>-<version>-BepInEx.zip`, and that this zip holds `BepInEx/plugins/<Name>/<Name>.dll` (and a `LICENSE` file when the repository has one). It holds no game files.

## Release a version

1. Set `PluginVersion` in `Plugin.cs` to the new version, for example `1.0.1`. Use three numbers.
2. Commit and push the change:

   ```powershell
   git commit -am "Release 1.0.1"
   git push
   ```

3. Create the tag with exactly that version, with no `v` prefix, and push it:

   ```powershell
   git tag 1.0.1
   git push origin 1.0.1
   ```

4. Open the Actions tab and wait for the Release workflow (`release.yml`) to finish.
5. Open the repository's Releases page. Check that release `1.0.1` exists and that its assets include `<Name>-1.0.1-BepInEx.zip`.

The Release workflow stops before it packages anything when the tag differs from `PluginVersion`, for example the tag `v1.0.1` or the tag `1.0.1` while `Plugin.cs` says `1.0.0`. The step `Tag must equal PluginVersion` fails with a message like `Tag 'v1.0.1' does not match PluginVersion '1.0.0' in CoolMod/Plugin.cs (tags are X.Y.Z, no v prefix)`. No release is created in that case; see [Tag is rejected](#tag-is-rejected).

To try the release path without a tag, run `release.yml` manually from the Actions tab and download the artifact it uploads.

Upload the zip to Nexus Mods by hand: see [Publish to Nexus Mods](publish-to-nexus.md).

## Change the framework version

The mod compiles against the framework release named by three values that must agree. Change all three:

1. `MQDFrameworkVersion` in `<Name>/<Name>.csproj`.
2. The version in `[BepInDependency("com.mqdframework.core", "x.y.z")]` in `Plugin.cs`. BepInEx refuses to load the mod when an older framework is installed.
3. The version in the `MQDFramework x.y.z or later` line of `<Name>/README.md`, which is your Nexus page text.

The libs cache key is a hash of the csproj, so changing `MQDFrameworkVersion` changes the key. The restored cache has no `libs/<version>/` folder for the new version, so the build downloads that release into it.

## Switch to a Windows runner

The workflows use `ubuntu-latest`; the project builds there because it references the .NET Framework reference assemblies from NuGet. To build on Windows instead, change `runs-on: ubuntu-latest` to `runs-on: windows-latest` for the `build` job in `ci.yml`. Nothing else changes: `ci.yml` already sets `shell: bash` for all run steps.

## Troubleshoot

### Framework DLL download fails

The build downloads `MQDFramework.dll` and `MQDFramework.Core.dll` from the framework's GitHub release on first use. When the download fails (no network, or the release does not exist), MSBuild reports the URL it tried.

- Check that `MQDFrameworkVersion` in the csproj names a version that has a release.
- To use DLLs you already have, set `MQDLibsDir` to a folder that holds both DLLs, for example `dotnet build -p:MQDLibsDir=C:\src\MQDFramework\src\MQDFramework\bin\Release\net472\`. The trailing backslash is required, because the project appends the file names to the value. Nothing is downloaded when the files are there.

### Format check fails

CI runs `dotnet csharpier check .` (CSharpier 1.3.0, pinned in `.config/dotnet-tools.json`) and fails on badly formatted code. Fix it locally, then commit:

```powershell
dotnet tool restore
dotnet csharpier format .
```

### Tag is rejected

The tag must be `X.Y.Z` (for example `1.0.1`) and equal `PluginVersion`. A tag with fewer parts, such as `1.0`, does not match the tag filter (`?*.?*.?*`) of `release.yml`, so no Release run starts at all.

When the Release workflow failed because the tag differs from `PluginVersion`, no release was created. Recover:

1. Fix `PluginVersion` in `Plugin.cs` (or decide the tag was wrong), then commit and push the change.
2. Delete the wrong tag locally and on origin.
3. Create the tag again on the fixed commit and push it:

```powershell
git commit -am "Fix PluginVersion"
git push
git tag -d v1.0.1
git push origin --delete v1.0.1
git tag 1.0.1
git push origin 1.0.1
```

Check: the Release workflow runs for the new tag and the step `Tag must equal PluginVersion` passes.

### Actions are disabled on a fork

GitHub does not run workflows in a fork until you enable them: open the Actions tab of the fork and enable workflows.

## Next steps

- Upload the zip to Nexus Mods: [Publish to Nexus Mods](publish-to-nexus.md).
- Run the mod in a game and test it with hot reload: [Set up hot reload](set-up-hot-reload.md).
