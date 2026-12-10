---
title: Publish to Nexus Mods
---

# Publish to Nexus Mods

Upload a released build to a Nexus Mods page and fill in the page. This page covers two cases: your own mod made from the template, and the framework itself. Nexus has no publishing command-line tool, so every step on the site is manual, and the game must already have a Nexus Mods page before a mod can be listed for it (see the "Mod listing page (Nexus)" row of the [Post-release gaps](../reference/post-release-gaps.md) ledger).

## Prerequisites

- A GitHub release of the mod or of the framework, created by its `release.yml` workflow.
- A Nexus Mods account and a mod page for the game.

## Publish your own mod

### What you upload

Upload `<Name>-<version>-BepInEx.zip` from the assets of your mod's GitHub release. The release is created by the `release.yml` workflow when you push a version tag (see [Set up CI and releases for your mod](set-up-ci-for-your-mod.md)). The same zip is also the `package` artifact of every CI run, and `bash scripts/package.sh <version> dist` writes it locally. The zip has this layout:

```text
BepInEx/plugins/<Name>/
    <Name>.dll
    LICENSE
```

`LICENSE` is present only when the repository has one. The paths start at `BepInEx/`, so the zip extracts into the game folder: by hand, or with a mod manager such as Vortex. The mod's DLL is the only DLL: the framework is a separate requirement and is not inside the mod's zip.

### Before you upload

1. Tag the release as described in [Set up CI and releases for your mod](set-up-ci-for-your-mod.md) and wait for the release workflow to create the GitHub release.
2. Download the zip from the release and open it. Check that it contains only the layout above: no game files, no game assemblies and no decompiled code.
3. Check that the version you enter on the Nexus page equals the tag (for example `1.0.1`, with no `v` prefix).
4. Read Nexus's current rules for AI-generated content and for permissions and credits, and follow them. They change, so do not rely on an earlier reading.

### Upload steps

1. Open the mod page and go to its Files tab.
2. Add a main file: choose the zip and enter the version from the tag.
3. Mark the requirements: BepInEx 5 and MQDFramework are required. Add ScriptEngine as an optional requirement; it is needed only for hot reload (see [Set up hot reload](set-up-hot-reload.md)).
4. Paste the changelog entry for this version, from the Changelog section of `<Name>/README.md`, as the file description or changelog.
5. Save, and check that the file is downloadable and that the version shown matches the tag.

### Page text

The template's `<Name>/README.md` is the page text. Replace its placeholders before the first upload: a one-sentence description, the features, any configuration options and the link to your source repository. Keep the Requirements and Installation sections: they name BepInEx 5 and the MQDFramework version your mod needs (see [Change the framework version](set-up-ci-for-your-mod.md#change-the-framework-version)), and tell the player to extract both zips into the game folder.

## Publish the framework

Use this section to publish a build of MQDFramework itself. Nexus is where players find the framework; the GitHub release and the NuGet package are the other distribution channels.

### What you upload

Upload `MQDFramework-<version>-BepInEx.zip` from the assets of the GitHub release (the release flow is in [Release a new version](release.md)). The zip has this layout:

```text
BepInEx/plugins/MQDFramework/
    MQDFramework.dll
    MQDFramework.Core.dll
    LICENSE
```

The paths in the zip start at `BepInEx/`, so it extracts into the game folder: by hand, or with a mod manager such as Vortex. Both DLLs must end up next to each other, because the plugin cannot start without the Core library. The loose DLLs and XML files in the release are for authors who build against the framework; do not upload them as the main file.

### Before you upload

1. Tag the release as described in [Release a new version](release.md) and wait for the `Release` workflow to create the GitHub release.
2. Download the zip from the release and open it. Check that it contains only the three files above: no game files, no game assemblies and no decompiled code.
3. Check that the version you enter on the Nexus page equals the tag (for example `1.0.1`, with no `v` prefix).
4. Read Nexus's current rules for AI-generated content and for permissions and credits, and follow them. They change, so do not rely on an earlier reading.

### Upload steps

1. Open the mod page and go to its Files tab.
2. Add a main file: choose the zip and enter the version from the tag.
3. Mark the requirements: BepInEx 5 is required. Add ScriptEngine as an optional requirement; it is needed only for hot reload (see [Set up hot reload](set-up-hot-reload.md)).
4. Paste the entry for this version from `CHANGELOG.md` as the file description or changelog.
5. Save, and check that the file is downloadable and that the version shown matches the tag.

### Page text checklist

- What the framework is: a BepInEx 5 plugin that provides an in-game overlay, a module system and hot-reload support for a Unity Mono game.
- Requirements: BepInEx 5 (and, optionally, ScriptEngine for hot reload).
- Install steps: extract the zip into the game folder so that both DLLs are in `BepInEx/plugins/MQDFramework/`, then start the game and check `BepInEx/LogOutput.log` (see [Install BepInEx and the framework](install-framework.md)).
- A note on hot reload: it works only for mods loaded through ScriptEngine, and a mod must clean up after itself (see [Make a mod reload-safe](make-a-mod-reload-safe.md)).
- A link to the source repository.
- The license: MIT.

## Next steps

- Download the file from the Nexus page and check that its layout matches "What you upload".
- Build and publish releases from GitHub: [Set up CI and releases for your mod](set-up-ci-for-your-mod.md).
