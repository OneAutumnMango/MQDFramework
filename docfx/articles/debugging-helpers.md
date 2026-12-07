---
title: Debugging helpers
---

# Debugging helpers

The framework ships helpers for exploring a game you do not have source for: finding objects, dumping the scene hierarchy and dumping object state, plus a wrapper that applies Harmony patches safely. All dumps run only on demand and are bounded so that they cannot stall the game.

## The Tools panel

The "MQDFramework Tools" overlay entry (<xref:MQDFramework.UI.ToolsPanel>, priority 900) has three buttons:

| Button | Effect |
| --- | --- |
| Dump scene (text) | Writes a text scene dump to a file and logs `Scene dump written to <path>`. |
| Dump scene (JSON) | The same, as JSON. |
| Dump overlay settings | Logs the framework's own settings (the `Settings` property of <xref:MQDFramework.FrameworkPlugin>), formatted by <xref:MQDFramework.Diagnostics.ReflectionDumper>. |

The Tools panel only runs those three actions. `ReflectionDumper` is not pointed at game objects by the panel; for that, call it from your own mod code.

## ObjectFinder

<xref:MQDFramework.Helpers.ObjectFinder> finds scene objects, including inactive ones and `DontDestroyOnLoad` ones. Only objects that live in a scene are considered; prefab assets and other non-scene objects are never returned.

| Method | Purpose |
| --- | --- |
| `List<T> FindByType<T>(bool includeInactive = true)` where `T : UnityEngine.Object` | All scene objects of a type. `T` should be a `GameObject` or `Component` type; other types never match. |
| `List<GameObject> FindByName(string name, bool includeInactive = true)` | All scene objects with exactly that name (case-sensitive). |
| `GameObject FindByPath(string path, bool includeInactive = true)` | The object at a slash-joined path such as `Root/Child/Leaf`; if several share the path, an arbitrary one is returned. `null` if none. |
| `string GetPath(GameObject go)` | Builds that path; an empty string for a `null` or destroyed object. |

With `includeInactive` set to `false`, only objects that are active in the hierarchy are returned. The finders scan every loaded object (`Resources.FindObjectsOfTypeAll`), so call them on demand or cache the result rather than calling them every frame.

## SceneDumper

<xref:MQDFramework.Helpers.SceneDumper> turns the loaded scenes into text or JSON. It covers the root objects of every loaded scene plus the `DontDestroyOnLoad` objects (found separately because Unity 2018.4's scene list does not include that scene), with each object's active state and component type names.

```csharp
string text = SceneDumper.Dump(new SceneFormatOptions(), json: false);
string path = SceneDumper.DumpToFile(new SceneFormatOptions(), json: true);
```

- `Dump` takes a <xref:MQDFramework.Diagnostics.SceneFormatOptions> (`null` for the defaults) and a `json` flag, and returns the dump as a string.
- `DumpToFile` takes the same two arguments, writes it to a file and returns the full path, or `null` if it failed (the failure is logged).
- `BuildNodes` overloads build the engine-neutral <xref:MQDFramework.Diagnostics.SceneNode> tree if you want to format or inspect it yourself.

### Where the files go

```
<BepInEx root>/MQDFramework/dumps/scene-yyyyMMdd-HHmmss.txt
<BepInEx root>/MQDFramework/dumps/scene-yyyyMMdd-HHmmss.json
```

The time stamp is the local time in invariant formatting. Files are UTF-8 without a byte order mark. If a file with the name already exists (two dumps in the same second), `-1`, `-2` and so on is appended before the extension; an existing dump is never overwritten.

### Text format

One line per node, indented two spaces per level: the name, then ` [inactive]` for an inactive object, then the component type names in parentheses.

`[inactive]` (and `active` in JSON) reflects the object's own `activeSelf` flag, not whether it is active in the hierarchy: a child of an inactive parent, such as `Button` below, is shown without `[inactive]` even though it is not active in the scene.

```
Main Camera (Transform, Camera)
Canvas (RectTransform, Canvas)
  Panel [inactive] (RectTransform)
    Button (RectTransform, Button)
```

### JSON format

Compact JSON with a `truncated` count and the root nodes. Each node has `name`, `active`, `components` and `children`. The same hierarchy as above:

```json
{"truncated":0,"roots":[{"name":"Main Camera","active":true,"components":["Transform","Camera"],"children":[]},{"name":"Canvas","active":true,"components":["RectTransform","Canvas"],"children":[{"name":"Panel","active":false,"components":["RectTransform"],"children":[{"name":"Button","active":true,"components":["RectTransform","Button"],"children":[]}]}]}]}
```

### Limits and the truncation footer

<xref:MQDFramework.Diagnostics.SceneFormatOptions> bounds the dump:

| Option | Default | Meaning |
| --- | --- | --- |
| `MaxDepth` | 8 | Deepest level shown (roots are depth 0). Values above 256 are clamped, and `SceneDumper` applies that clamp before it builds the tree. |
| `MaxNodes` | 20000 | Maximum number of nodes shown. `SceneDumper` builds at most this many nodes, so memory stays bounded in huge scenes. |
| `OmittedNodes` | 0 | Nodes the caller already left out when building the tree; added to the omitted count. |

When anything is left out, the text dump ends with a footer and the JSON dump reports the same number in `truncated`:

```
(truncated: 1 nodes omitted)
```

The count includes objects deeper than the depth limit and objects cut by the node limit, so the footer tells you how much is missing, not just that something is. Objects that were left out are only counted; their components are not read. The formatter traverses iteratively (a very deep hierarchy cannot overflow the stack), and a node reachable more than once is shown once.

## ReflectionDumper

<xref:MQDFramework.Diagnostics.ReflectionDumper> (in Core) prints an object's fields and properties as indented text:

```csharp
string text = ReflectionDumper.Dump(target);
string deeper = ReflectionDumper.Dump(target, new ReflectionDumpOptions { MaxDepth = 4 });
```

`Dump` takes the object to dump and an optional <xref:MQDFramework.Diagnostics.ReflectionDumpOptions> (see [Options](#options)), and returns the text without a trailing newline. For a `null` target it returns the string `"null"`, not a null reference.

### Output format

The first line is the type name, then one `Name = value` line per member, two spaces of indent per nesting level, lines separated by `\n`. Within each class, fields are listed before properties; non-public members are included by default, and members inherited from base classes follow those of the derived class. This is the real output of "Dump overlay settings" for the default settings:

```
FrameworkSettings
  ToggleKey = F6
  WindowX = 20
  WindowY = 20
  WindowWidth = 500
  MaxWindowHeight = 800
  LogBufferSize = 1000
  MinLogLevel = Info
  EnableSelfTest = False
```

Nested objects and collections are expanded to the depth limit:

```
Holder
  Name = Player
  Scores = List<Int32>
    [0] = 1
    [1] = 2
    [2] = 3
  Child = Nested
    Hp = 10
    Label = boss
```

Values: strings, numbers, enums, dates and similar value types are printed inline (using the invariant culture); strings have `\r` and `\n` escaped. A `Type` value prints as its own text (for example `System.Int32`, cut at the maximum value length). Delegates, reflection members (`MemberInfo`), assemblies and modules print as their type name. A cycle prints `<cycle>`; a property getter that throws prints `<throws ExceptionType>`.

### Options

<xref:MQDFramework.Diagnostics.ReflectionDumpOptions> fields:

| Option | Default | Meaning |
| --- | --- | --- |
| `MaxDepth` | 2 | Levels of members expanded. The target is level 0, and an object nested at this level or deeper is printed as its type name only. |
| `MaxValueLength` | 200 | Longest string or text value; longer values are cut and end with `...`. |
| `MaxCollectionItems` | 20 | Items printed per collection before a `(N more)` line. |
| `IncludeNonPublic` | `true` | Whether non-public fields and properties are included. |

### Hard caps

Whatever the options say, the dump never goes deeper than **64 levels** and never produces more than **10000 lines**; when the line cap is hit the output ends with `... (output truncated)`. A collection with an unknown size reports at most `10000+ more`.

### Collections

A value that implements `IEnumerable` is **enumerated** and its first items are listed (`[0]`, `[1]`, ... or `[key]` for dictionaries) instead of listing the collection's own members. Enumeration is the only code run on the target besides property getters and `ToString` of value types that override it. Remember that getters and enumerators of game objects can have side effects or be expensive; dump objects you understand, and keep the depth small.

## SafePatch

<xref:MQDFramework.Patching.SafePatch> applies Harmony patch classes one at a time, so one bad patch cannot stop the others:

```csharp
PatchReport report = SafePatch.Apply(harmony, new[] { typeof(MyPatches), typeof(OtherPatches) }, log);
```

`Apply` takes a Harmony instance, the patch classes and an <xref:MQDFramework.Logging.ILog> (`Apply(Harmony harmony, IEnumerable<Type> patchTypes, ILog log)`), and calls `harmony.CreateClassProcessor(type).Patch()` for each type and returns a <xref:MQDFramework.Diagnostics.PatchReport> with one <xref:MQDFramework.Diagnostics.PatchResult> per type, in order. A `null` Harmony instance throws `ArgumentNullException`; a `null` type list is treated as empty; `log` may be `null`.

### Outcomes

| Situation | Result | Log |
| --- | --- | --- |
| Patch applied | `Applied` is `true`. | none |
| An exception while patching | `Applied` is `false`, `Error` holds the message. The remaining types are still applied. | Error: `Patch '<type>' failed: <exception>` |
| A class with no `[HarmonyPatch]` annotation | Failure, `Error` is `not annotated with [HarmonyPatch]`. | Error: `Patch '<type>' failed: not annotated with [HarmonyPatch]` |
| A class that applies but patches no method (for example `[HarmonyPrepare]` returned `false`) | `Applied` is `true`, but `Error` carries the note `no methods were patched`. | Warning: `Patch '<type>' applied, but no methods were patched.` |
| A `null` entry in the type list | Failure for `(null type)`. | Error |

At the end one Info summary line is logged, for example `Applied 1/2 patches, 1 failed`.

### Rollback

If a class fails after some of its patches were already applied, the methods that this Harmony instance newly patched are unpatched again, and the log line ends with ` (rolled back N partially applied method(s))`. This has a limit: if the failing class also patched a method that the same Harmony instance had **already patched earlier**, that addition cannot be told apart and may stay. If the rollback itself fails, the text ends with ` (rollback failed; class may be partially applied)`.

### Reading the report

`PatchResult.Name` is the type's full name, `Applied` and `Error` as above. The `Error` text for an exception is the exception's message, followed by `: ` and the inner exception's message when there is one. `PatchReport` exposes `Results` (a snapshot), `AppliedCount` and `FailedCount`.

> [!NOTE]
> Check M10 in `docs/manual-test.md` (a deliberately bad patch applied together with a good one) has not been run in a game yet. The behaviour above is from the code; the isolation logic itself depends on Harmony's runtime behaviour.
