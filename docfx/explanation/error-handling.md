---
title: Error handling
---

# Error handling

The framework runs inside someone else's process, alongside code it does not control. A mod that throws, a patch that does not apply, or a dump over a huge scene must not be able to stop the game or leave the overlay unusable. This page explains the rules the framework follows for that and the reasoning behind them. The exact behaviour, messages and limits are in [Overlay and UI](../reference/overlay-and-ui.md), [Modules and mods](../reference/modules-and-mods.md) and [Diagnostics formats](../reference/diagnostics-formats.md).

## No exception escapes a Unity callback

Unity calls into a plugin through a small set of callbacks: `Awake`, `Update`, `OnGUI` and `OnDestroy`. An exception that leaves one of them is caught by Unity, logged, and in the case of `OnGUI` repeated every frame. It can also leave a half-initialised plugin behind, with the rest of the plugin's callbacks still running against it. Framework code therefore catches failures at these boundaries, logs them with enough context to identify what failed, and carries on.

The aim is not to hide errors but to move them to a place where they can be read. The log panel and the BepInEx log are the places a mod author looks first, and a failure that arrives there with a name attached is much easier to act on than a stack trace that Unity prints with no indication of which mod was involved.

## Why draw callbacks are isolated

Every mod contributes a draw callback that runs every frame while the overlay is open, inside one shared window. That makes a draw callback the most exposed piece of mod code in the framework: it runs constantly, it shares its window with every other mod, and it is written against an immediate-mode UI where mistakes are easy to make.

A throwing callback is therefore caught per mod. Its section shows an error row in place of its content, and the other sections draw as usual. Replacing the content, rather than hiding the section, keeps the failure visible to the person looking at the overlay without requiring them to open the log.

Logging the exception is rate limited, to at most once per second per mod. A callback that fails once will usually fail on every frame until it is fixed, and at sixty frames a second an unthrottled log would fill the ring buffer with one repeated line, push every useful line out of the panel and bloat the log file. Limiting per mod, not globally, keeps one noisy mod from silencing another's error. The limiter is <xref:MQDFramework.Diagnostics.ErrorRateLimiter>.

The least obvious part of the isolation concerns IMGUI layout groups. Unity's immediate-mode layout depends on every begin call being matched by an end call, and an exception between the two leaves the group open. An open group would misalign the rest of the window for every mod drawn after the failing one, so the framework closes groups that a failed callback left open. It does so by reading Unity's internal layout state, which is not part of any public API, and this is a trade-off made knowingly: the recovery is valuable enough to attempt, but it may be unavailable on a given Unity version, in which case the framework says so once and accepts a degraded window rather than failing. The reference page describes the exact fallback.

## Why registration problems warn instead of throwing

Registering a name that is already taken warns and returns the existing entry. This is the rule of least surprise for code that runs at start-up: a second registration is usually a bug or a reload artefact, and throwing from `Awake` would take the second mod's whole start-up with it. Returning the existing entry lets the caller carry on, and the warning leaves a trace.

The overlay registry is the deliberate exception. Registering an existing name there updates the entry in place and keeps its expanded and enabled state. The reason is hot reload: when a rebuilt mod registers its section again, the person using the overlay should not find their sections collapsed and their toggles reset after every rebuild. The same method does throw for an empty name or a missing draw callback, because those are not duplicates but unusable input, and there is no sensible entry to return. Framework code catches that exception. A mod author who calls the method directly takes on the same responsibility.

## Why patches are isolated

Harmony patching is where a mod is most likely to fail for reasons outside its control: the target method may differ between game versions, an attribute may be missing, or a preparation step may decline to run. A group of patches applied in a single loop would stop at the first failure, leaving later patches unapplied and giving no indication of which ones did apply.

<xref:MQDFramework.Patching.SafePatch> applies patch classes one at a time, so a failure in one does not prevent the rest, and returns a <xref:MQDFramework.Diagnostics.PatchReport> describing what happened to each. Two details reflect deliberate choices. A class that applies but ends up patching nothing is reported as applied with a note, not as a failure, since the framework cannot know whether patching nothing was intended. And a class that fails part way has the methods it newly patched unpatched again, because a half-applied class is harder to reason about than either an applied or an absent one.

The rollback is best effort and says so. If the same Harmony instance had already patched one of the same methods earlier, the new addition cannot be told apart from the old one and may be left in place, and if the rollback itself fails the report records that the class may be partly applied. The framework prefers an honest account of an uncertain state to a claim of atomicity it cannot guarantee. The outcome names and log lines are in [Diagnostics formats](../reference/diagnostics-formats.md).

## Why diagnostics are bounded

The log buffer, the scene dump and the reflection dump are all limited, in lines, depth, node count and value length. These are tools a person reaches for when something is already wrong, often in a large scene or a deeply linked object graph, and an unbounded dump of either could stall the game, exhaust memory or write a file too large to open. Each limit is paired with a visible marker when it is hit, so truncated output looks truncated. Cycles in object graphs and throwing property getters are handled the same way: they are printed as markers in place of being followed or propagated, so inspecting a hostile object cannot crash the inspection. The numbers and the markers are specified in [Diagnostics formats](../reference/diagnostics-formats.md).

Where each of these protections has been observed working in a game, as opposed to being derived from the code and unit tests, is recorded in [Status and known issues](../reference/status-and-known-issues.md).
