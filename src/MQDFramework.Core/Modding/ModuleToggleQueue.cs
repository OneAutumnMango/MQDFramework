using System;
using System.Collections.Generic;
using MQDFramework.Logging;

namespace MQDFramework.Modding
{
    /// <summary>
    /// Collects module load/unload requests (for example from UI buttons) so they can be applied later at a safe
    /// point, one batch at a time. Per module only the latest request is kept, in the order the modules were first
    /// requested. Safe to call <see cref="Request"/> from any thread; <see cref="Drain"/> applies the requests on
    /// the calling thread.
    /// </summary>
    public sealed class ModuleToggleQueue
    {
        private readonly object _gate = new object();
        private List<Entry> _entries = new List<Entry>();

        /// <summary>Number of requests waiting to be applied (at most one per mod and module).</summary>
        public int Pending
        {
            get
            {
                lock (_gate)
                {
                    return _entries.Count;
                }
            }
        }

        /// <summary>
        /// Queues a request to load or unload a module. A request for a module that already has one waiting replaces
        /// the earlier request but keeps its position in the queue.
        /// </summary>
        /// <param name="modName">Name of the mod that owns the module.</param>
        /// <param name="moduleName">Name of the module.</param>
        /// <param name="load"><c>true</c> to load the module, <c>false</c> to unload it.</param>
        public void Request(string modName, string moduleName, bool load)
        {
            lock (_gate)
            {
                foreach (var entry in _entries)
                {
                    if (string.Equals(entry.ModName, modName, StringComparison.Ordinal)
                        && string.Equals(entry.ModuleName, moduleName, StringComparison.Ordinal))
                    {
                        entry.Load = load;
                        return;
                    }
                }

                _entries.Add(new Entry { ModName = modName, ModuleName = moduleName, Load = load });
            }
        }

        /// <summary>
        /// Applies and removes all waiting requests in order. A request for an unknown mod or module, one that changes
        /// nothing (for example loading a loaded module) and one whose module throws is logged and skipped; the rest
        /// still run. Each failed request adds one line to <paramref name="log"/> from this method; a load that the
        /// <see cref="ModuleManager"/> refuses is already logged by it, so no second line is added for it. Requests added while draining wait for the next call. Never throws, even if the log does.
        /// </summary>
        /// <param name="mods">The registry to apply the requests to.</param>
        /// <param name="log">Log for skipped and failed requests; <c>null</c> discards messages.</param>
        /// <returns>The number of requests that changed a module's state.</returns>
        public int Drain(ModManager mods, ILog log)
        {
            List<Entry> batch;
            lock (_gate)
            {
                batch = _entries;
                _entries = new List<Entry>();
            }

            var applied = 0;
            log = log ?? NullLog.Instance;
            foreach (var entry in batch)
            {
                var verb = entry.Load ? "load" : "unload";
                try
                {
                    if (mods == null || !mods.TryGetModuleManager(entry.ModName, out var manager))
                    {
                        Report(log, LogLevel.Warning, $"Cannot {verb} module '{entry.ModuleName}': mod '{entry.ModName}' is not registered.");
                        continue;
                    }

                    var changed = entry.Load ? manager.LoadModule(entry.ModuleName) : manager.UnloadModule(entry.ModuleName);
                    if (changed)
                    {
                        applied++;
                    }
                    else if (!entry.Load)
                    {
                        // ModuleManager.LoadModule logs its own reason when it returns false (unknown module, already
                        // loaded, detached manager), so only an unload that did nothing needs a line here.
                        Report(log, LogLevel.Warning, $"Did not unload module '{entry.ModuleName}' of mod '{entry.ModName}': it is unknown or not loaded.");
                    }
                }
                catch (Exception ex)
                {
                    // The module already logged its own stack trace; one short line names the request.
                    Report(log, LogLevel.Error, $"Failed to {verb} module '{entry.ModuleName}' of mod '{entry.ModName}': {ex.GetType().Name}: {ex.Message}");
                }
            }

            return applied;
        }

        // A log that throws must not escape Drain: the failure is dropped, the remaining requests still run.
        private static void Report(ILog log, LogLevel level, string message)
        {
            try
            {
                log.Log(level, message);
            }
            catch
            {
                // Deliberately ignored: reporting a problem must never raise another one.
            }
        }

        private sealed class Entry
        {
            public string ModName;
            public string ModuleName;
            public bool Load;
        }
    }
}
