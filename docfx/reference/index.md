---
title: Reference
---

# Reference

Reference pages state facts to look up, such as settings, defaults, commands and file formats. They describe the framework without teaching or arguing for it.

## For mod makers

- [Compatibility](compatibility.md): supported Unity scripting backend, BepInEx and .NET versions, and the `netstandard.dll` requirement.
- [Settings](settings.md): the config file location, every key with its default, normalization and the invalid `ToggleKey` fallback.
- [Modules and mods](modules-and-mods.md): the module and mod types, the `BaseModule` lifecycle, `ModuleManager` and `ModManager`, and patch contexts.
- [Overlay and UI](overlay-and-ui.md): the window, section ordering, widgets, colours, the log panel, draw-callback errors, self-test entries and the Tools panel.
- [Diagnostics formats](diagnostics-formats.md): scene dump text and JSON, reflection dump format, limits and caps, and `SafePatch` outcomes and report.
- [Mod template reference](mod-template.md): the `MQDTemplate` scaffold parameters, deploy folders and `GameDir`/`ManagedDir` properties, the framework package, the generated CI workflows, the files to change and how to update the framework version.
- [Status and known issues](status-and-known-issues.md): what has and has not been verified, and the known limitations.
- [Glossary](glossary.md): the terms mod, module, patch context and overlay entry.
- [API reference](xref:MQDFramework.Modding): the generated API documentation, linked from the navigation.

## For framework contributors

- [Repository layout](repository-layout.md): directories, scripts, build, test, lint and docs commands, code style and workflows.
