---
title: Modules and mods
---

# Modules and mods

A module is a unit of mod functionality with an explicit load and unload lifecycle. A mod is registered with the global <xref:MQDFramework.Modding.ModManager> and owns a <xref:MQDFramework.Modding.ModuleManager> that holds its modules.

## The types

| Type | Role |
| --- | --- |
| <xref:MQDFramework.Modding.IModule> | The contract: `ModuleName` (unique within a mod), `IsLoaded`, and `Load` and `Unload`, which each take an <xref:MQDFramework.Modding.IPatchContext>. |
| <xref:MQDFramework.Modding.BaseModule> | Abstract base. `OnLoad` and `OnUnload` are abstract; `Load` and `Unload` call them and manage `IsLoaded` (see the lifecycle table below). |
| <xref:MQDFramework.HarmonyModule> | A `BaseModule` for Harmony. `ApplyPatches(Harmony)` is abstract; `RemovePatches(Harmony)` is virtual; `ApplyPatchClasses(Harmony, params Type[])` is a protected helper that applies patch classes through `SafePatch` with the module's log and returns the `PatchReport`. |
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

For a plain `BaseModule`, a throwing `OnLoad` leaves whatever it had already done in place, so a module that applies several patches can end up with some of them applied. `HarmonyModule` differs: when `ApplyPatches` throws, its `OnLoad` calls `RemovePatches` (a failure there is ignored) and rethrows the original exception, so the module stays unloaded with no patches left behind. <xref:MQDFramework.Patching.SafePatch> isolates and rolls back patch failures per patch class; see [Diagnostics formats](diagnostics-formats.md).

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
| `RegisterMod(modName, modGuid)` | Returns the existing `ModuleManager` (and logs a warning) when the name is already registered. The GUID is the prefix of the patch context ids of the mod's modules. A `null` name throws `ArgumentNullException`; so does a `null` GUID when the name is new. |
| `RegisterOrReplace(modName, modGuid, patchIdPrefix, out modules)` | Returns a <xref:MQDFramework.Modding.ModRegistration> (below). A `null` name or GUID throws `ArgumentNullException`. `patchIdPrefix` is the prefix of the patch context ids of the new entry's modules; `null` uses `modGuid`. |
| `TryGetModuleManager(modName, out m)` | Returns `true` and the mod's `ModuleManager` if the mod is registered; otherwise `false` and `null`. |
| `IsModuleLoaded(moduleName)` | `true` if any registered mod has a loaded module of that name. |
| `GetAllMods()` | A snapshot of the registered `ModEntry` objects. |
| `UnregisterMod` | Unloads all of the mod's modules (failures are logged, not thrown) and removes the mod. |
| `Clear()` | Drops everything without unloading. |

`RegisterOrReplace` outcomes (`ModRegistration`):

| Outcome | Condition | Effect |
| --- | --- | --- |
| `Registered` | The name was free. | A new entry is created. |
| `Replaced` | The name belongs to an entry with the same GUID (ordinal comparison). | The old entry's loaded modules are unloaded (failures are logged, not thrown), the entry is removed and a fresh entry with an empty `ModuleManager` takes its place. The old `ModuleManager` is no longer listed and its `IsDetached` is `true`: it refuses `RegisterModule` and `LoadModule` with a logged warning, while `UnloadModule`, `UnloadAll` and `Clear` still work. |
| `NameTaken` | The name belongs to a mod with a different GUID. | Nothing changes, `modules` is `null`, nothing is logged. |

## Patch contexts

Each module gets a patch context from the <xref:MQDFramework.Modding.IPatchContextFactory>. The context is created lazily on the module's first load and reused across unload and reload of that module. Its id is `<prefix>.<module name>`, where the prefix is the one the module's `ModuleManager` was created with (see [Harmony ids](#harmony-ids)).

In the plugin the factory is <xref:MQDFramework.HarmonyPatchContextFactory>, which returns a <xref:MQDFramework.HarmonyPatchContext> carrying a Harmony instance with that id. `HarmonyModule` extracts the Harmony instance and calls `ApplyPatches` and `RemovePatches`; given a context that is not a `HarmonyPatchContext` it throws `InvalidOperationException`.

The default `RemovePatches` calls `UnpatchSelf()`, which removes every patch made by that Harmony instance, that is, by that one module.

## ReloadableMod

<xref:MQDFramework.Reload.ReloadableMod> is the base class for mods that BepInEx ScriptEngine reloads. It derives from `BaseUnityPlugin`.

| Member | Behaviour |
| --- | --- |
| `RegisterMod(name, description, drawUI, priority = 100)` | Registers the mod with the framework's `ModManager` (through `RegisterOrReplace`, with the plugin GUID) and the overlay registry. Problems are logged, never thrown. A call after an earlier call that recorded the mod name logs a warning (`RegisterMod was already called for '<registered name>'; ignoring the call for '<new name>'.`) and is ignored. |
| `Modules` | The mod's `ModuleManager`. After `RegisterMod` it is the one held by the `ModManager`; before it, or if the framework is unavailable, it is a standalone registry that is still unloaded on destroy. Reading `Modules` before `RegisterMod` leaves a standalone registry that the framework does not list. In that case `RegisterMod` logs a warning (`Modules was used before RegisterMod; '<name>' keeps its own module registry, which the framework does not list. Call RegisterMod before you read Modules (for example first thing in Awake) to have the framework list it.`), provided the framework's `ModManager` is available and the name is not taken by another mod. Never `null`. |
| `Harmony` | The plugin's Harmony instance, created on first use. Patches made with it are removed on destroy. |
| `CreateOwnedObject(name)` | Creates a game object that is destroyed on destroy. |
| `Bundles` | The plugin's <xref:MQDFramework.Assets.BundleLoader>, created on first use. Every bundle loaded through it is unloaded with `Unload(true)` on destroy (see [Load asset bundles](../how-to/load-asset-bundles.md)). Not run in a game yet. |
| `RegisterContent(contentId)` | Claims a content id in `FrameworkPlugin.Content` for this build; returns `true` when this build owns it afterwards. The id is removed on destroy (see [Use the content registry](../how-to/use-the-content-registry.md)). Not run in a game yet. |
| `OnBeforeCleanup()` | Virtual; called first during cleanup. Exceptions are logged. |

### Cleanup

Cleanup runs once. It is started by the class's own `OnDestroy` and by a hidden component that `RegisterMod`, `RegisterContent`, `Modules`, `Harmony`, `Bundles` and `CreateOwnedObject` add to the plugin's game object the first time any of them does its work (a `RegisterMod` or `RegisterContent` call rejected for an empty name, id or null callback does not add it). Each step runs on its own; a failure is logged and does not skip the later steps.

| Order | Step name in the log | Action |
| --- | --- | --- |
| 1 | `OnBeforeCleanup` | Calls `OnBeforeCleanup()`. |
| 2 | `unloading modules` | Calls `UnloadAll` on the mod's `ModuleManager`. |
| 3 | `removing Harmony patches` | Calls `UnpatchSelf` on the instance from the `Harmony` property. |
| 4 | `destroying owned objects` | Passes the objects created with `CreateOwnedObject` to `Destroy`; Unity removes them at the end of the frame. |
| 5 | `unloading asset bundles` | Calls `UnloadAll(true)` on the `Bundles` loader, so the assets loaded from the bundles are destroyed with them. Bundles that a newer build took over are left alone. |
| 6 | `removing content` | Removes the content ids this build registered (`RemoveGeneration` with the plugin GUID and this build's generation); entries a newer build took over stay. |
| 7 | `unregistering from the mod manager` | Calls `UnregisterMod`, only if the registered `ModuleManager` is still the one this instance registered. |
| 8 | `unregistering from the overlay` | Removes the overlay entry, only if the overlay owner recorded for the name is still this instance and the entry's draw callback is still this instance's. |

### Log messages

| Situation | Level | Text |
| --- | --- | --- |
| A cleanup step threw | Error | `Cleanup step '<step>' failed: <exception>` |
| `RegisterContent` took over a content id of an earlier build of the same plugin (`Replaced`) | Info | `took over content '<id>' of an earlier build of this plugin.` |
| The content id is held by another mod | Error | `content id already registered by another mod: <id> (owner: <guid>)` |
| An older build registered a content id that a newer build of the same plugin holds (`HeldByNewerGeneration`) | Error | `content '<id>' is held by a newer build of this plugin; this older build did not take it back` |
| A bundle of an earlier build of the same plugin was unloaded and taken over | Info | `Asset bundle '<source>' of an earlier build (generation <n>) of this plugin was unloaded; generation <m> took it over.` |
| `RegisterMod` took over the registration of an earlier build of the same plugin (`Replaced`) | Info | `'<name>' took over the registration of an earlier build of this plugin; its modules were unloaded.` |
| The mod name is held by a mod with a different GUID (`NameTaken`) | Error | `mod name already registered by another mod: <name>` |
| The overlay entry of that name belongs to another mod | Error | `mod name already registered by another mod (overlay): <name>` |
| `RegisterMod` got a `null` or empty name | Error | `RegisterMod needs a non-empty name; nothing was registered.` |
| `RegisterMod` got a `null` draw callback | Error | `RegisterMod for '<name>' needs a draw callback; nothing was registered.` |
| `FrameworkPlugin.Mods` is `null` | Error | `MQDFramework did not initialize (no mod manager); '<name>' is not registered with it.` |
| `FrameworkPlugin.UIRegistry` is `null` | Error | `MQDFramework did not initialize (no overlay registry); '<name>' has no overlay entry.` |
| Registering with the mod manager threw | Error | `Could not register '<name>' with the mod manager: <exception>` |
| Registering with the overlay threw | Error | `Could not register '<name>' with the overlay: <exception>` |
| Any other exception inside `RegisterMod` | Error | `RegisterMod failed: <exception>` |
| An owned object could not be destroyed | Error | `Could not destroy owned object: <exception>` |
| The hidden cleanup component could not be added (logged once) | Warning | `Could not add the cleanup component; relying on OnDestroy of <class name>, which must not be hidden: <message>` |

Outcome of each clash:

| Case | Outcome |
| --- | --- |
| `NameTaken` (mod manager) | Nothing is registered, in the mod manager or the overlay. The name is not recorded, so a later `RegisterMod` call is processed normally. |
| Overlay clash | The `ModManager` entry remains registered and the overlay entry is not registered. The name is recorded, so later `RegisterMod` calls are ignored as repeats. |

### Harmony ids

| Owner | Id |
| --- | --- |
| The `Harmony` property of a `ReloadableMod` | `<GUID>.<generation>` |
| Patch contexts of the modules of a `ReloadableMod` | `<GUID>#<generation>.<module name>` |
| Patch contexts of the modules of a mod registered with `ModManager.RegisterMod(name, guid)` | `<mod GUID>.<module name>` |

`<GUID>` is the plugin GUID from `[BepInPlugin]`. If the plugin has no GUID metadata, the full name of the plugin class is used instead; the same value is the GUID that `RegisterMod` passes to the `ModManager`.

The generation is a number taken, once per plugin instance, from a counter in the framework assembly. The counter is not reset when a mod is reloaded.

## Registration events

<xref:MQDFramework.Modding.ModManager> raises two events so other code can react when a mod joins or leaves the registry. Both have the type `EventHandler<ModEntry>`: the sender is the `ModManager` and the argument is the <xref:MQDFramework.Modding.ModEntry> concerned.

| Call | Events raised |
| --- | --- |
| `RegisterMod` with a new name | `ModRegistered` |
| `RegisterMod` with a name that is already registered | None (the existing `ModuleManager` is returned and a warning is logged). |
| `RegisterOrReplace` returning `Registered` | `ModRegistered` |
| `RegisterOrReplace` returning `Replaced` | `ModUnregistered` for the old entry, then `ModRegistered` for the new one. |
| `RegisterOrReplace` returning `NameTaken` | None. |
| `UnregisterMod` for a registered mod | `ModUnregistered` |
| `Clear()` | None. `Clear` drops the entries without unloading them. |

- The events are raised after the registry and the mod's modules are updated, so a handler may call back into the manager. For a `Replaced` registration the new entry is already registered under the same name when `ModUnregistered` fires, so `TryGetModuleManager(name, out m)` returns the new entry there.
- The events are raised on the thread that called the `ModManager` method, which is the Unity main thread; the manager is not thread-safe.
- Each handler is invoked on its own. A handler that throws is logged at Error level as `<event name> handler failed for mod '<name>': <exception>`; the other handlers still run and the registration is not affected.
- The manager never removes handlers. A handler added by a mod must be removed when that mod's assembly unloads; see [Make a mod reload-safe](../how-to/make-a-mod-reload-safe.md).

Subscribe in `Awake` and unsubscribe in `OnBeforeCleanup`:

```csharp
public class MyModPlugin : ReloadableMod
{
    private void Awake()
    {
        RegisterMod("My Mod", "Example mod.", DrawUI);
        if (FrameworkPlugin.Mods != null)
        {
            FrameworkPlugin.Mods.ModRegistered += OnModRegistered;
            FrameworkPlugin.Mods.ModUnregistered += OnModUnregistered;
        }
    }

    protected override void OnBeforeCleanup()
    {
        // A handler left behind by this build would keep firing after a reload.
        if (FrameworkPlugin.Mods != null)
        {
            FrameworkPlugin.Mods.ModRegistered -= OnModRegistered;
            FrameworkPlugin.Mods.ModUnregistered -= OnModUnregistered;
        }
    }

    private void OnModRegistered(object sender, ModEntry entry)
    {
        Logger.LogInfo($"Mod registered: {entry.ModName}");
    }

    private void OnModUnregistered(object sender, ModEntry entry)
    {
        Logger.LogInfo($"Mod unregistered: {entry.ModName}");
    }
}
```
