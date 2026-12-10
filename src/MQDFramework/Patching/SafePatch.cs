using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MQDFramework.Diagnostics;
using MQDFramework.Logging;

namespace MQDFramework.Patching
{
    /// <summary>Applies Harmony patch classes one at a time so a single bad patch cannot stop the rest.</summary>
    public static class SafePatch
    {
        /// <summary>
        /// Applies each patch class with <c>harmony.CreateClassProcessor(type).Patch()</c>. A failure is logged at
        /// Error level and recorded in the report; the remaining types are still applied. One Info summary line
        /// (<c>Applied X/Y patches, Z failed</c>) is logged at the end.
        /// </summary>
        /// <remarks>
        /// A class that itself carries no <c>[HarmonyPatch]</c> attribute is reported as failed: Harmony applies a
        /// class only through its class-level attribute, so a class with <c>[HarmonyPatch]</c> on its methods alone
        /// is not applied. A class that applies without patching any method (for example because
        /// <c>[HarmonyPrepare]</c> returned false) counts as applied, but a Warning is logged and
        /// <see cref="PatchResult.Error"/> carries a note. If a class fails after some of its patches were already
        /// applied, the methods that this Harmony instance newly patched are unpatched again. A method that cannot
        /// be unpatched does not stop the others: the rollback continues and the error text lists the methods it
        /// could not undo. Patches that were added to a method this instance had already patched cannot be told
        /// apart and may stay.
        /// </remarks>
        /// <param name="harmony">The Harmony instance to patch with.</param>
        /// <param name="patchTypes">The classes carrying Harmony patch attributes; <c>null</c> is treated as empty.</param>
        /// <param name="log">Optional log; may be <c>null</c>.</param>
        /// <returns>A report with one result per type, in order.</returns>
        public static PatchReport Apply(Harmony harmony, IEnumerable<Type> patchTypes, ILog log)
        {
            if (harmony == null)
            {
                throw new ArgumentNullException(nameof(harmony));
            }

            var report = new PatchReport();
            if (patchTypes != null)
            {
                foreach (var type in patchTypes)
                {
                    report.Add(ApplyOne(harmony, type, log));
                }
            }

            var total = report.AppliedCount + report.FailedCount;
            log.Info($"Applied {report.AppliedCount}/{total} patches, {report.FailedCount} failed");
            return report;
        }

        private static PatchResult ApplyOne(Harmony harmony, Type type, ILog log)
        {
            var name = type == null ? "(null type)" : (type.FullName ?? type.Name);
            HashSet<MethodBase> before = null;
            try
            {
                if (type == null)
                {
                    throw new ArgumentNullException(nameof(type), "A patch type is null.");
                }

                before = Snapshot(harmony);
                var patched = harmony.CreateClassProcessor(type).Patch();
                if (patched == null)
                {
                    var msg = "the class has no class-level [HarmonyPatch] attribute, so Harmony found nothing to apply";
                    log.Error($"Patch '{name}' failed: {msg}");
                    return new PatchResult(name, false, msg);
                }

                if (patched.Count == 0)
                {
                    var note = "no methods were patched";
                    log.Warn($"Patch '{name}' applied, but {note}.");
                    return new PatchResult(name, true, note);
                }

                return new PatchResult(name, true);
            }
            catch (Exception ex)
            {
                var message = Describe(ex);
                var rollback = before == null ? string.Empty : Rollback(harmony, before, name, log);
                log.Error($"Patch '{name}' failed: {ex}{rollback}");
                return new PatchResult(name, false, message + rollback);
            }
        }

        private static string Describe(Exception ex)
        {
            var inner = ex.InnerException;
            return inner == null ? ex.Message : ex.Message + ": " + inner.Message;
        }

        private static HashSet<MethodBase> Snapshot(Harmony harmony)
        {
            var set = new HashSet<MethodBase>();
            foreach (var method in harmony.GetPatchedMethods())
            {
                set.Add(method);
            }

            return set;
        }

        // Never throws: undoes what a failed class applied so a failure does not leave half a class live.
        private static string Rollback(Harmony harmony, HashSet<MethodBase> before, string name, ILog log)
        {
            try
            {
                var undone = 0;
                var failed = new List<string>();
                foreach (var method in Snapshot(harmony))
                {
                    if (before.Contains(method))
                    {
                        continue;
                    }

                    try
                    {
                        harmony.Unpatch(method, HarmonyPatchType.All, harmony.Id);
                        undone++;
                    }
                    catch (Exception ex)
                    {
                        // Keep going: one stuck method must not leave the rest of the class patched.
                        var methodName = (method.DeclaringType == null ? string.Empty : method.DeclaringType.FullName + ".") + method.Name;
                        failed.Add(methodName);
                        log.Error($"Rollback of patch '{name}' could not unpatch '{methodName}': {ex}");
                    }
                }

                if (failed.Count > 0)
                {
                    var done = undone == 0 ? string.Empty : $"rolled back {undone}, ";
                    return $" ({done}rollback failed for {failed.Count} method(s): {string.Join(", ", failed)}; class may be partially applied)";
                }

                return undone == 0 ? string.Empty : $" (rolled back {undone} partially applied method(s))";
            }
            catch (Exception ex)
            {
                log.Error($"Rollback of patch '{name}' failed: {ex}");
                return " (rollback failed; class may be partially applied)";
            }
        }
    }
}
