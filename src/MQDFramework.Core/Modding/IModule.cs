namespace MQDFramework.Modding
{
    /// <summary>A unit of mod functionality with an explicit load/unload lifecycle.</summary>
    public interface IModule
    {
        /// <summary>Human-readable, unique module name.</summary>
        string ModuleName { get; }

        /// <summary>Whether the module is currently loaded.</summary>
        bool IsLoaded { get; }

        /// <summary>Loads the module.</summary>
        /// <param name="ctx">Patch scope for this module.</param>
        void Load(IPatchContext ctx);

        /// <summary>Unloads the module.</summary>
        /// <param name="ctx">Patch scope for this module.</param>
        void Unload(IPatchContext ctx);
    }
}
