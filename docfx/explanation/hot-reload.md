---
title: Hot reload
---

# Hot reload

Hot reload means rebuilding a mod and seeing the change in the running game without restarting it. The framework does not do the reloading itself. The BepInEx.Debug plugin ScriptEngine watches for a changed DLL, destroys the old plugin instance and loads the new build. What the framework adds is <xref:MQDFramework.Reload.ReloadableMod>, a base class that cleans up what the mod created when the plugin is destroyed. Setting it up is covered in [Set up hot reload](../how-to/set-up-hot-reload.md), and the members, cleanup steps, log messages and Harmony ids are in the ReloadableMod section of [Modules and mods](../reference/modules-and-mods.md). ScriptEngine 11.2 was observed in one game destroying the old plugin before adding the new one; the other order described below was not observed. See [Status and known issues](../reference/status-and-known-issues.md).

## What the base class takes responsibility for

A mod that derives from `ReloadableMod` registers with the framework through the base class and creates its modules, Harmony patches and game objects through it. Because the base class tracks what it handed out, it can reverse exactly that when the plugin is destroyed: it unloads the modules, removes the Harmony patches made through its Harmony instance, destroys the game objects created through it, and removes the mod's registrations. The framework assembly is not reloaded, and the design spec keeps it in the plugins folder as a dependency of reloadable mods. Its registries therefore outlive any single build of a mod, as does a counter the base class keeps for Harmony ids.

Cleanup begins with a virtual hook that the mod can override to release resources it holds itself, and ends with the removal of the overlay entry. The order is in the reference. Each step runs on its own, and a failure in one is logged and does not skip the later steps. This is the same approach the managers take when unloading all modules (see [Mods and modules](mods-and-modules.md)).

Cleanup runs from two places: the base class's own `OnDestroy`, and a small hidden component that the base class adds to the plugin's game object the first time the mod uses one of its helpers. A mod class that declares its own `OnDestroy` hides the base class's, because Unity calls only the most derived method. The second path means cleanup still runs in that case, at most once. The hook for extra cleanup remains the intended place for a mod's own releases.

## Registrations belong to an instance

An instance removes only the registrations it made. The mod and overlay entries are removed only if they are still the ones this instance registered, so a name clash with another mod never removes that mod's entries. A name held by a mod with a different GUID is not taken over: nothing is registered, and `RegisterMod` can be called again with another name. A name held by an earlier build of the same plugin is a different case, and it is the second reload order below.

## Reload order

ScriptEngine may destroy the old plugin instance before it adds the new one, or add the new one first and let the old one's deferred destroy run later. `ReloadableMod` handles both.

When the old instance is destroyed first, its cleanup unloads its modules, removes its patches and removes its mod and overlay entries, and the new instance then registers into an empty slot. The overlay section is a new entry, so it has no state carried over.

When the new instance is added first, the old one is still registered under the same name when the new one registers. The name is held by the same plugin GUID, which means an earlier build of the same plugin, so the new build takes the registration over. The old build's loaded modules are unloaded at that point, once. The mod entry is replaced by a fresh one, and the overlay entry is updated in place with the new draw callback, keeping the section's expanded and enabled state. This is the reason the overlay registry updates an existing entry in place; see [Error handling](error-handling.md).

When the old instance's deferred cleanup runs later, it finds that the entries are no longer the ones it registered and leaves them alone. Its modules are already unloaded, so it only removes the patches of its own Harmony instance and destroys its own owned objects.

## Why per-build Harmony ids make this safe

Harmony tracks patches by instance id, and `UnpatchSelf` removes every patch carrying that id. If an old and a new build of a mod used the same id, the old build's late cleanup in the second reload order could remove patches that the new build had applied. The framework avoids that by making ids unique per build instead of by controlling when cleanup runs.

Each plugin instance, called a generation, takes a number from a counter in the framework assembly, and that counter keeps increasing across rebuilds because the assembly is never reloaded. The id of the Harmony instance the base class exposes, and the id of each module's patch context, combine the plugin GUID with the generation number. Two generations therefore never share an id, and a late `UnpatchSelf` from an old generation, whether called directly or through the default removal behaviour of a Harmony module, affects only that generation's patches. The id formats are in [Modules and mods](../reference/modules-and-mods.md).

## What is not cleaned up

The base class only knows what was created through it. Static fields and singletons are untouched, and any static reference in the framework or the game that points at a mod's objects keeps them alive. Subscriptions to game or third-party events are not removed, so the old build's handler keeps being called until it is unsubscribed. Game objects created without `CreateOwnedObject`, coroutines, threads and timers are outside its view, as are patches made through a Harmony instance the mod created itself instead of the one the base class provides, and anything the mod stored in the game's own data structures. The practical list is in [Make a mod reload-safe](../how-to/make-a-mod-reload-safe.md).
