namespace MQDFramework.Modding
{
    /// <summary>A scoped handle through which a module applies and later reverts its patches.</summary>
    public interface IPatchContext
    {
        /// <summary>Identifier of the patch scope (typically the module name).</summary>
        string Id { get; }
    }

    /// <summary>Creates <see cref="IPatchContext"/> instances; implemented by the host layer.</summary>
    public interface IPatchContextFactory
    {
        /// <summary>Creates a new patch scope.</summary>
        /// <param name="id">Identifier of the scope.</param>
        /// <returns>The new context.</returns>
        IPatchContext Create(string id);
    }
}
