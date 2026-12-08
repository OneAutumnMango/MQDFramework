---
title: What MQDFramework is and why
---

# What MQDFramework is and why

MQDFramework is a game-agnostic modding framework for Unity games that use the Mono scripting backend, built on BepInEx 5 and Harmony. It gives mods a shared in-game overlay with a log panel, module and settings management, support for rebuilding a mod while the game runs, and helpers for finding objects, dumping scenes and inspecting types. The supported Unity, Mono and BepInEx versions are listed in [Compatibility](../reference/compatibility.md).

## Where it comes from

The design spec describes the framework as derived from an earlier framework written for a different game. It keeps that framework's module, registry and overlay ideas and drops everything specific to that game. The generic shell, meaning the overlay, settings, logging, hot reload and helpers, is built first. Code for the target game is deferred until a build of it exists to decompile.

## What it deliberately is not

The framework contains no game code. It has no wrappers around a particular game's classes, no hooks into its systems and no cheats, and no names or assemblies from any game belong in the repository. The layer reserved for game-specific code exists as an empty project, and its members are to be designed after decompiling a real build, not guessed. How the layers relate is described in [Architecture](architecture.md).

The design spec lists further non-goals. IL2CPP and BepInEx 6 are not supported. Anti-cheat, copy protection and obfuscation handling are out of scope, as are publishing to mod sites and a second test game. The framework assembly itself is not hot-reloaded: it stays in the plugins folder as a dependency, and only the mods built on it are reloaded. See [Hot reload](hot-reload.md).

## Design intent

Three themes recur in the design spec.

Logic that does not need the engine lives in a library with no Unity, BepInEx or Harmony references, so it can be unit-tested without a game, while code that needs the engine is checked by hand in a running game. [Architecture](architecture.md) describes the split.

Failures are contained and reported. The spec states that no exception escapes a Unity callback from framework code, that a throwing draw callback is caught and shown as an error row, and that the log buffer and dump helpers are bounded. [Error handling](error-handling.md) describes these rules.

Mods have an explicit way to be switched off as well as on. Modules have a load and unload lifecycle, and a reloadable mod cleans up what it created when its plugin is destroyed. [Mods and modules](mods-and-modules.md) and [Hot reload](hot-reload.md) cover these.

The in-game checks M1-M10 passed on 2026-12-08 and M11 on MageQuit; M12 has not been run, and other games are untested. See [Status and known issues](../reference/status-and-known-issues.md).
