---
title: Use the content registry
---

# Use the content registry

Claim ids for the content your mod adds, so two mods cannot use the same id, and so a reload removes exactly what the old build registered.

The registry holds ids and their owners, not objects: it does not store prefabs, items or any game data. It is in Core (<xref:MQDFramework.Content.ContentRegistry>), and the plugin exposes the shared instance as `FrameworkPlugin.Content` (<xref:MQDFramework.FrameworkPlugin.Content>). The content wiring in `ReloadableMod` has been compile-verified and reviewed but not run in a game; manual check M13 is `NOT RUN` (see [Status and known issues](../reference/status-and-known-issues.md)).

## Prerequisites

- A mod that derives from <xref:MQDFramework.Reload.ReloadableMod> (see [Add a section and widgets to the overlay](add-an-overlay-section.md)). To use the registry without that base class, see [Use the registry outside ReloadableMod](#use-the-registry-outside-reloadablemod).
- The framework as a dependency of your plugin (`[BepInDependency("com.mqdframework.core")]`), so `FrameworkPlugin.Content` exists when your `Awake` runs.

## Choose ids

An id is an opaque, case-sensitive string. Use the convention `kind:name`, for example `weapon:sword` or `sample:thing`. Add a prefix of your own to the name if another mod could plausibly choose the same one, such as `weapon:mymod-sword`.

## Register content from a ReloadableMod

1. Call `RegisterContent` (<xref:MQDFramework.Reload.ReloadableMod.RegisterContent(System.String)>) from `Awake` for each id:

   ```csharp
   private void Awake()
   {
       if (!RegisterContent("weapon:mymod-sword"))
       {
           Logger.LogWarning("The sword id is taken; skipping the sword.");
           return;
       }

       // Create the sword here.
   }
   ```

   Register from `Awake` and not from a callback. The registry cannot tell which build is newer, so an older build that registers after a newer build has taken the id over would take the entry back.

2. Use the result. `true` means this build now owns the id (it was free, or this build had already registered it, or this build took it over from an earlier build of the same mod). `false` means another mod owns it, the id was empty, or the framework registry is unavailable; the reason is logged and the method never throws.

Check: the log has no `content id already registered by another mod` line, and `FrameworkPlugin.Content.TryGetOwner("weapon:mymod-sword", out var owner)` returns `true` with your plugin's GUID.

## Read the registry

Read from the main thread only; the registry is not thread-safe.

1. Check for `null` first: `FrameworkPlugin.Content` is `null` when the framework failed to initialize.
2. Ask who owns an id:

   ```csharp
   var registry = FrameworkPlugin.Content;
   if (registry != null && registry.TryGetOwner("weapon:sword", out var owner))
   {
       Logger.LogInfo($"weapon:sword belongs to {owner}");
   }
   ```

3. List what one mod holds with `GetContent(ownerGuid)`. It returns a new list sorted by ordinal comparison, and an empty list for an unknown owner.

## What a duplicate registration means

| Result | When | What `RegisterContent` does |
| --- | --- | --- |
| `Registered` | The id was free. | Returns `true`. |
| `AlreadyRegistered` | The same build registered the id again. | Returns `true`; nothing changes. Registering twice is fine. |
| `Replaced` | An earlier build of the same mod (same GUID, different generation) held the id. | Returns `true` and logs `took over content '<id>' of an earlier build of this plugin.` The old build's cleanup leaves the entry alone. |
| `OwnedByOther` | A different mod holds the id. | Returns `false` and logs `content id already registered by another mod: <id> (owner: <guid>)`. Nothing changes. |

The four results are the values of <xref:MQDFramework.Content.ContentRegistration>, which `ContentRegistry.Register` returns.

## What cleanup does

When the plugin is destroyed, `ReloadableMod` removes the content ids registered by this build, after the owned objects have been passed to `Destroy` and the bundles unloaded (see [Modules and mods](../reference/modules-and-mods.md#cleanup)). Only this build's entries are removed: an entry that a newer build took over stays.

## Use the registry outside ReloadableMod

A mod that does not derive from `ReloadableMod` calls the registry itself:

1. Call `FrameworkPlugin.Content.Register(contentId, ownerGuid, generation)` with your plugin GUID. Pass a `generation` that differs between builds of the same plugin if you reload it; the default `0` is fine for a mod that is never reloaded. It returns a `ContentRegistration`.
2. When your plugin is destroyed, call `RemoveOwner(ownerGuid)` to remove all of its ids, or `RemoveGeneration(ownerGuid, generation)` to remove only one build's entries and leave those a newer build took over. `Unregister(contentId, ownerGuid, generation)` removes one id when both the owner and the generation match.

## Troubleshooting

- **`content id already registered by another mod: <id> (owner: <guid>)`.** Another mod uses the id. Choose a different id; the message names the owner.
- **`RegisterContent` returns `false` and the log says there is no content registry.** The framework did not initialize; see [Troubleshoot problems](troubleshoot.md).
- **After a reload the id has no owner.** Your mod registered from a place that did not run in the new build. Register from `Awake`.

## Next steps

- Load the assets that belong to your content ids: [Load asset bundles](load-asset-bundles.md).
- Make the rest of the mod reload-safe: [Make a mod reload-safe](make-a-mod-reload-safe.md).
