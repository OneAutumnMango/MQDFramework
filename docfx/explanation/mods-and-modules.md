---
title: Mods and modules
---

# Mods and modules

The framework organises a mod at two levels. A mod is a BepInEx plugin, identified by a name and a GUID, registered with the global <xref:MQDFramework.Modding.ModManager>. Inside it, behaviour is grouped into modules, each implementing <xref:MQDFramework.Modding.IModule>, and each mod owns a <xref:MQDFramework.Modding.ModuleManager> that holds its modules. This page describes how the two levels fit together and what follows from the lifecycle design. The exact types, methods and outcomes are in [Modules and mods](../reference/modules-and-mods.md), and the terms are defined in the [Glossary](../reference/glossary.md).

## Two levels

A module is a unit of mod functionality with an explicit load and unload lifecycle. The usual use is a group of Harmony patches that can be switched on and off at runtime, so a single mod can hold several independently loadable groups. Module names are unique within their mod, not globally: each mod has its own `ModuleManager`, and the global registry holds mods. Unregistering a mod unloads that mod's modules and no others.

The overlay has no module toggle; the design spec records this among its deviations. Mod code, or any other caller that holds the mod's `ModuleManager`, loads and unloads modules.

## Modules and the Unity-free Core

Modules and managers live in Core, which knows nothing about Harmony ([Architecture](architecture.md) describes the split). The design spec resolves the tension by passing each module an opaque patch context on `Load` and `Unload`, supplied by the layer above. A module written against only the interface can be driven by a test with a fake context and no game. In the plugin, <xref:MQDFramework.HarmonyModule> unwraps the real Harmony instance behind the context and hands it to the module's patch code.

Each module has its own patch context, and in the plugin each context carries its own Harmony instance. Removing everything that instance patched therefore removes exactly one module's patches. That is why the default removal behaviour of a Harmony module, unpatching everything its instance patched, only affects that module. The context is created the first time the module loads and reused when the same module is unloaded and loaded again.

## The guarded lifecycle

<xref:MQDFramework.Modding.BaseModule> guards `Load` and `Unload`, so loading a loaded module or unloading an unloaded one logs a warning and does nothing. A load that throws leaves `IsLoaded` false. An unload that throws still leaves the module unloaded, because the module is marked unloaded before its unload code runs. In both cases the exception is logged and rethrown to the caller. The design spec carries these behaviours over from the earlier framework the project derives from, including that an unload is attempted even if a patch is already gone.

What a failed load leaves behind depends on the module type. A plain `BaseModule` cannot know what its own `OnLoad` did before it threw, so work done before the failure stays in place; if such a module applies several patches, a failure partway can leave some of them applied. A `HarmonyModule` handles this case itself: when applying its patches throws, it removes what was applied and rethrows, so the module stays unloaded with nothing left behind. <xref:MQDFramework.Patching.SafePatch> is a separate tool for per-class isolation and rollback of Harmony patches, and a module can call it from its patch-applying code. [Error handling](error-handling.md) describes it.

## Where exceptions propagate

The managers split their operations along one line. Loading or unloading a single module by name lets that module's exception propagate to the caller. Operations that act on many modules, unloading all of them or unregistering a mod, log each failure and continue, and nothing is thrown. The effect is that a teardown path, such as the one a hot reload runs, is not stopped by one failing module; [Hot reload](hot-reload.md) describes that path. Code that loads modules during start-up decides for itself whether one failed module should stop the rest; [Write a module](../how-to/write-a-module.md) shows the pattern.

## Duplicate names

Duplicates are handled differently by different registries, and the differences are visible in the reference. `ModManager.RegisterMod` logs a warning and returns the existing manager. `ModuleManager.RegisterModule` rejects the second module with a warning and keeps the first. `ModManager.RegisterOrReplace` exists for hot reload: it replaces an entry of the same name only if the GUID matches, and reports a name held by a different GUID as taken. [Hot reload](hot-reload.md) explains how it is used.

The load and unload lifecycle was run in one game in checks M6 and M7. In those runs the old build was always destroyed first; the takeover path, in which a new build is added before the old one is destroyed, was not observed in a game. See [Status and known issues](../reference/status-and-known-issues.md).
