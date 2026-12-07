---
title: Modules and mods
---

# Modules and mods

A module is a unit of mod functionality with an explicit load and unload lifecycle. A mod is registered with the global <xref:MQDFramework.Modding.ModManager> and owns a <xref:MQDFramework.Modding.ModuleManager> that holds its modules.

## The types

| Type | Role |
| --- | --- |
| <xref:MQDFramework.Modding.IModule> | The contract: `ModuleName` (unique within a mod), `IsLoaded`, and `Load` and `Unload`, which each take an <xref:MQDFramework.Modding.IPatchContext>. |
| <xref:MQDFramework.Modding.BaseModule> | Implements `OnLoad` and `OnUnload` and manages the load state. |
| <xref:MQDFramework.HarmonyModule> | A `BaseModule` for Harmony. Implement `ApplyPatches(Harmony)`; `RemovePatches(Harmony)` can be overridden. |
| <xref:MQDFramework.Modding.ModuleManager> | The registry of one mod's modules. |
| <xref:MQDFramework.Modding.ModManager> | The global registry of mods, each with its own `ModuleManager`. |
| <xref:MQDFramework.Modding.ModEntry> | A registered mod: its name, its GUID and its `ModuleManager`. |
| <xref:MQDFramework.Modding.IPatchContext> and <xref:MQDFramework.Modding.IPatchContextFactory> | The scope a module patches through, and its factory. |

## Lifecycle of BaseModule

`Load` and `Unload` are guarded so the state stays consistent:

| Situation | Result |
| --- | --- |
| `Load` while already loaded | Warning logged, `OnLoad` is not called again. |
| `OnLoad` throws | An error is logged, the exception is rethrown, `IsLoaded` stays `false`. |
| `Unload` while not loaded | Warning logged, `OnUnload` is not called. |
| `OnUnload` throws | The module is already marked unloaded before `OnUnload` runs, so `IsLoaded` is `false`. An error is logged and the exception is rethrown. |

`BaseModule` is not thread-safe and is used from the main thread. Its constructor takes an <xref:MQDFramework.Logging.ILog> for these messages; a `null` log discards them. In the plugin, <xref:MQDFramework.BepInExLogAdapter> adapts a BepInEx logger (`new BepInExLogAdapter(Logger)`).

A throwing `OnLoad` leaves whatever it had already done in place, so a module that applies several patches can end up with some of them applied. <xref:MQDFramework.Patching.SafePatch> isolates and rolls back patch failures; see [Diagnostics formats](diagnostics-formats.md).

## ModuleManager and ModManager

`ModManager` holds mods by name; each `ModEntry` has the mod's GUID and its `ModuleManager`. A `ModuleManager` comes from the `Modules` property of <xref:MQDFramework.Reload.ReloadableMod> or from `ModManager.RegisterMod(name, guid)`.

`ModuleManager` operations:

| Method | Behaviour |
| --- | --- |
| `RegisterModule(m)` | A name that is already registered is rejected with a warning; the first registration is kept. A `null` module throws `ArgumentNullException`. |
| `LoadModule(name)` | Returns `false` if the module is unknown (error logged) or already loaded (warning logged). Otherwise loads it and returns `true`. An exception thrown by the module's own load propagates to the caller. |
| `UnloadModule(name)` | Returns `false` if the module is unknown or not loaded. An exception from the module's unload propagates. |
| `UnloadAll()` | Unloads every loaded module. A module that throws is logged as an error and does not stop the others; nothing is thrown. |
| `IsModuleLoaded`, `GetAllModuleNames`, `GetLoadedModuleNames` | Queries. The name lists are snapshots. |
| `Clear()` | Forgets registrations and cached contexts without unloading. |

`ModManager` operations:

| Method | Behaviour |
| --- | --- |
| `RegisterMod(modName, modGuid)` | Returns the existing `ModuleManager` (and logs a warning) when the name is already registered. |
| `UnregisterMod` | Unloads all of the mod's modules (failures are logged, not thrown) and removes the mod. |
| `Clear()` | Drops everything without unloading. |

## Patch contexts

Each module gets a patch context from the <xref:MQDFramework.Modding.IPatchContextFactory>. The context is created lazily on the module's first load and reused across unload and reload of that module. Its id is `<mod GUID>.<module name>`.

In the plugin the factory is <xref:MQDFramework.HarmonyPatchContextFactory>, which returns a <xref:MQDFramework.HarmonyPatchContext> carrying a Harmony instance with that id. `HarmonyModule` extracts the Harmony instance and calls `ApplyPatches` and `RemovePatches`; given a context that is not a `HarmonyPatchContext` it throws `InvalidOperationException`.

The default `RemovePatches` calls `UnpatchSelf()`, which removes every patch made by that Harmony instance, that is, by that one module.
