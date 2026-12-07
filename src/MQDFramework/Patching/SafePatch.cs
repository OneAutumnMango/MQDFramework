using System;
using System.Collections.Generic;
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
        /// A class without a <c>[HarmonyPatch]</c> annotation is reported as failed. A class that applies without
        /// patching any method (for example because <c>[HarmonyPrepare]</c> returned false) counts as applied, but
        /// a Warning is logged and <see cref="PatchResult.Error"/> carries a note. If a class fails after some of its
        /// patches were already applied, the methods that this Harmony instance newly patched are unpatched again;
        /// patches that were added to a method this instance had already patched cannot be told apart and may stay
        /// (the error text says when a rollback failed).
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
            HashSet<System.Reflection.MethodBase> before = null;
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
                    var msg = "not annotated with [HarmonyPatch]";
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

        private static HashSet<System.Reflection.MethodBase> Snapshot(Harmony harmony)
        {
            var set = new HashSet<System.Reflection.MethodBase>();
            foreach (var method in harmony.GetPatchedMethods())
            {
                set.Add(method);
            }

            return set;
        }

        // Never throws: undoes what a failed class applied so a failure does not leave half a class live.
        private static string Rollback(Harmony harmony, HashSet<System.Reflection.MethodBase> before, string name, ILog log)
        {
            try
            {
                var undone = 0;
                foreach (var method in Snapshot(harmony))
                {
                    if (!before.Contains(method))
                    {
                        harmony.Unpatch(method, HarmonyPatchType.All, harmony.Id);
                        undone++;
                    }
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
