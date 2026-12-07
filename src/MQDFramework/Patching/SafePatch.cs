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
                    var name = type == null ? "(null type)" : (type.FullName ?? type.Name);
                    try
                    {
                        if (type == null)
                        {
                            throw new ArgumentNullException(nameof(patchTypes), "A patch type is null.");
                        }

                        harmony.CreateClassProcessor(type).Patch();
                        report.Add(new PatchResult(name, true));
                    }
                    catch (Exception ex)
                    {
                        report.Add(new PatchResult(name, false, ex.Message));
                        log.Error($"Patch '{name}' failed: {ex}");
                    }
                }
            }

            var total = report.AppliedCount + report.FailedCount;
            log.Info($"Applied {report.AppliedCount}/{total} patches, {report.FailedCount} failed");
            return report;
        }
    }
}
