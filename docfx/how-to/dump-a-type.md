---
title: Dump the fields and properties of an object
---

# Dump the fields and properties of an object

Print the fields and properties of any object as indented text with <xref:MQDFramework.Diagnostics.ReflectionDumper>, to learn what a game object holds.

## Prerequisites

- A mod project that references `MQDFramework.Core.dll` (see [Write your first mod from scratch](../tutorials/first-mod.md)). `ReflectionDumper` is in the Core library and needs no Unity.
- The object you want to look at. To get one from the running game, see [Find objects in the running game](find-objects.md).

## Steps

1. Add `using MQDFramework.Diagnostics;` to the file.
2. Call `ReflectionDumper.Dump(target)`. It returns the text; the exact return values are in [Diagnostics formats](../reference/diagnostics-formats.md).
3. Write the text somewhere you can read it, for example the log:

```csharp
string text = ReflectionDumper.Dump(target);
Logger.LogInfo("State of target:\n" + text);
```

4. To see more or less, pass a <xref:MQDFramework.Diagnostics.ReflectionDumpOptions> as the second argument and set the limit you want to change, for example `new ReflectionDumpOptions { MaxDepth = 4 }`. The options, their defaults and the hard caps are in [Diagnostics formats](../reference/diagnostics-formats.md).
5. Read the output with the format description in [Diagnostics formats](../reference/diagnostics-formats.md), which covers nested objects, collections and the markers for cycles and failing getters.
6. Dump objects whose getters and enumerators you understand, and keep the depth small. The dump runs every property getter and enumerates every collection it reaches, and those can have side effects or be expensive on game objects.

To see the output format without a game object, click "Dump overlay settings" in the "MQDFramework Tools" section of the overlay. It dumps the framework's own settings and logs the result; the panel never dumps game objects (see [Overlay and UI](../reference/overlay-and-ui.md)). The button was run once in a game and logged all the framework's settings; `ReflectionDumper` on game objects and its limits have no in-game result. See [Status and known issues](../reference/status-and-known-issues.md).

## Next steps

- Find the object to dump: [Find objects in the running game](find-objects.md).
- Dump the whole hierarchy: [Dump the scene hierarchy](dump-a-scene.md).
