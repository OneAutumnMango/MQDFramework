---
title: Apply a patch safely
---

# Apply a patch safely

Apply Harmony patch classes one at a time with <xref:MQDFramework.Patching.SafePatch>, so that one bad patch cannot stop the others, and read the report of what happened.

## Prerequisites

- A mod project that references `MQDFramework.dll` and Harmony (see [Write your first mod from scratch](../tutorials/first-mod.md)).
- One or more patch classes, each annotated with `[HarmonyPatch]`.
- A `Harmony` instance to patch with. Inside a module, `ApplyPatches` receives one (see [Write a module](write-a-module.md)).
- Optionally an <xref:MQDFramework.Logging.ILog>; the `log` argument may be `null`.

## Steps

1. Put each independent patch in its own class, because `SafePatch` applies, and rolls back, a whole class at a time. Put `[HarmonyPatch]` on the class itself: a class with the attribute only on its methods is reported as failed.
2. Add `using HarmonyLib;`, `using MQDFramework.Patching;`, `using MQDFramework.Diagnostics;` and `using MQDFramework.Logging;` to the file.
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

`_log` stands for an `ILog` field of your own module, the same one you pass to the base constructor; `BaseModule`'s own log field is private.

Inside a <xref:MQDFramework.HarmonyModule> you can skip the log field: `ApplyPatchClasses(harmony, typeof(MyPatches), typeof(OtherPatches))` calls `SafePatch.Apply` with the log you passed to the module's constructor and returns the same report. It does not throw for a failed class; throw from `ApplyPatches` yourself if the module cannot work without every class, and the module then removes what was applied.

```csharp
protected override void ApplyPatches(Harmony harmony)
{
    PatchReport report = ApplyPatchClasses(harmony, typeof(MyPatches), typeof(OtherPatches));
    if (report.FailedCount > 0)
    {
        throw new InvalidOperationException("Some patches failed; see the log.");
    }
}
```

4. Read the returned <xref:MQDFramework.Diagnostics.PatchReport>. It has one <xref:MQDFramework.Diagnostics.PatchResult> per class, in the order you passed them. Check `Applied`, and read `Error` for the reason. All fields, including the note an applied class can carry, are in [Diagnostics formats](../reference/diagnostics-formats.md).
5. Read the log. Each failed class logs an error with its reason, and one summary line closes the call. The outcome of every situation, the exact log texts and what a rollback does are in [Diagnostics formats](../reference/diagnostics-formats.md).
6. If a class failed, fix it and rebuild the mod. Run it in the game again to see the new report.

Check M10 ran this in one game: the failing patch was reported and the good patch still applied; see [Status and known issues](../reference/status-and-known-issues.md).

## Next steps

- Wrap patches in a module that loads and unloads them: [Write a module](write-a-module.md).
- Look up every outcome and log text: [Diagnostics formats](../reference/diagnostics-formats.md).
