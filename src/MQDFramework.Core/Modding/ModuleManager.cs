using System;
using System.Collections.Generic;
using System.Linq;
using MQDFramework.Logging;

namespace MQDFramework.Modding
{
    /// <summary>
    /// Registry of the modules belonging to one mod. Creates one patch context per module (lazily, on first load)
    /// and reuses it across unload/reload. Not thread-safe: use from the main thread only.
    /// </summary>
    public sealed class ModuleManager
    {
        private readonly string _modId;
        private readonly IPatchContextFactory _factory;
        private readonly ILog _log;
        private readonly Dictionary<string, IModule> _modules = new Dictionary<string, IModule>();
        private readonly Dictionary<string, IPatchContext> _contexts = new Dictionary<string, IPatchContext>();

        /// <summary>Creates a manager for one mod.</summary>
        /// <param name="modId">Mod identifier (the mod GUID); prefixes each module's patch context id.</param>
        /// <param name="factory">Creates the patch context for each module.</param>
        /// <param name="log">Log to report to; <c>null</c> discards messages.</param>
        public ModuleManager(string modId, IPatchContextFactory factory, ILog log)
        {
            _modId = modId ?? throw new ArgumentNullException(nameof(modId));
            _factory = factory ?? throw new ArgumentNullException(nameof(factory));
            _log = log ?? NullLog.Instance;
        }

        /// <summary>
        /// Tells whether this manager was removed from its <see cref="ModManager"/> by <see cref="ModManager.UnregisterMod"/> or
        /// <see cref="ModManager.RegisterOrReplace"/>. A detached manager refuses <see cref="RegisterModule"/> and
        /// <see cref="LoadModule"/> with a logged warning (it never throws), while <see cref="UnloadModule"/>,
        /// <see cref="UnloadAll"/> and <see cref="Clear"/> keep working so cleanup is never blocked.
        /// </summary>
        public bool IsDetached { get; internal set; }

        /// <summary>
        /// Registers a module. A module whose name is already registered is rejected with a warning. On a
        /// <see cref="IsDetached"/> manager nothing is registered and a warning is logged.
        /// </summary>
        /// <param name="m">The module to register.</param>
        public void RegisterModule(IModule m)
        {
            if (m == null)
            {
                throw new ArgumentNullException(nameof(m));
            }

            if (IsDetached)
            {
                _log.Warn($"Module '{m.ModuleName}' was not registered: the manager for '{_modId}' is detached from the mod manager.");
                return;
            }

            if (_modules.ContainsKey(m.ModuleName))
            {
                _log.Warn($"Module '{m.ModuleName}' is already registered for '{_modId}'; keeping the first registration.");
                return;
            }

            _modules.Add(m.ModuleName, m);
        }

        /// <summary>Loads a module by name. An exception thrown by the module's own load propagates to the caller.</summary>
        /// <param name="name">Module name.</param>
        /// <returns>
        /// <c>false</c> if the manager is <see cref="IsDetached"/> (warning logged), the module is unknown (error logged) or
        /// already loaded (warning logged); otherwise <c>true</c>.
        /// </returns>
        public bool LoadModule(string name)
        {
            if (IsDetached)
            {
                _log.Warn($"Module '{name}' was not loaded: the manager for '{_modId}' is detached from the mod manager.");
                return false;
            }

            if (name == null || !_modules.TryGetValue(name, out var module))
            {
                _log.Error($"Cannot load unknown module '{name}' for '{_modId}'.");
                return false;
            }

            if (module.IsLoaded)
            {
                _log.Warn($"Module '{name}' for '{_modId}' is already loaded.");
                return false;
            }

            module.Load(GetContext(name));
            return true;
        }

        /// <summary>Unloads a module by name. An exception thrown by the module's own unload propagates to the caller.</summary>
        /// <param name="name">Module name.</param>
        /// <returns><c>false</c> if the module is unknown or not loaded; otherwise <c>true</c>.</returns>
        public bool UnloadModule(string name)
        {
            if (name == null || !_modules.TryGetValue(name, out var module) || !module.IsLoaded)
            {
                return false;
            }

            module.Unload(GetContext(name));
            return true;
        }

        /// <summary>Tells whether a module is registered and currently loaded.</summary>
        /// <param name="name">Module name.</param>
        /// <returns><c>true</c> if loaded.</returns>
        public bool IsModuleLoaded(string name)
        {
            return name != null && _modules.TryGetValue(name, out var module) && module.IsLoaded;
        }

        /// <summary>Names of all registered modules.</summary>
        /// <returns>A snapshot of the names.</returns>
        public IEnumerable<string> GetAllModuleNames()
        {
            return _modules.Keys.ToList();
        }

        /// <summary>Names of the registered modules that are currently loaded.</summary>
        /// <returns>A snapshot of the names.</returns>
        public IEnumerable<string> GetLoadedModuleNames()
        {
            return _modules.Where(kv => kv.Value.IsLoaded).Select(kv => kv.Key).ToList();
        }

        /// <summary>
        /// Unloads every loaded module. A module that throws while unloading is logged as an error and does not
        /// stop the others; no exception escapes.
        /// </summary>
        public void UnloadAll()
        {
            foreach (var name in GetLoadedModuleNames())
            {
                try
                {
                    UnloadModule(name);
                }
                catch (Exception ex)
                {
                    _log.Error($"Module '{name}' for '{_modId}' threw while unloading: {ex}");
                }
            }
        }

        /// <summary>Drops all registrations and cached contexts without unloading anything. Call <see cref="UnloadAll"/> first to unload.</summary>
        public void Clear()
        {
            _modules.Clear();
            _contexts.Clear();
        }

        private IPatchContext GetContext(string moduleName)
        {
            if (!_contexts.TryGetValue(moduleName, out var ctx))
            {
                ctx = _factory.Create($"{_modId}.{moduleName}");
                _contexts.Add(moduleName, ctx);
            }

            return ctx;
        }
    }
}
