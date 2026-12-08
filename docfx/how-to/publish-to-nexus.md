---
title: Publish to Nexus Mods
---

# Publish to Nexus Mods

Upload a released MQDFramework build to a Nexus Mods page and fill in the page. Nexus is the only distribution target for the framework. Nexus has no publishing command-line tool, so every step on the site is manual, and the game must already have a Nexus Mods page before a mod can be listed for it (see the "Mod listing page (Nexus)" row of the [post-release gaps](../reference/post-release-gaps.md) ledger).

## What you upload

Upload `MQDFramework-<version>-BepInEx.zip` from the assets of the GitHub release (the release flow is in [Release a new version](release.md)). The zip has this layout:

```text
BepInEx/plugins/MQDFramework/
    MQDFramework.dll
    MQDFramework.Core.dll
    LICENSE
```

The paths in the zip start at `BepInEx/`, so it extracts into the game folder: by hand, or with a mod manager such as Vortex. Both DLLs must end up next to each other, because the plugin cannot start without the Core library. The loose DLLs and XML files in the release are for authors who build against the framework; do not upload them as the main file.

## Before you upload

1. Tag the release as described in [Release a new version](release.md) and wait for the `Release` workflow to create the GitHub release.
2. Download the zip from the release and open it. Check that it contains only the three files above: no game files, no game assemblies and no decompiled code.
3. Check that the version you enter on the Nexus page equals the tag (for example `0.2.0`, with no `v` prefix).
4. Read Nexus's current rules for AI-generated content and for permissions and credits, and follow them. They change, so do not rely on an earlier reading.

## Upload steps

1. Open the mod page and go to its Files tab.
2. Add a main file: choose the zip and enter the version from the tag.
3. Mark the requirements: BepInEx 5 is required. Add ScriptEngine as an optional requirement; it is needed only for hot reload (see [Set up hot reload](set-up-hot-reload.md)).
4. Paste the entry for this version from `CHANGELOG.md` as the file description or changelog.
5. Save, and check that the file is downloadable and that the version shown matches the tag.

## Page text checklist

- What the framework is: a BepInEx 5 plugin that provides an in-game overlay, a module system and hot-reload support for a Unity Mono game.
- Requirements: BepInEx 5 (and, optionally, ScriptEngine for hot reload).
- Install steps: extract the zip into the game folder so that both DLLs are in `BepInEx/plugins/MQDFramework/`, then start the game and check `BepInEx/LogOutput.log` (see [Install BepInEx and the framework](install-framework.md)).
- A note on hot reload: it works only for mods loaded through ScriptEngine, and a mod must clean up after itself (see [Make a mod reload-safe](make-a-mod-reload-safe.md)).
- A link to the source repository.
- The license: MIT.
