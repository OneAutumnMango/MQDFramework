---
title: Apply a patch safely
---

# Apply a patch safely

Apply Harmony patch classes one at a time with <xref:MQDFramework.Patching.SafePatch>, so that one bad patch cannot stop the others, and read the report of what happened.

## Prerequisites

- A mod project that references `MQDFramework.dll` and Harmony (see [Write your first mod](../tutorials/first-mod.md)).
- One or more patch classes, each annotated with `[HarmonyPatch]`.
- A `Harmony` instance to patch with. Inside a module, `ApplyPatches` receives one (see [Write a module](write-a-module.md)).
- Optionally an <xref:MQDFramework.Logging.ILog>. With a `null` log the patches are still applied and reported, only nothing is logged.

## Steps

1. Put each independent patch in its own class, because `SafePatch` applies, and rolls back, a whole class at a time.
2. Add `using MQDFramework.Patching;`, `using MQDFramework.Diagnostics;` and `using MQDFramework.Logging;` to the file.
3. Call `SafePatch.Apply(harmony, patchTypes, log)` with the patch classes as `Type` values, for example from inside a module's `ApplyPatches`:

```csharp
protected override void ApplyPatches(Harmony harmony)
{
    PatchReport report = SafePatch.Apply(harmony, new[] { typeof(MyPatches), typeof(OtherPatches) }, _log);
    foreach (PatchResult result in report.Results)
    {
        if (!result.Applied)
        {
            _log.Error($"{result.Name} was not applied: {result.Error}");
        }
    }
}
```

4. Read the report. It has one `PatchResult` per class, in the order you passed them: `Name` is the class, `Applied` tells whether it applied, and `Error` holds the message when it did not. `Applied` can be `true` while `Error` still carries a note, so check `Error` as well when you need every detail. `AppliedCount` and `FailedCount` give the totals.
5. Read the log. Each failed class logs an error with its reason, and one summary line closes the call. The outcome of every situation, the exact log texts and what a rollback does are in [Diagnostics formats](../reference/diagnostics-formats.md).
6. If a class failed, fix it and apply that class again on its own. The classes that applied stay applied.

`SafePatch` throws `ArgumentNullException` only for a `null` Harmony instance; a `null` list of classes is treated as empty. Whether Harmony isolates a failing patch the same way in a running game is unverified, see [Status and known issues](../reference/status-and-known-issues.md).
