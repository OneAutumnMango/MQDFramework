---
title: What MQDFramework is and why
---

# What MQDFramework is and why

MQDFramework is a modding framework for Unity games that run on the Mono scripting backend. It is built on BepInEx 5 and Harmony, and it supplies the parts that every mod for such a game ends up needing: an in-game overlay with a log panel, a way to group a mod's behaviour into units that can be switched on and off, a settings layer, support for rebuilding a mod while the game runs, and a few safe helpers for finding objects, dumping scenes and inspecting types. Which Unity and BepInEx versions it targets is listed in [Compatibility](../reference/compatibility.md).

## The problem it addresses

A BepInEx plugin on its own is very small. It gets a logger, a config file and a Unity callback, and everything else is left to the mod author. Mods for the same game therefore tend to repeat the same scaffolding: a debug window, a log viewer, patch bookkeeping, and cleanup code that has to be right before a rebuilt mod can be loaded without restarting the game. The framework exists so that this scaffolding is written once, tested once, and shared.

It also tries to make the first hours with an unfamiliar game cheaper. Dumping a scene hierarchy, finding an object by name or type, and printing an object's fields are the operations that are needed before any real mod logic can be written, and they are exactly the operations that can freeze a game or throw from deep inside Unity if done carelessly. The helpers are therefore bounded and defensive by design; [Error handling](error-handling.md) explains the reasoning.

## What it deliberately is not

The framework contains no game code. It has no wrappers around a particular game's classes, no hooks into its systems and no cheats, and no names or assemblies from any game belong in the repository. This is not an omission waiting to be filled in. A game-specific API can only be designed well after decompiling a real build, so the repository carries an empty placeholder project for that layer and leaves its members undesigned rather than guessing at them. How the layers relate is described in [Architecture](architecture.md).

Several other things are out of scope on purpose. IL2CPP games and BepInEx 6 are not supported; the design assumes Mono, where patching and reflection behave in well-understood ways. Anti-cheat, copy protection and obfuscation are not handled. The framework assembly itself cannot be hot-reloaded, only the mods built on it, which is why mods depend on it as a separate plugin rather than embedding it. [Hot reload](hot-reload.md) covers what that implies.

## Design intent

Three ideas run through the design.

The first is that logic should be testable without a game. Anything that does not need the engine lives in a library with no Unity, BepInEx or Harmony references, so it can be exercised by ordinary unit tests. The engine-facing layer stays thin and is checked by hand in a running game. [Architecture](architecture.md) explains how the split is enforced.

The second is that a mod must not be able to take the framework, or the game, down with it. A throwing draw callback, a failing patch or a bad setting is contained, logged with context and reported, in preference to letting an exception unwind through Unity. [Error handling](error-handling.md) describes the rules and the trade-offs they make.

The third is that unloading matters as much as loading. Mods are organised so that everything a mod switches on has a defined way to be switched off, which is what makes both toggling at runtime and rebuilding without a restart possible. [Mods and modules](mods-and-modules.md) and [Hot reload](hot-reload.md) follow that thread.

Most of the framework's behaviour in a running game has not yet been observed; the current state of verification is recorded in [Status and known issues](../reference/status-and-known-issues.md).
