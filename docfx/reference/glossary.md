---
title: Glossary
---

# Glossary

Mod
: A BepInEx plugin built on the framework. It has a unique name, a GUID, optionally an overlay section and any number of modules.

Module
: A unit of mod functionality with an explicit load and unload lifecycle (<xref:MQDFramework.Modding.IModule>). A module usually owns a set of Harmony patches that are applied on load and removed on unload.

Patch context
: A scoped handle (<xref:MQDFramework.Modding.IPatchContext>) through which a module applies and later reverts patches. In the plugin it wraps a Harmony instance; the id formats are in [Modules and mods](modules-and-mods.md).

Overlay entry
: A mod's section in the overlay window (<xref:MQDFramework.UI.ModUIEntry>): a name, description, priority and a draw callback. The window shows it as a section; the guides use "section" for what the player sees and "overlay entry" for the registered object.
