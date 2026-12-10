---
title: Find objects in the running game
---

# Find objects in the running game

Find scene objects by component type, by name or by hierarchy path with <xref:MQDFramework.Helpers.ObjectFinder>, including inactive objects and `DontDestroyOnLoad` objects.

## Prerequisites

- A mod project that references `MQDFramework.dll` and `UnityEngine.Modules` (see [Write your first mod from scratch](../tutorials/first-mod.md)).
- A scene that is loaded in the game. Only objects that live in a scene are found; prefab assets and other non-scene objects are never returned.
- Somewhere in your mod to call the finders from, such as the handler of an overlay button (see [Add a section and widgets to the overlay](add-an-overlay-section.md)).

## Steps

1. Add `using MQDFramework.Helpers;` and `using UnityEngine;` to the file.
2. To find objects by type, call `ObjectFinder.FindByType<T>()`. `T` must be `GameObject` or a `Component` type such as `Camera`; any other type never matches. The result is a `List<T>` with no guaranteed order.
3. To find objects by name, call `ObjectFinder.FindByName("Main Camera")`. The name must match exactly, including case. The result is a `List<GameObject>`.
4. To find one object by its hierarchy path, call `ObjectFinder.FindByPath("Canvas/Panel/Button")`. The path is the names from the root down, joined with `/`; names are compared segment by segment, so an object whose own name contains a `/` is not found by a path through that name. The result is `null` if no object has that path; if several objects share the path, you get an arbitrary one of them. To read the path off a scene dump (see [Dump the scene hierarchy](dump-a-scene.md)), join the names of the node and its parents, root first.
5. To build the path of an object you already hold, call `ObjectFinder.GetPath(go)`. It returns an empty string for a `null` or destroyed object.
6. To skip objects that are not active in the hierarchy, pass `false` as the last argument of any finder (`includeInactive`). By default inactive objects are included.
7. Call the finders on demand, for example from a button click, or keep the result. Each call scans every loaded object (`Resources.FindObjectsOfTypeAll`), so do not call them every frame.
8. Check the result, for example by logging the number of matches and the path of each:

```csharp
var buttons = ObjectFinder.FindByName("Button");
Logger.LogInfo($"Found {buttons.Count} object(s) named Button");
foreach (var go in buttons)
{
    Logger.LogInfo(ObjectFinder.GetPath(go));
}
```

The log shows one count line and one path line per match. No in-game check covers `ObjectFinder`, so no in-game result is recorded for it; see [Status and known issues](../reference/status-and-known-issues.md).

To look at the state of a match, see [Dump the fields and properties of an object](dump-a-type.md).

## Next steps

- Print an object's members: [Dump the fields and properties of an object](dump-a-type.md).
- Dump the whole hierarchy: [Dump the scene hierarchy](dump-a-scene.md).
