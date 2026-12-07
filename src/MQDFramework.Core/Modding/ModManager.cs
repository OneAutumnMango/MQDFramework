using System;
using System.Collections.Generic;
using System.Linq;
using MQDFramework.Logging;

namespace MQDFramework.Modding
{
    /// <summary>A registered mod and its module registry.</summary>
    public sealed class ModEntry
    {
        /// <summary>Creates an entry.</summary>
        /// <param name="modName">Unique mod name.</param>
        /// <param name="modGuid">Mod GUID.</param>
        /// <param name="modules">The mod's module registry.</param>
        public ModEntry(string modName, string modGuid, ModuleManager modules)
        {
            ModName = modName;
            ModGuid = modGuid;
            Modules = modules;
        }

        /// <summary>Unique mod name.</summary>
        public string ModName { get; }

        /// <summary>Mod GUID; used as the patch context id prefix for the mod's modules.</summary>
        public string ModGuid { get; }

        /// <summary>The mod's module registry.</summary>
        public ModuleManager Modules { get; }
    }

    /// <summary>Global registry of mods, each with its own <see cref="ModuleManager"/>. Not thread-safe: use from the main thread only.</summary>
    public sealed class ModManager
    {
        private readonly IPatchContextFactory _factory;
        private readonly ILog _log;
        private readonly Dictionary<string, ModEntry> _mods = new Dictionary<string, ModEntry>();

        /// <summary>Creates the registry.</summary>
        /// <param name="factory">Creates patch contexts for every mod's modules.</param>
        /// <param name="log">Log to report to; <c>null</c> discards messages.</param>
        public ModManager(IPatchContextFactory factory, ILog log)
        {
            _factory = factory ?? throw new ArgumentNullException(nameof(factory));
            _log = log ?? NullLog.Instance;
        }

        /// <summary>Registers a mod. Registering a name that is already registered logs a warning and returns the existing manager.</summary>
        /// <param name="modName">Unique mod name.</param>
        /// <param name="modGuid">Mod GUID.</param>
        /// <returns>The mod's module manager.</returns>
        public ModuleManager RegisterMod(string modName, string modGuid)
        {
            if (modName == null)
            {
                throw new ArgumentNullException(nameof(modName));
            }

            if (_mods.TryGetValue(modName, out var existing))
            {
                _log.Warn($"Mod '{modName}' is already registered; returning the existing entry.");
                return existing.Modules;
            }

            var modules = new ModuleManager(modGuid, _factory, _log);
            _mods.Add(modName, new ModEntry(modName, modGuid, modules));
            return modules;
        }

        /// <summary>Unloads all of a mod's loaded modules (failures are logged, not thrown) and removes the mod.</summary>
        /// <param name="modName">Mod name.</param>
        /// <returns><c>false</c> if the mod was not registered; otherwise <c>true</c>.</returns>
        public bool UnregisterMod(string modName)
        {
            if (modName == null || !_mods.TryGetValue(modName, out var entry))
            {
                return false;
            }

            entry.Modules.UnloadAll();
            _mods.Remove(modName);
            return true;
        }

        /// <summary>Looks up a mod's module manager.</summary>
        /// <param name="modName">Mod name.</param>
        /// <param name="m">The manager, or <c>null</c> if the mod is unknown.</param>
        /// <returns><c>true</c> if the mod is registered.</returns>
        public bool TryGetModuleManager(string modName, out ModuleManager m)
        {
            if (modName != null && _mods.TryGetValue(modName, out var entry))
            {
                m = entry.Modules;
                return true;
            }

            m = null;
            return false;
        }

        /// <summary>Tells whether any registered mod has a loaded module with the given name.</summary>
        /// <param name="moduleName">Module name.</param>
        /// <returns><c>true</c> if some mod has it loaded.</returns>
        public bool IsModuleLoaded(string moduleName)
        {
            return _mods.Values.Any(e => e.Modules.IsModuleLoaded(moduleName));
        }

        /// <summary>All registered mods.</summary>
        /// <returns>A snapshot of the entries.</returns>
        public IEnumerable<ModEntry> GetAllMods()
        {
            return _mods.Values.ToList();
        }

        /// <summary>Drops all mods without unloading their modules. Unload first (<see cref="UnregisterMod"/>) if needed.</summary>
        public void Clear()
        {
            _mods.Clear();
        }
    }
}
