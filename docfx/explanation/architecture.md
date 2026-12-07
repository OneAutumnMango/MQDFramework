---
title: Architecture
---

# Architecture

The solution is split into layers with a one-way dependency direction. Each layer knows about the one beneath it and nothing about the one above.

```
MQDFramework.Game  ──►  MQDFramework  ──►  MQDFramework.Core
(game layer)           (BepInEx plugin)    (netstandard2.0, no engine)
```

## The three projects

| Project | Target | Contains |
| --- | --- | --- |
| `MQDFramework.Core` | `netstandard2.0` | Pure logic: logging (<xref:MQDFramework.Logging.ILog>, <xref:MQDFramework.Logging.LogRingBuffer>), modding (<xref:MQDFramework.Modding.ModManager>, <xref:MQDFramework.Modding.ModuleManager>, <xref:MQDFramework.Modding.IModule>), UI registry (<xref:MQDFramework.UI.ModUIRegistry>), settings (<xref:MQDFramework.Config.FrameworkSettings>), diagnostics (<xref:MQDFramework.Diagnostics.ReflectionDumper>, <xref:MQDFramework.Diagnostics.SceneNodeFormatter>, <xref:MQDFramework.Diagnostics.PatchReport>). |
| `MQDFramework` | `net472` | The BepInEx plugin <xref:MQDFramework.FrameworkPlugin>, the IMGUI overlay and components, config binding, <xref:MQDFramework.Reload.ReloadableMod>, <xref:MQDFramework.Patching.SafePatch>, <xref:MQDFramework.HarmonyModule>, <xref:MQDFramework.Helpers.ObjectFinder> and <xref:MQDFramework.Helpers.SceneDumper>. |
| `MQDFramework.Game` | `net472` | Placeholder for game-specific code. <xref:MQDFramework.Game.IGameBridge> and <xref:MQDFramework.Game.GameBridge> have no members yet; they are designed only after decompiling a real build of a target game. |

Mods are separate plugin projects that depend on `MQDFramework` and therefore on Core. They sit beside the layers rather than inside them: a mod is a consumer of the framework, and the game layer is where code that talks to one specific game would live. The directories behind these projects are listed in [Repository layout](../reference/repository-layout.md).

The game layer is empty on purpose. Its two types exist so that the dependency direction and the project exist from the start, but their members are left out until a real build has been decompiled, because an interface invented before that point would encode guesses about a game nobody has looked inside yet.

## Why Core is Unity-free

`MQDFramework.Core` references no Unity, BepInEx or Harmony assemblies. That has two practical effects.

Everything in it can be unit-tested with a plain `dotnet test` run, without a game, because the test project references Core only. This is the main reason the module lifecycle, the registries, the settings schema, the log buffer and the formatters were placed there: they are the parts with real logic and real edge cases, and they are exactly the parts that are cheap to test once the engine is out of the picture. The engine-facing code is mostly glue, and it is checked in a running game instead.

The second effect is a constraint. Core cannot call the engine directly, so wherever it needs something from the outside world it defines an interface and lets the plugin implement it. Logging is the clearest case: Core code writes to <xref:MQDFramework.Logging.ILog>, and the plugin supplies <xref:MQDFramework.BepInExLogAdapter>, which forwards to BepInEx. Patching is the other: modules receive a <xref:MQDFramework.Modding.IPatchContext> from an <xref:MQDFramework.Modding.IPatchContextFactory>, and in the plugin <xref:MQDFramework.HarmonyPatchContextFactory> creates the Harmony instances behind them. Core therefore never learns that Harmony exists, and tests can supply fakes for both interfaces.

Code that needs `UnityEngine` or `HarmonyLib` lives in the plugin project, and engine-neutral data crosses the boundary through Core types. The scene dump shows the pattern: game-side code walks the live scene and fills in <xref:MQDFramework.Diagnostics.SceneNode> objects, and Core formats them as text or JSON. The part that is hard to test, reading the engine, stays small, and the part with formatting rules, limits and truncation is testable in isolation.

The cost of the arrangement is some indirection. A module cannot simply grab a Harmony instance, and a Core type cannot log through a BepInEx logger without an adapter. The framework accepts that cost because the alternative, a library that cannot be tested without a running game, would leave its core behaviour unchecked.

## Data flow

The runtime picture follows from those layers. BepInEx loads <xref:MQDFramework.FrameworkPlugin>, whose `Awake` binds the configuration, starts capturing log output into a ring buffer, creates the mod manager and the overlay registry, and creates the overlay object, kept alive across scene loads, before logging that the framework has loaded. All of this happens inside the plugin layer, so that Core receives ready-made collaborators rather than constructing engine objects itself.

Mods are separate plugins that declare a dependency on the framework's GUID, which makes BepInEx load the framework first. Each mod registers its modules with the mod manager and its overlay section with the overlay registry. <xref:MQDFramework.Reload.ReloadableMod> does both in one call, which is part of why it is the recommended base class.

When the user toggles the overlay, it draws every registered entry. Loading or unloading a module goes through the module manager, and a Harmony-based module applies or removes its patches in response, usually through <xref:MQDFramework.Patching.SafePatch> so that failures are reported instead of thrown. Results end up in the log panel, which makes the log the single place where the outcome of any action is visible.

With BepInEx ScriptEngine in use, rebuilding a mod's DLL destroys the old plugin instance, lets `ReloadableMod` clean up everything it created, and loads the new build, which registers again. [Hot reload](hot-reload.md) explains why that sequence is safe, and [Mods and modules](mods-and-modules.md) explains the lifecycle that the registrations feed into. Terms used on this page are defined in the [Glossary](../reference/glossary.md).
