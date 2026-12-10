---
title: Make a mod reload-safe
---

# Make a mod reload-safe

Change a mod so that a hot reload leaves nothing of the old build behind.

## Prerequisites

- Hot reload set up (see [Set up hot reload](set-up-hot-reload.md)).
- A mod that derives from <xref:MQDFramework.Reload.ReloadableMod>. The members and cleanup steps are in [Modules and mods](../reference/modules-and-mods.md); for why some things are not cleaned up, see [Hot reload](../explanation/hot-reload.md).

## Steps

1. Register the mod with `RegisterMod` from `Awake`.
2. Create game objects with `CreateOwnedObject` instead of creating them directly.
3. Apply patches through modules loaded via `Modules` (see [Write a module](write-a-module.md)) or through the `Harmony` property. Do not create a `new Harmony(...)` instance; if you must, unpatch it yourself in `OnBeforeCleanup`.
4. Override `OnBeforeCleanup` and unsubscribe every event you subscribed to, such as `SomeGame.OnSomething += Handler`.
5. In `OnBeforeCleanup`, also stop what the base class does not know about: coroutines, threads, timers and game objects not created with `CreateOwnedObject`.
6. Keep per-mod state in instance fields. If you use statics or singletons, reset them in `OnBeforeCleanup`.
7. Do not store references to the old build's objects in framework structures, game structures or static fields.
8. Keep the plugin GUID and the mod name the same between builds.
9. Put one-time initialization in `Awake`, because `Awake` runs again for every reload.
10. Prefer `OnBeforeCleanup` over declaring your own `OnDestroy`.

Cleanup also unloads the asset bundles you loaded through `Bundles` and removes the content ids you registered with `RegisterContent`; see [Load asset bundles](load-asset-bundles.md) and [Use the content registry](use-the-content-registry.md). Because bundles are unloaded with `Unload(true)`, do not keep references to assets loaded from them across a reload.

## Unsubscribe from ModManager events

If you subscribe to `ModManager.ModRegistered` or `ModManager.ModUnregistered` (see [Registration events](../reference/modules-and-mods.md#registration-events)), unsubscribe in `OnBeforeCleanup`, like any other event in step 4. The manager lives as long as the framework and does not remove handlers. A handler left by an old build stays subscribed, keeps firing after the reload and keeps the old build's objects alive.

## Next steps

- Check a reload in the game: [Set up hot reload](set-up-hot-reload.md).
- Read why some things cannot be cleaned up for you: [Hot reload](../explanation/hot-reload.md).
