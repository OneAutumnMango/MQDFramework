---
title: Error handling
---

# Error handling

The framework runs inside a game process, alongside code it does not control. Its design spec sets a small number of rules for how failures are handled, and this page describes those rules and what follows from them. The exact behaviour, messages and limits are in [Overlay and UI](../reference/overlay-and-ui.md), [Modules and mods](../reference/modules-and-mods.md) and [Diagnostics formats](../reference/diagnostics-formats.md).

## No exception escapes a Unity callback

The design spec's rule is that no exception leaves a Unity callback (`Awake`, `Update`, `OnGUI`) from framework code. Failures at these boundaries are caught and logged with context, so they arrive in the log panel and the BepInEx log. Cleanup in <xref:MQDFramework.Reload.ReloadableMod> is additionally guarded: its steps run on their own and a failure in one is logged, and the hidden cleanup component catches anything that would escape its `OnDestroy`.

## Draw callbacks

Every mod contributes a draw callback that runs while the overlay is open, inside one shared window. A throwing callback is caught per mod: its section shows an error row, and the other sections draw as usual. The exception is logged through an <xref:MQDFramework.Diagnostics.ErrorRateLimiter> keyed by the mod name, so the log does not receive one entry per frame from a callback that keeps failing, and one mod's repeated failure does not suppress another mod's report. The interval is in [Overlay and UI](../reference/overlay-and-ui.md).

IMGUI layout groups need every begin call matched by an end call, and an exception between the two leaves a group open. The framework closes groups that a failed callback left open so that the rest of the window stays aligned. It does this by reading Unity's internal layout state through reflection, which is not a public API. Where that is unavailable, it logs a warning once and a throw inside an open group can disturb the rest of the window. The reference page describes the fallback.

## Registration problems

The registries do not share one duplicate-name behaviour. The design spec states the general rule: registering a duplicate name warns and returns the existing entry, as `RegisterMod` on <xref:MQDFramework.Modding.ModManager> does. `RegisterModule` on <xref:MQDFramework.Modding.ModuleManager> rejects the later module with a warning and keeps the first. The overlay registry (<xref:MQDFramework.UI.ModUIRegistry>) updates the existing entry in place, keeping its expanded and enabled state, and throws for an empty name or a null draw callback. That in-place update is what lets a rebuilt mod re-register its section without the section collapsing, as [Hot reload](hot-reload.md) describes. `ReloadableMod` logs an error and registers nothing when the mod manager holds the name under a different GUID, logs an error and skips only the overlay entry when another mod holds the overlay name, and takes over the registration of an earlier build of the same plugin using `RegisterOrReplace`.

Framework code catches the exceptions the overlay registry throws. Code that calls the registry directly has to catch them itself. The behaviour of each registry is in [Modules and mods](../reference/modules-and-mods.md) and [Overlay and UI](../reference/overlay-and-ui.md).

## Patches

The design spec states that `SafePatch` failures never abort other patches in the same group. <xref:MQDFramework.Patching.SafePatch> applies patch classes one at a time, so a failure in one does not prevent the rest, and returns a <xref:MQDFramework.Diagnostics.PatchReport> with a result for each class. If a class fails after some of its patches were applied, the methods it newly patched are unpatched again, on a best-effort basis: the reference page lists the cases where the rollback cannot be exact or fails, and the report text says so in those cases. The outcomes and log lines are in [Diagnostics formats](../reference/diagnostics-formats.md).

`SafePatch` is a helper that a module calls itself. The framework's own <xref:MQDFramework.HarmonyModule> applies its patches directly with its Harmony instance, and if applying them throws, it removes what was applied and rethrows. [Mods and modules](mods-and-modules.md) describes that.

## Bounded diagnostics

The design spec states that the log buffer and the dump helpers are bounded, so they cannot stall the game. The scene dump is limited in depth and node count, the reflection dump in depth, value length, collection items and total lines, and the log buffer in lines. Some of these limits leave a marker in the output: the scene dump ends with a truncation footer, and the reflection dump ends with a truncation line when the line cap is hit. Others do not. The log buffer overwrites its oldest line when full, and a reflection dump past its depth limit prints the nested object's type name. Cycles and property getters that throw are printed as markers, not followed or propagated. The values are in [Diagnostics formats](../reference/diagnostics-formats.md).

The log buffer bound (check M4) and the scene dump limit (check M9) were run in one game; the reflection dump limits have no recorded in-game result. See [Status and known issues](../reference/status-and-known-issues.md).
