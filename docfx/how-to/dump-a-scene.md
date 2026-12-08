---
title: Dump the scene hierarchy
---

# Dump the scene hierarchy

Write the hierarchy of all loaded scenes, including `DontDestroyOnLoad` objects, to a text or JSON file, either with a button in the overlay or from your own code.

## Prerequisites

- The framework installed and loaded in the game (see [Install BepInEx and the framework](install-framework.md)).
- A scene that is loaded in the game.

## Steps with the Tools panel

1. Open the overlay with its key (the `ToggleKey` setting, see [Settings](../reference/settings.md)).
2. Expand the "MQDFramework Tools" section.
3. Click "Dump scene (text)" or "Dump scene (JSON)". The panel uses the default limits.
4. Find the log line `Scene dump written to <path>` in the overlay's Log section or in `BepInEx/LogOutput.log`. The path is the file that was written.
5. Open that file. Where the files go, what the text and JSON look like and how a truncated dump ends are in [Diagnostics formats](../reference/diagnostics-formats.md).

If the Tools panel does not show the line, see [Troubleshoot problems](troubleshoot.md). The panel's buttons are listed in [Overlay and UI](../reference/overlay-and-ui.md).

## Steps in code

Use this to change the limits or to get the dump as a string.

1. Add `using MQDFramework.Helpers;` and `using MQDFramework.Diagnostics;` to the file.
2. To write a file, call `DumpToFile(options, json)` on <xref:MQDFramework.Helpers.SceneDumper>. It returns the path of the file; its return value on failure is in [Diagnostics formats](../reference/diagnostics-formats.md).
3. To get the text instead of a file, call `SceneDumper.Dump(options, json)`.
4. For `options`, pass `null` for the defaults, or a <xref:MQDFramework.Diagnostics.SceneFormatOptions> with the limits you want. The limits and their defaults are in [Diagnostics formats](../reference/diagnostics-formats.md).
5. To work with the nodes yourself, call one of the `SceneDumper.BuildNodes` overloads, which return a list of <xref:MQDFramework.Diagnostics.SceneNode>.

```csharp
string path = SceneDumper.DumpToFile(new SceneFormatOptions { MaxDepth = 12 }, json: true);
if (path != null)
{
    Logger.LogInfo("Wrote " + path);
}
```

6. Check the end of the file. If it reports omitted nodes, raise the limits and dump again. The footer and the JSON field are described in [Diagnostics formats](../reference/diagnostics-formats.md).

Dumps run only when you ask for one. Checks M8 and M9 ran the dumps from the overlay in one game; see [Status and known issues](../reference/status-and-known-issues.md). To find single objects instead of the whole hierarchy, see [Find objects in the running game](find-objects.md).

## Next steps

- Find single objects instead: [Find objects in the running game](find-objects.md).
- Print one object's members: [Dump the fields and properties of an object](dump-a-type.md).
