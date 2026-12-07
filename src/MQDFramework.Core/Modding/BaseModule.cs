using System;
using MQDFramework.Logging;

namespace MQDFramework.Modding
{
    /// <summary>
    /// Base class for modules. Guards against double load/unload and keeps <see cref="IsLoaded"/> consistent
    /// when <see cref="OnLoad"/> or <see cref="OnUnload"/> throw. Not thread-safe: use from the main thread only.
    /// </summary>
    public abstract class BaseModule : IModule
    {
        private readonly ILog _log;

        /// <summary>Creates the module.</summary>
        /// <param name="log">Log to report to; <c>null</c> discards messages.</param>
        protected BaseModule(ILog log = null)
        {
            _log = log ?? NullLog.Instance;
        }

        /// <inheritdoc />
        public abstract string ModuleName { get; }

        /// <inheritdoc />
        public bool IsLoaded { get; private set; }

        /// <summary>Loads the module. Loading an already-loaded module logs a warning and does nothing.</summary>
        /// <param name="ctx">Patch scope for this module.</param>
        public virtual void Load(IPatchContext ctx)
        {
            if (IsLoaded)
            {
                _log.Warn($"Module '{ModuleName}' is already loaded; ignoring Load.");
                return;
            }

            try
            {
                OnLoad(ctx);
            }
            catch (Exception ex)
            {
                _log.Error($"Module '{ModuleName}' failed to load: {ex}");
                throw;
            }

            IsLoaded = true;
        }

        /// <summary>
        /// Unloads the module. Unloading a module that is not loaded logs a warning and does nothing.
        /// The module is marked unloaded before <see cref="OnUnload"/> runs, so a throwing unload still leaves it unloaded.
        /// </summary>
        /// <param name="ctx">Patch scope for this module.</param>
        public virtual void Unload(IPatchContext ctx)
        {
            if (!IsLoaded)
            {
                _log.Warn($"Module '{ModuleName}' is not loaded; ignoring Unload.");
                return;
            }

            IsLoaded = false;
            try
            {
                OnUnload(ctx);
            }
            catch (Exception ex)
            {
                _log.Error($"Module '{ModuleName}' failed to unload: {ex}");
                throw;
            }
        }

        /// <summary>Applies the module's patches and state.</summary>
        /// <param name="ctx">Patch scope for this module.</param>
        protected abstract void OnLoad(IPatchContext ctx);

        /// <summary>Reverts the module's patches and state.</summary>
        /// <param name="ctx">Patch scope for this module.</param>
        protected abstract void OnUnload(IPatchContext ctx);
    }
}
