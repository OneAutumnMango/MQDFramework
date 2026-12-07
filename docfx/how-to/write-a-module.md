---
title: Write a module
---

# Write a module

Create a module that applies Harmony patches when it loads and removes them when it unloads, and register it with the mod's <xref:MQDFramework.Modding.ModuleManager>.

## Prerequisites

- A mod project that derives from <xref:MQDFramework.Reload.ReloadableMod> and registers with the framework (see [Add a section and widgets to the overlay](add-an-overlay-section.md)).
- The module types and their lifecycle in [Modules and mods](../reference/modules-and-mods.md); for the reasoning behind the two levels, see [Mods and modules](../explanation/mods-and-modules.md).

## Steps

1. Derive a class from <xref:MQDFramework.HarmonyModule>.
2. Pass an <xref:MQDFramework.Logging.ILog> to the base constructor. In a plugin, create one with `new BepInExLogAdapter(Logger)`.
3. Override `ModuleName` and return a name that is unique within the mod.
4. Override `ApplyPatches(Harmony)` and apply the patches through the `Harmony` instance it receives. That instance belongs to this module's patch context, so the patches are tied to this module.
5. Leave `RemovePatches` alone unless the module needs extra cleanup. The default removes every patch of the module's Harmony instance. If you override it, call `base.RemovePatches(harmony)`.

[!code-csharp[](../../samples/SampleMod/SampleModPlugin.cs#harmony-module)]

6. In the plugin's `Awake`, after `RegisterMod`, call `Modules.RegisterModule` with a new instance of the module.
7. Call `Modules.LoadModule` with the module name inside a `try`/`catch`, and log the exception. An exception thrown by the module's own load reaches the caller, and it must not escape `Awake`.

[!code-csharp[](../../samples/SampleMod/SampleModPlugin.cs#register-mod)]

8. To unload on your own, call `Modules.UnloadModule` with the module name. `ReloadableMod` unloads all modules when the mod is destroyed.
9. If you manage a `ModuleManager` yourself (without `ReloadableMod`), call `UnloadAll` before `Clear()`; `Clear()` forgets the modules without unloading them.
10. To isolate and roll back failing patch classes, apply them with <xref:MQDFramework.Patching.SafePatch>; see [Apply a patch safely](apply-a-patch-safely.md).

Copy the built mod DLL into `BepInEx/plugins` (a subfolder is fine); for the result in the game, see [Add a section and widgets to the overlay](add-an-overlay-section.md). To test the module without a game, see [Unit-test a module without a game](../tutorials/test-a-module.md).
