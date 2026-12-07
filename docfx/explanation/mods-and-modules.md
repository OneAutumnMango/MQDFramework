---
title: Mods and modules
---

# Mods and modules

The framework organises a mod at two levels. A mod is a BepInEx plugin, identified by a name and a GUID, registered with the global <xref:MQDFramework.Modding.ModManager>. Inside it, behaviour is grouped into modules, each implementing <xref:MQDFramework.Modding.IModule>, and each mod owns a <xref:MQDFramework.Modding.ModuleManager> that holds its modules. This page explains why the split exists and why the lifecycle behaves the way it does. The exact types, methods and outcomes are in [Modules and mods](../reference/modules-and-mods.md), and the terms are defined in the [Glossary](../reference/glossary.md).

## Why two levels

A plugin is the unit BepInEx loads, but it is too coarse to be the unit a user switches on and off. A single mod usually contains several independent behaviours, such as a handful of Harmony patches that change one system and another handful that change a different one. If the plugin were the only level, enabling one behaviour would mean enabling all of them, and the only way to disable any of them would be to remove the whole mod.

A module is the smaller unit with an explicit load and unload. It is the thing the overlay can toggle and the thing a test can exercise on its own. Keeping the mod level separate gives each plugin a namespace: module names only need to be unique within their mod, so two mods can each have a module called the same thing without clashing, and the global registry only has to answer questions about mods. It also gives cleanup a natural unit, because unregistering a mod means unloading the modules of that mod and nothing else.

## Why modules are in Core

Modules and managers live in the Unity-free Core library ([Architecture](architecture.md) explains why that matters). The cost is that a module cannot reach for Harmony directly, since Core does not know it exists. Instead, `Load` and `Unload` each receive a patch context, an opaque handle supplied by the layer above. A module written against only the interface can be driven by a test with a fake context and no game, while in the plugin <xref:MQDFramework.HarmonyModule> unwraps the real Harmony instance behind that handle and hands it to the module's patch code.

Giving each module its own context, rather than sharing one Harmony instance across a mod, is what makes unloading precise. Removing everything a Harmony instance patched removes exactly one module's patches and none of its neighbours'. That is why the default removal behaviour of a Harmony module can be so blunt: the instance it is blunt against was only ever used by that module. The context is created the first time a module loads and reused when the same module is unloaded and loaded again, so a module that is switched off and on keeps a stable identity.

## Why the lifecycle is guarded

`BaseModule` guards `Load` and `Unload` because the overlay and other callers can ask for either at any time, including at the wrong time. Loading a loaded module or unloading an unloaded one is treated as a mistake worth a warning, not a reason to apply patches twice or to throw from a click handler. Applying a patch twice is the kind of error that is silent and cumulative, so the guard refuses it up front.

The two failure paths are deliberately asymmetric. A load that throws leaves the module marked as not loaded, so the state stays honest about the thing that matters: the module did not finish loading. An unload that throws still leaves the module marked as unloaded, because the module is marked before its unload code runs. The reasoning is that a module whose unload failed half way has no useful in-between state to return to, and refusing to mark it unloaded would make it impossible to ever load it again. In both cases the exception is rethrown after being logged, so the caller can decide what a failure means for it.

A failing load can still leave some of its work behind. If a module applies several patches and the third fails, the first two remain. The framework does not try to make module loading transactional, since it cannot know what arbitrary load code did. It provides <xref:MQDFramework.Patching.SafePatch> for the specific case of Harmony patches, which isolates failures per patch class and attempts rollback. [Error handling](error-handling.md) discusses that trade-off.

## Why exceptions propagate from some operations and not others

The managers split their operations along a single line. Operations that a caller invokes for one specific module, loading or unloading it by name, let that module's exception propagate, because the caller asked for that module and is in the best position to react. Operations that act on many modules at once, such as unloading everything or unregistering a mod, log each failure and carry on. The reasoning is that these are teardown paths: they run when a mod is being removed or reloaded, and one misbehaving module should not stop the others from being cleaned up. [Hot reload](hot-reload.md) depends on this, because a reload that stopped at the first failing module would leave the rest of the old build loaded.

The consequence for mod authors is that code which loads modules during start-up decides for itself whether one failed module should stop the rest. The how-to guide [Write a module](../how-to/write-a-module.md) shows the practical pattern.

## Why duplicates are rejected

Registering a module name that already exists keeps the first registration and warns, and registering a mod name that already exists returns the existing manager. Both follow the framework's general rule that a duplicate is reported, not thrown, and that the existing entry wins. Handing back the existing manager keeps a second call from silently replacing modules that may already be loaded, and the warning makes the mistake visible in the log. Overlay entries behave differently, for a reason tied to hot reload, which [Error handling](error-handling.md) and [Hot reload](hot-reload.md) cover.

Whether the lifecycle behaves as described inside a real game is unverified; see [Status and known issues](../reference/status-and-known-issues.md).
