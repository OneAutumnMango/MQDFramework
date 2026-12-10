---
title: Diagnostics formats
---

# Diagnostics formats

The scene dump, the reflection dump and the patch report are produced on demand and are bounded. This page describes their outputs, limits and outcomes. The scene dump (checks M8 and M9) and the patch report (check M10) were run in one game; `ReflectionDumper` on game objects and its limits have no in-game result ("Dump overlay settings", which dumps the framework's own settings, was run once). See [Status and known issues](status-and-known-issues.md).

## SceneDumper

<xref:MQDFramework.Helpers.SceneDumper> turns the loaded scenes into text or JSON. It covers the root objects of every loaded scene plus the `DontDestroyOnLoad` objects (found separately because Unity 2018.4's scene list does not include that scene), with each object's active state and component type names.

| Member | Behaviour |
| --- | --- |
| `Dump` | Takes a <xref:MQDFramework.Diagnostics.SceneFormatOptions> (`null` for the defaults) and a `json` flag, and returns the dump as a string. |
| `DumpToFile` | Takes the same two arguments, writes the dump to a file and returns the full path, or `null` if it failed (the failure is logged). |
| `BuildNodes` | Overloads that build the engine-neutral <xref:MQDFramework.Diagnostics.SceneNode> tree. |

### Output location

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

`SceneFormatOptions` bounds the dump:

| Option | Default | Meaning |
| --- | --- | --- |
| `MaxDepth` | 8 | Deepest level shown (roots are depth 0). Values above 256 are clamped, and `SceneDumper` applies that clamp before it builds the tree. |
| `MaxNodes` | 20000 | Maximum number of nodes shown. `SceneDumper` builds at most this many nodes. |
| `OmittedNodes` | 0 | Nodes the caller already left out when building the tree; added to the omitted count. |

When anything is left out, the text dump ends with a footer and the JSON dump reports the same number in `truncated`:

```
(truncated: 1 nodes omitted)
```

The shown count is clamped to 2147483647 (`int.MaxValue`), so a huge `OmittedNodes` cannot overflow it. A `\n` or `\r` in a node name is written as the two characters backslash and `n` or `r` in the text dump, so every node stays on one line (the JSON dump escapes them as usual).

The count includes objects deeper than the depth limit and objects cut by the node limit. Objects that were left out are only counted; their components are not read. The formatter traverses iteratively, so a very deep hierarchy cannot overflow the stack, and a node reachable more than once is shown once.

## ReflectionDumper

<xref:MQDFramework.Diagnostics.ReflectionDumper> (in Core) prints an object's fields and properties as indented text. `Dump` takes the object to dump and an optional <xref:MQDFramework.Diagnostics.ReflectionDumpOptions>, and returns the text without a trailing newline. For a `null` target it returns the string `"null"`, not a null reference. `Dump` does not throw: if inspecting the target fails in a way the dump cannot absorb per member (for example a `TypeLoadException` while reading its members), it returns the single line `(dump failed: ExceptionType: message)`, with the message escaped and cut at the maximum value length.

### Output format

The first line is the type name, then one `Name = value` line per member, two spaces of indent per nesting level, lines separated by `\n`. Within each class, fields are listed before properties; non-public members are included by default, and members inherited from base classes follow those of the derived class. This is the output of the "Dump overlay settings" button for the default settings:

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
  FontSize = 0
  AccentColor = #FFD740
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

`ReflectionDumpOptions` fields:

| Option | Default | Meaning |
| --- | --- | --- |
| `MaxDepth` | 2 | Levels of members expanded. The target is level 0, and an object nested at this level or deeper is printed as its type name only. |
| `MaxValueLength` | 200 | Longest string or text value; longer values are cut and end with `...`. |
| `MaxCollectionItems` | 20 | Items printed per collection before a `(N more)` line. |
| `IncludeNonPublic` | `true` | Whether non-public fields and properties are included. |

### Hard caps

Whatever the options say, the dump never goes deeper than 64 levels and never produces more than 10000 lines. When that cap is hit, one more line is added at the end: `... (output truncated)`. A collection with an unknown size reports at most `10000+ more`.

### Collections

A value that implements `IEnumerable` is enumerated and its first items are listed (`[0]`, `[1]`, ... or `[key]` for dictionaries) instead of the collection's own members. Besides property getters and `ToString` of value types that override it, enumeration is the only code run on the target.

## SafePatch

<xref:MQDFramework.Patching.SafePatch> applies Harmony patch classes one at a time. `Apply(Harmony harmony, IEnumerable<Type> patchTypes, ILog log)` calls `harmony.CreateClassProcessor(type).Patch()` for each type and returns a <xref:MQDFramework.Diagnostics.PatchReport> with one <xref:MQDFramework.Diagnostics.PatchResult> per type, in order. A `null` Harmony instance throws `ArgumentNullException`; a `null` type list is treated as empty; `log` may be `null`.

### Outcomes

| Situation | Result | Log |
| --- | --- | --- |
| Patch applied | `Applied` is `true`. | none |
| An exception while patching | `Applied` is `false`, `Error` holds the message. The remaining types are still applied. | Error: `Patch '<type>' failed: <exception>` |
| A class that does not itself carry `[HarmonyPatch]` (also one that has it only on its methods) | Failure, `Error` is `the class has no class-level [HarmonyPatch] attribute, so Harmony found nothing to apply`. | Error: `Patch '<type>' failed: the class has no class-level [HarmonyPatch] attribute, so Harmony found nothing to apply` |
| A class that applies but patches no method (for example `[HarmonyPrepare]` returned `false`) | `Applied` is `true`, but `Error` carries the note `no methods were patched`. | Warning: `Patch '<type>' applied, but no methods were patched.` |
| A `null` entry in the type list | Failure for `(null type)`. | Error |

At the end one Info summary line is logged, for example `Applied 1/2 patches, 1 failed`.

### Rollback

If a class fails after some of its patches were already applied, the methods that this Harmony instance newly patched are unpatched again, and the log line and `PatchResult.Error` end with ` (rolled back N partially applied method(s))`. If the failing class also patched a method that the same Harmony instance had already patched earlier, that addition cannot be told apart and may stay. A method that cannot be unpatched does not stop the rollback: the remaining methods are still unpatched, each failure is logged at Error level, and the text ends with ` (rollback failed for N method(s): <Type.Method>, ...; class may be partially applied)` (preceded by `rolled back M, ` when some methods were unpatched). If the rollback cannot even list the patched methods, the text ends with ` (rollback failed; class may be partially applied)`.

### Report fields

| Member | Value |
| --- | --- |
| `PatchResult.Name` | The type's full name. |
| `PatchResult.Applied` | Whether the class applied, as in the outcomes table. |
| `PatchResult.Error` | For an exception, the exception's message, followed by `: ` and the inner exception's message when there is one, then the rollback note from [Rollback](#rollback) if a rollback unpatched methods or failed. |
| `PatchReport.Results` | A snapshot of the results. |
| `PatchReport.AppliedCount`, `PatchReport.FailedCount` | Counts of applied and failed classes. |
