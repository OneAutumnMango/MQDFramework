---
title: Architecture
---

# Architecture

The solution is split into layers with a one-way dependency direction. Each layer knows about the one beneath it and nothing about the one above.

```
MQDFramework.Game  ──►  MQDFramework  ──►  MQDFramework.Core
(game layer)           (BepInEx plugin)    (netstandard2.0 + net472, no engine)
```

## The three projects

| Project | Target | Contains |
| --- | --- | --- |
| `MQDFramework.Core` | `netstandard2.0` and `net472` | Pure logic: logging (<xref:MQDFramework.Logging.ILog>, <xref:MQDFramework.Logging.LogRingBuffer>), modding (<xref:MQDFramework.Modding.ModManager>, <xref:MQDFramework.Modding.ModuleManager>, <xref:MQDFramework.Modding.IModule>), UI registry (<xref:MQDFramework.UI.ModUIRegistry>), settings (<xref:MQDFramework.Config.FrameworkSettings>), diagnostics (<xref:MQDFramework.Diagnostics.ReflectionDumper>, <xref:MQDFramework.Diagnostics.SceneNodeFormatter>, <xref:MQDFramework.Diagnostics.PatchReport>). |
| `MQDFramework` | `net472` | The BepInEx plugin <xref:MQDFramework.FrameworkPlugin>, the IMGUI overlay and components, config binding, <xref:MQDFramework.Reload.ReloadableMod>, <xref:MQDFramework.Patching.SafePatch>, <xref:MQDFramework.HarmonyModule>, <xref:MQDFramework.Helpers.ObjectFinder> and <xref:MQDFramework.Helpers.SceneDumper>. |
| `MQDFramework.Game` | `net472` | Placeholder for game-specific code. <xref:MQDFramework.Game.IGameBridge> and <xref:MQDFramework.Game.GameBridge> have no members yet; they are designed only after decompiling a real build of a target game. |

Mods are separate plugin projects that depend on `MQDFramework` and therefore on Core. The directories behind these projects are listed in [Repository layout](../reference/repository-layout.md).

The game layer is empty on purpose. Its members are left undesigned until a real build of the target game has been decompiled, in place of inventing an interface first.

## Why Core is Unity-free

`MQDFramework.Core` references no Unity, BepInEx or Harmony assemblies. That has two practical effects.

Everything in it can be unit-tested with a plain `dotnet test` run, without a game, because the test project references Core only. The module lifecycle, the managers, the registry data model, the settings schema, the log buffer and the formatters are in Core for that reason. The code that needs the engine is in the plugin project and is checked by hand in a running game.

The second effect is a constraint. Core cannot call the engine directly, so wherever it needs something from the outside world it defines an interface and lets the plugin implement it. Logging is the clearest case: Core code writes to <xref:MQDFramework.Logging.ILog>, and the plugin supplies <xref:MQDFramework.BepInExLogAdapter>, which forwards to BepInEx. Patching is the other: modules receive a <xref:MQDFramework.Modding.IPatchContext> from an <xref:MQDFramework.Modding.IPatchContextFactory>, and in the plugin <xref:MQDFramework.HarmonyPatchContextFactory> creates the Harmony instances behind them. Core therefore never learns that Harmony exists, and tests can supply fakes for both interfaces. The working rule that follows is to keep testable logic in Core, leave only engine glue in the plugin, and put anything that would otherwise need a game behind `ILog` or `IPatchContextFactory`.

Code that needs `UnityEngine` or `HarmonyLib` lives in the plugin project, and engine-neutral data crosses the boundary through Core types. The scene dump shows the pattern: game-side code walks the live scene and fills in <xref:MQDFramework.Diagnostics.SceneNode> objects, and Core formats them as text or JSON. The code that reads the engine stays in the plugin, and the formatting rules, limits and truncation are in Core, where they can be tested in isolation.

The cost of the arrangement is some indirection. A module does not receive a Harmony instance directly, and a Core type cannot log through a BepInEx logger without an adapter.

## Data flow

The runtime picture follows from those layers. BepInEx loads <xref:MQDFramework.FrameworkPlugin>, whose `Awake` binds the configuration, starts capturing log output into a ring buffer, creates the mod manager and the overlay registry, and creates the overlay object, kept alive across scene loads, before logging that the framework has loaded. All of this happens in the plugin layer.

Mods are separate plugins that declare a dependency on the framework's GUID, which makes BepInEx load the framework first. Each mod registers its modules with the mod manager and its overlay section with the overlay registry. <xref:MQDFramework.Reload.ReloadableMod> does both in one call.

When the user toggles the overlay, it draws every registered entry. Mod code loads and unloads modules through the module manager, and a Harmony-based module applies or removes its patches through its own Harmony instance in response. No framework code calls <xref:MQDFramework.Patching.SafePatch> on its own; a module may call it from its patch-applying code (a `HarmonyModule` through `ApplyPatchClasses`) to isolate failures per patch class. Log output from these operations, and from other BepInEx sources, is captured into the log panel.

With BepInEx ScriptEngine in use, rebuilding a mod's DLL destroys the old plugin instance, lets `ReloadableMod` clean up everything it created, and loads the new build, which registers again. [Hot reload](hot-reload.md) explains why that sequence is safe, and [Mods and modules](mods-and-modules.md) explains the lifecycle that the registrations feed into. Terms used on this page are defined in the [Glossary](../reference/glossary.md).
