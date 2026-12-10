---
title: How-to guides
---

# How-to guides

How-to guides give the steps for one specific goal. Use them when you already know what you want to achieve.

## For mod makers

- [Install BepInEx and the framework](install-framework.md): install BepInEx, install the framework from a release or from source, confirm that it loads and open the overlay.
- [Reference the framework from NuGet](reference-the-framework-from-nuget.md): compile a mod against the framework with a `PackageReference`, or against a local feed or a folder of DLLs.
- [Work with settings](work-with-settings.md): change the config file, change the overlay key and read the settings from a mod.
- [Add a section and widgets to the overlay](add-an-overlay-section.md): register a mod, draw widgets and check the result.
- [Write a module](write-a-module.md): create a Harmony module and register and load it.
- [Set up hot reload](set-up-hot-reload.md): configure ScriptEngine, deploy a mod to the scripts folder and use a mod without `ReloadableMod`.
- [Make a mod reload-safe](make-a-mod-reload-safe.md): clean up everything a mod creates so a reload leaves nothing behind.
- [Load asset bundles](load-asset-bundles.md): build a Unity asset bundle, load it from a file or from the mod's DLL and have it unloaded on reload.
- [Use the content registry](use-the-content-registry.md): claim content ids so mods cannot clash, and have a reload remove them.
- [Find objects in the running game](find-objects.md): find scene objects by type, name or path.
- [Dump the scene hierarchy](dump-a-scene.md): write the scene hierarchy to a text or JSON file from the overlay or from code.
- [Dump the fields and properties of an object](dump-a-type.md): print an object's members as text.
- [Apply a patch safely](apply-a-patch-safely.md): apply Harmony patch classes one at a time and read the report.
- [Troubleshoot problems](troubleshoot.md): fixes for the framework not loading, a silent overlay key, an empty log panel and reload errors.
- [Start on a real game build](start-on-a-real-build.md): check a real game's engine, loader and anti-cheat before writing game code.
- [Install the template from NuGet](install-the-template-from-nuget.md): install, update and remove the `MQDModding.MQDTemplate` template package, or install the template from a clone.
- [Set up CI and releases for your mod](set-up-ci-for-your-mod.md): build and package a template-made mod on GitHub and publish a release from a version tag.
- [Publish to Nexus Mods](publish-to-nexus.md): upload the release zip to a Nexus Mods page by hand and fill in the page text.

## For framework contributors

- [Run the unit tests and the lint check](run-unit-tests.md): run the Core tests and the formatting check, and see what the tests cover.
- [Run the manual in-game checks](run-manual-checks.md): run the checklist M1 to M13 against a real game and record the results.
- [Deploy the framework automatically](deploy-automatically.md): set `DeployDir` so every build copies the framework into the game.
- [Release a new version](release.md): bump the version, update the changelog and push the tag that creates the release.
- [Release the template](release-the-template.md): bump the framework pin, tag the template repository and publish the template package.
- [Build and publish the documentation](publish-docs.md): build the site, browse it with working search and publish it with GitHub Pages.
