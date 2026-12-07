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

        /// <summary>
        /// Mod GUID. <see cref="ModManager.RegisterMod"/> also uses it as the patch context id prefix of the mod's modules;
        /// <see cref="ModManager.RegisterOrReplace"/> can use a different prefix.
        /// </summary>
        public string ModGuid { get; }

        /// <summary>The mod's module registry.</summary>
        public ModuleManager Modules { get; }
    }

    /// <summary>Outcome of <see cref="ModManager.RegisterOrReplace"/>.</summary>
    public enum ModRegistration
    {
        /// <summary>The name was free; a new entry was created.</summary>
        Registered,

        /// <summary>An entry with the same name and GUID was unloaded and replaced by a fresh one.</summary>
        Replaced,

        /// <summary>The name belongs to a mod with a different GUID; nothing was registered.</summary>
        NameTaken,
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

        /// <summary>
        /// Registers a mod, replacing an existing registration of the same name only when it has the same GUID
        /// (a newer build of the same mod after a hot reload).
        /// </summary>
        /// <remarks>
        /// <para>
        /// When the name is free, a new entry is created and <see cref="ModRegistration.Registered"/> is returned.
        /// When the name belongs to an entry with the same GUID (ordinal comparison), that entry's loaded modules are
        /// unloaded (failures are logged, not thrown), the entry is removed, a fresh entry with an empty
        /// <see cref="ModuleManager"/> takes its place and <see cref="ModRegistration.Replaced"/> is returned. The old
        /// <see cref="ModuleManager"/> keeps working but is no longer listed, so a later <see cref="ModuleManager.UnloadAll"/>
        /// on it does nothing for the modules unloaded here.
        /// </para>
        /// <para>
        /// When the name belongs to a mod with a different GUID, nothing changes, <paramref name="modules"/> is
        /// <c>null</c> and <see cref="ModRegistration.NameTaken"/> is returned; nothing is logged, the caller reports it.
        /// </para>
        /// </remarks>
        /// <param name="modName">Unique mod name.</param>
        /// <param name="modGuid">Mod GUID; identifies the mod across builds.</param>
        /// <param name="patchIdPrefix">
        /// Prefix of the patch context ids of the new entry's modules (<c>{patchIdPrefix}.{moduleName}</c>), for example
        /// the GUID plus a per-build number so two builds never share a patch id; <c>null</c> uses <paramref name="modGuid"/>.
        /// </param>
        /// <param name="modules">The new entry's module manager, or <c>null</c> when the name is taken.</param>
        /// <returns>What happened.</returns>
        public ModRegistration RegisterOrReplace(string modName, string modGuid, string patchIdPrefix, out ModuleManager modules)
        {
            if (modName == null)
            {
                throw new ArgumentNullException(nameof(modName));
            }

            if (modGuid == null)
            {
                throw new ArgumentNullException(nameof(modGuid));
            }

            var result = ModRegistration.Registered;
            if (_mods.TryGetValue(modName, out var existing))
            {
                if (!string.Equals(existing.ModGuid, modGuid, StringComparison.Ordinal))
                {
                    modules = null;
                    return ModRegistration.NameTaken;
                }

                existing.Modules.UnloadAll();
                _mods.Remove(modName);
                result = ModRegistration.Replaced;
            }

            modules = new ModuleManager(patchIdPrefix ?? modGuid, _factory, _log);
            _mods.Add(modName, new ModEntry(modName, modGuid, modules));
            return result;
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
