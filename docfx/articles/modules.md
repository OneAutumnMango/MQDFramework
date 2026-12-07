---
title: Modules
---

# Modules

A module is a unit of mod functionality with an explicit load/unload lifecycle. The usual use is a group of Harmony patches that can be switched on and off at runtime.

## The types

- <xref:MQDFramework.Modding.IModule>: the contract. `ModuleName` (unique within a mod), `IsLoaded`, and `Load` and `Unload`, which each take an <xref:MQDFramework.Modding.IPatchContext>.
- <xref:MQDFramework.Modding.BaseModule>: implement `OnLoad` and `OnUnload` and let the base class manage state.
- <xref:MQDFramework.HarmonyModule>: a `BaseModule` for Harmony. Implement `ApplyPatches(Harmony)`; optionally override `RemovePatches(Harmony)`.
- <xref:MQDFramework.Modding.ModuleManager>: the registry of one mod's modules.
- <xref:MQDFramework.Modding.ModManager>: the global registry of mods, each with its own `ModuleManager`.
- <xref:MQDFramework.Modding.IPatchContext> and <xref:MQDFramework.Modding.IPatchContextFactory>: the scope a module patches through.

## Lifecycle of BaseModule

`Load` and `Unload` are guarded so the state stays consistent:

| Situation | Result |
| --- | --- |
| `Load` while already loaded | Warning logged, `OnLoad` is not called again. |
| `OnLoad` throws | An error is logged, the exception is rethrown, `IsLoaded` stays `false`. |
| `Unload` while not loaded | Warning logged, `OnUnload` is not called. |
| `OnUnload` throws | The module is already marked unloaded before `OnUnload` runs, so `IsLoaded` is `false`. An error is logged and the exception is rethrown. |

`BaseModule` is not thread-safe; use it from the main thread. Pass an <xref:MQDFramework.Logging.ILog> to the constructor for these messages (a `null` log discards them). In the plugin, <xref:MQDFramework.BepInExLogAdapter> adapts a BepInEx logger (`new BepInExLogAdapter(Logger)`).

A throwing `OnLoad` leaves whatever it had already done in place. If a module applies several patches, a failure halfway can leave some of them applied; use <xref:MQDFramework.Patching.SafePatch> (see [Debugging helpers](debugging-helpers.md#safepatch)) to isolate and roll back failures.

## ModuleManager and ModManager

`ModManager` holds mods by name; each <xref:MQDFramework.Modding.ModEntry> has the mod's GUID and its `ModuleManager`. You normally get a `ModuleManager` from the `Modules` property of <xref:MQDFramework.Reload.ReloadableMod> or from `ModManager.RegisterMod(name, guid)`.

`ModuleManager` operations:

| Method | Behaviour |
| --- | --- |
| `RegisterModule(m)` | A name that is already registered is rejected with a warning; the first registration is kept. A `null` module throws `ArgumentNullException`. |
| `LoadModule(name)` | Returns `false` if the module is unknown (error logged) or already loaded (warning logged). Otherwise loads it and returns `true`. **An exception thrown by the module's own load propagates to the caller.** |
| `UnloadModule(name)` | Returns `false` if the module is unknown or not loaded. An exception from the module's unload propagates. |
| `UnloadAll()` | Unloads every loaded module. A module that throws is logged as an error and does not stop the others; nothing is thrown. |
| `IsModuleLoaded`, `GetAllModuleNames`, `GetLoadedModuleNames` | Queries. The name lists are snapshots. |
| `Clear()` | Forgets registrations and cached contexts without unloading. Call `UnloadAll` first. |

`ModManager.RegisterMod(modName, modGuid)` returns the existing `ModuleManager` (and logs a warning) when the name is already registered. `UnregisterMod` unloads all of the mod's modules (failures are logged, not thrown) and removes it. `ModManager.Clear()` drops everything without unloading.

Because `LoadModule` can throw, wrap it in `try`/`catch` when a failure in one module must not stop the rest of your `Awake`.

## Patch contexts

Each module gets a patch context from the <xref:MQDFramework.Modding.IPatchContextFactory>, created lazily on its first load and reused across unload and reload of that module. Its id is `<mod GUID>.<module name>`. In the plugin the factory is <xref:MQDFramework.HarmonyPatchContextFactory>, which returns a <xref:MQDFramework.HarmonyPatchContext> carrying a Harmony instance with that id. `HarmonyModule` extracts the Harmony instance and calls your `ApplyPatches`/`RemovePatches`; if it is handed a context that is not a `HarmonyPatchContext` it throws `InvalidOperationException`.

The default `RemovePatches` calls `UnpatchSelf()`, which removes every patch made by that Harmony instance (that is, by that one module). Override it only if you need extra cleanup, and call `base.RemovePatches(harmony)` as the sample does.

## The sample module

[!code-csharp[](../../samples/SampleMod/SampleModPlugin.cs#harmony-module)]

This module applies no patches; it only logs. A real module would patch methods inside `ApplyPatches`, for example with `SafePatch.Apply(harmony, new[] { typeof(MyPatches) }, log)`. Harmony patch classes are annotated with `[HarmonyPatch]` as usual.

## Testing modules without a game

Because `IModule`, `BaseModule`, `ModuleManager` and `ModManager` are in Core, they can be unit-tested against fake `ILog` and `IPatchContextFactory` implementations. See [Testing](testing.md#writing-tests-against-the-fakes).
