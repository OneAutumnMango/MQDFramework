---
title: Hot reload
---

# Hot reload

Hot reload lets you rebuild a mod and see the change in the running game without restarting it. It uses the BepInEx.Debug plugin **ScriptEngine** to load and unload the mod assembly, and <xref:MQDFramework.Reload.ReloadableMod> to make unloading clean.

> [!WARNING]
> The ScriptEngine setup below is documented but has not been exercised in a game yet: ScriptEngine is not installed in the test bed, and the hot-reload checks (M6 and M7 in `docs/manual-test.md`) are NOT RUN. See [Reload order](#reload-order).

## Setting up ScriptEngine

1. Download `ScriptEngine.dll` from the BepInEx.Debug releases and put it in `BepInEx/plugins`.
2. Put your mod DLL in `BepInEx/scripts`, **not** in `plugins`. ScriptEngine loads DLLs from `scripts`; a DLL in `plugins` is loaded once by BepInEx itself and is never reloaded.
3. Launch the game once so ScriptEngine writes its config file (under `BepInEx/config/`; the file name has not been confirmed on a real install), then exit and edit it:
   - `LoadOnStart = true` in `[General]` (default `false`; otherwise scripts are first loaded on the first reload).
   - `EnableFileSystemWatcher = true` in `[AutoReload]` (default `false`). With the default delay of about 3 seconds, a rebuilt DLL is applied shortly after the file changes.
4. ScriptEngine's own `ReloadKey` defaults to `F6`, the same as the framework's overlay toggle. Change one of them (for example set `ReloadKey` to `F7`, or `ToggleKey` in the framework config).
5. `MQDFramework.dll` and `MQDFramework.Core.dll` stay in `plugins` and are never reloaded. Only your mod's DLL is.

For the sample mod, set `ScriptsDeployDir` in `Directory.Build.props.user` to the `BepInEx/scripts` folder; each build of `samples/SampleMod` then copies only `SampleMod.dll` there.

## What ReloadableMod does

A mod derives from `ReloadableMod` instead of `BaseUnityPlugin` and uses its helpers: `RegisterMod`, `Modules`, `Harmony` and `CreateOwnedObject`. When ScriptEngine destroys the plugin, cleanup runs once, in this order:

1. `OnBeforeCleanup()` (virtual; override it to release things your mod holds itself).
2. All loaded modules are unloaded (<xref:MQDFramework.Modding.ModuleManager> `UnloadAll`).
3. The mod's Harmony patches are removed (`UnpatchSelf` on the instance from the `Harmony` property).
4. Objects created with `CreateOwnedObject` are destroyed.
5. The mod is unregistered from the framework's <xref:MQDFramework.Modding.ModManager>.
6. The overlay entry is removed.

Each step runs on its own, so a failure in one is logged ("Cleanup step '...' failed") and does not skip the rest.

Details that matter:

- **Cleanup trigger.** It runs from `ReloadableMod`'s own `OnDestroy` and also from a small hidden component added to the plugin's game object the first time you use `RegisterMod`, `Modules`, `Harmony` or `CreateOwnedObject`. So a derived class that declares its own `OnDestroy` does not accidentally disable cleanup. Prefer overriding `OnBeforeCleanup` anyway.
- **Registrations belong to the instance.** The mod and overlay entries are removed only if they are still the ones this instance registered, so a name clash with another mod never removes that mod's entries.
- **Registration problems.** A name already used by another mod (a different plugin GUID) logs `mod name already registered by another mod: <name>` and registers nothing; `RegisterMod` can then be called again with another name. A name still held by an older build of the same plugin is taken over instead (see [Reload order](#reload-order)).
- **Harmony ids.** Every plugin instance (generation) gets its own number from a counter in the framework assembly, which is never reloaded. The `Harmony` property's instance uses the id `<GUID>.<generation>`, and each module's patch context uses `<GUID>#<generation>.<module name>`. Two generations therefore never share a Harmony id, and a late `UnpatchSelf` of an old generation (directly, or through a `HarmonyModule`'s default `RemovePatches`) cannot remove a newer generation's patches.

## What is not cleaned up

`ReloadableMod` only knows what was created through it. These are yours to clean up, in `OnBeforeCleanup` or `OnDestroy`:

- **Static fields and singletons.** `ReloadableMod` does not reset or release them, and any static reference in the framework or the game that points at your objects keeps those objects alive.
- **Event subscriptions** to game or third-party events (`SomeGame.OnSomething += Handler`). Unsubscribe, or the old build's handler keeps being called.
- **Game objects you created without `CreateOwnedObject`**, coroutines, threads and timers.
- **Patches made with your own Harmony instance**, not the one from the `Harmony` property or a <xref:MQDFramework.HarmonyModule>.
- Anything stored in the game's own data structures.

## Reload-safe checklist

- Derive from `ReloadableMod`; call `RegisterMod` from `Awake`.
- Create game objects with `CreateOwnedObject`.
- Apply patches through `HarmonyModule`s loaded via `Modules`, or through the `Harmony` property, never through a `new Harmony(...)` you forget to unpatch.
- Unsubscribe every event you subscribed to, in `OnBeforeCleanup`.
- Keep per-mod state in instance fields. If you must use statics, reset them on cleanup.
- Do not cache references to the old build's objects in framework or game structures.
- Keep the plugin GUID and the mod name stable between builds.
- Expect `Awake` to run again for every reload, and do one-time initialization there.

## Reload order

ScriptEngine may destroy the old plugin instance before it adds the new one, or add the new one first and let the old one's deferred `OnDestroy` run later. `ReloadableMod` handles both orders:

- **Old destroyed first.** The old instance's cleanup unloads its modules, removes its patches and removes its mod and overlay entries. The new instance then registers as usual. The overlay section starts collapsed again.
- **New added first.** The new `RegisterMod` finds the name still registered with the same plugin GUID and takes it over: the old instance's loaded modules are unloaded (once, here), its mod entry is replaced by a fresh one and its overlay entry is updated in place with the new draw callback, keeping the section's expanded and enabled state. The log shows `'<name>' took over the registration of an earlier build of this plugin; its modules were unloaded.` When the old instance's cleanup runs later, the entries are no longer the ones it registered, so it leaves them alone; its modules are already unloaded, and it only removes the patches of its own `Harmony` instance and its own owned objects.

A name held by a mod with a different GUID is never taken over. Both orders are derived from the code and have not been observed in a game: checks M6 and M7 in `docs/manual-test.md` are NOT RUN. If you see `mod name already registered by another mod` after a reload, see [Troubleshooting](troubleshooting.md#hot-reload-shows-duplicates-or-an-already-registered-error).
