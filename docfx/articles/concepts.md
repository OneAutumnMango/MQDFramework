---
title: Concepts
---

# Concepts

## The three projects

The solution is split into layers with a one-way dependency direction.

```
MQDFramework.Game  ──►  MQDFramework  ──►  MQDFramework.Core
(game layer)           (BepInEx plugin)    (netstandard2.0, no engine)
```

| Project | Target | Contains |
| --- | --- | --- |
| `MQDFramework.Core` | `netstandard2.0` | Pure logic: logging (<xref:MQDFramework.Logging.ILog>, <xref:MQDFramework.Logging.LogRingBuffer>), modding (<xref:MQDFramework.Modding.ModManager>, <xref:MQDFramework.Modding.ModuleManager>, <xref:MQDFramework.Modding.IModule>), UI registry (<xref:MQDFramework.UI.ModUIRegistry>), settings (<xref:MQDFramework.Config.FrameworkSettings>), diagnostics (<xref:MQDFramework.Diagnostics.ReflectionDumper>, <xref:MQDFramework.Diagnostics.SceneNodeFormatter>, <xref:MQDFramework.Diagnostics.PatchReport>). |
| `MQDFramework` | `net472` | The BepInEx plugin <xref:MQDFramework.FrameworkPlugin>, the IMGUI overlay and components, config binding, <xref:MQDFramework.Reload.ReloadableMod>, <xref:MQDFramework.Patching.SafePatch>, <xref:MQDFramework.HarmonyModule>, <xref:MQDFramework.Helpers.ObjectFinder> and <xref:MQDFramework.Helpers.SceneDumper>. |
| `MQDFramework.Game` | `net472` | Placeholder for game-specific code. <xref:MQDFramework.Game.IGameBridge> and <xref:MQDFramework.Game.GameBridge> have no members yet; they are designed only after decompiling a real build of a target game. |

Mods are separate plugin projects that depend on `MQDFramework` (and therefore on Core).

## Why Core is Unity-free

`MQDFramework.Core` references no Unity, BepInEx or Harmony assemblies. That has two practical effects:

- Everything in it can be unit-tested with plain `dotnet test`, without a game. The test project references Core only.
- It cannot call the engine directly. Where Core needs the outside world it defines an interface and the plugin implements it: <xref:MQDFramework.Logging.ILog> (implemented by <xref:MQDFramework.BepInExLogAdapter>) and <xref:MQDFramework.Modding.IPatchContextFactory> (implemented by <xref:MQDFramework.HarmonyPatchContextFactory>, which creates Harmony instances).

Code that needs `UnityEngine` or `HarmonyLib` therefore lives in the plugin project, and engine-neutral data goes through Core types such as <xref:MQDFramework.Diagnostics.SceneNode>, which game-side code fills and Core formats.

## Data flow

1. BepInEx loads <xref:MQDFramework.FrameworkPlugin>. Its `Awake` binds the config, hooks log capture into a ring buffer, creates the `ModManager` and `ModUIRegistry`, creates the overlay game object (kept alive with `DontDestroyOnLoad`) and logs `MQDFramework <version> loaded`, with the version from its `[BepInPlugin]` attribute.
2. Mods are separate plugins that depend on the framework GUID. They register themselves with `ModManager.RegisterMod` (modules) and `ModUIRegistry.RegisterMod` (overlay section). <xref:MQDFramework.Reload.ReloadableMod> does both in one call.
3. The user presses the toggle key and the overlay draws each registered entry. Loading or unloading a module calls `ModuleManager.LoadModule` / `UnloadModule`; a Harmony-based module applies or removes its patches, typically through <xref:MQDFramework.Patching.SafePatch>. Results appear in the log panel.
4. With BepInEx ScriptEngine, rebuilding a mod DLL destroys the old plugin instance, `ReloadableMod` cleans up everything it created, and the new DLL loads and registers again. See [Hot reload](hot-reload.md).

## Error handling rules

- No exception escapes a Unity callback (`Awake`, `Update`, `OnGUI`, `OnDestroy`) from framework code; failures are logged with context.
- A throwing mod draw callback is replaced by a red error row, logged at most once per second per mod.
- Duplicate registration warns and returns the existing entry, with one exception: `ModUIRegistry.RegisterMod` updates the existing entry in place (keeping its expanded and enabled state) and throws for an empty name or a null draw callback. Framework code catches that; if you call it yourself, catch it too.
- The log buffer, scene dump and reflection dump are bounded (lines, depth, nodes, value length).

## Glossary

Mod
: A BepInEx plugin built on the framework. It has a unique name, a GUID, optionally an overlay section and any number of modules.

Module
: A unit of mod functionality with an explicit load and unload lifecycle (<xref:MQDFramework.Modding.IModule>). A module usually owns a set of Harmony patches that are applied on load and removed on unload.

Patch context
: A scoped handle (<xref:MQDFramework.Modding.IPatchContext>) through which a module applies and later reverts patches. In the plugin it wraps a Harmony instance whose id is `<mod GUID>.<module name>`.

Overlay entry
: A mod's section in the overlay window (<xref:MQDFramework.UI.ModUIEntry>): a name, description, priority and a draw callback.
