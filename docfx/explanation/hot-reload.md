---
title: Hot reload
---

# Hot reload

Hot reload means rebuilding a mod and seeing the change in the running game without restarting it. The framework does not implement the reloading itself. The BepInEx.Debug plugin ScriptEngine watches for a changed DLL, destroys the old plugin instance and loads the new build. What the framework contributes is <xref:MQDFramework.Reload.ReloadableMod>, a base class that makes the destroy half clean, so that the new build starts from a world the old one has fully left. Setting it up is covered in the how-to guide [Set up hot reload](../how-to/set-up-hot-reload.md). How ScriptEngine and the two reload orders described below behave in a real game are unverified; see [Status and known issues](../reference/status-and-known-issues.md).

## Why a base class is needed

Unloading a plugin assembly does not undo what the plugin did. Patches stay applied, registrations stay in the framework's registries, objects stay in the scene, and the old code, now orphaned, may still be called by anything that holds a reference to it. Left alone, each reload would stack another set of patches on top of the last, add another overlay section with the same name and leave another set of orphaned objects behind.

The framework could have asked every mod author to write this cleanup, but the cleanup is the same for every mod and easy to get subtly wrong, so it is written once. The base class tracks what a mod creates through it and reverses exactly that when the plugin is destroyed. The framework assembly itself is never reloaded, which is what lets it keep the registries and a counter that outlive any single build of a mod.

## What cleanup does and in what order

When ScriptEngine destroys a mod, cleanup runs once. It starts with a hook that the mod can override, so code that holds resources of its own can release them while everything else is still in place. It then unloads the mod's modules, removes the Harmony patches that the mod applied directly, destroys the objects it created through the base class, removes the mod from the mod manager and finally removes its overlay entry. The sequence moves from the most specific, what the mod's own code holds, toward the framework bookkeeping, so the registrations that other code looks up are removed last. Modules go first among the framework-managed things because they are the part that knows how to undo its own patches.

Each step runs on its own. A failure in one is logged and does not skip the rest, for the same reason that unloading all modules does not stop at the first failure (see [Mods and modules](mods-and-modules.md)): a partly cleaned-up old build is worse than one cleaned up as far as possible, and the next steps rarely depend on the earlier ones succeeding.

Cleanup is triggered in two ways. The base class's own destroy callback runs it, and so does a small hidden component that the base class adds to the plugin's game object the first time the mod uses one of its helpers. The second path exists because a mod class that declares its own `OnDestroy` hides the base class's, and silently losing cleanup would be a hard bug to notice. The hook for extra cleanup remains the better place for mod code to put its own releases.

## Registrations belong to an instance

An instance removes only the registrations it made. When it comes time to clean up, the mod and overlay entries are removed only if they are still the ones this instance registered. This matters in two situations. A name clash with an unrelated mod, one with a different plugin GUID, must never cause one mod's cleanup to delete another mod's entries, so a name held by a different GUID is refused: nothing is registered, and the author can try again with another name. And, as the next section shows, an entry may legitimately have been taken over by a newer build of the same plugin before the old build's cleanup runs.

## Reload order

ScriptEngine may destroy the old plugin instance before it adds the new one, or it may add the new one first and let the old one's deferred destroy run later. The framework cannot choose between them, so it handles both.

When the old instance is destroyed first, the story is the simple one. Its cleanup unloads its modules, removes its patches and removes its mod and overlay entries, and the new instance then registers into an empty slot. The overlay section starts collapsed again, because it is a new entry.

When the new instance is added first, the old one is still registered under the same name when the new one asks to register. The framework recognises that the name is held by the same plugin GUID, which can only mean an earlier build of the same plugin, and lets the new build take over. The old build's loaded modules are unloaded at that moment, once. The mod entry is replaced by a fresh one, and the overlay entry is updated in place with the new draw callback, which preserves the section's expanded and enabled state, so the section the user had open stays open across the rebuild. This is the reason overlay registration updates in place instead of rejecting duplicates, as described in [Error handling](error-handling.md).

When the old instance's deferred cleanup eventually runs, it finds that the entries are no longer the ones it registered and leaves them alone. Its modules are already unloaded, so what remains for it to do is remove the patches of its own Harmony instance and destroy its own owned objects. Because every registration records who made it, the late cleanup of an old build cannot damage the state of a new one.

## Why per-build Harmony ids make this safe

Harmony tracks patches by instance id, and `UnpatchSelf` removes every patch carrying that id. If the old and new builds of a mod used the same id, the late cleanup of the old build in the second reload order would remove patches that the new build had just applied. That is the dangerous case, and the framework removes it by making ids unique per build rather than by trying to sequence the cleanup.

Each plugin instance, called a generation, takes a number from a counter held in the framework assembly. Because that assembly is never reloaded, the counter keeps increasing across rebuilds of any mod. The Harmony instance the base class exposes and the patch context of each module have ids that combine the plugin's GUID with the generation number, and the module's id also includes the module name. Two generations therefore never share an id, and a late `UnpatchSelf` from an old generation, whether called directly or through a Harmony module's default removal behaviour, affects only that generation's patches.

## What is not cleaned up

The base class only knows what was created through it, and that bounds what it can undo. Static fields and singletons are untouched, and any static reference in the framework or the game that points at a mod's objects keeps them alive. Subscriptions to game or third-party events are not removed, so the old build's handler keeps being called until someone unsubscribes it. Game objects created without the base class's helper, coroutines, threads and timers are outside its view, as are patches made through a Harmony instance the mod created for itself rather than the one the base class provides, and anything the mod stored in the game's own data structures.

This is a limit of what can be known, not an oversight. The framework has no way to enumerate what arbitrary mod code subscribed to or stored, and an attempt to guess would risk removing things that belong to the game. The responsibility is split accordingly: the framework cleans up what it handed out, and the mod author cleans up what the mod reached into. The practical list is in [Make a mod reload-safe](../how-to/make-a-mod-reload-safe.md).
