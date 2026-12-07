using HarmonyLib;
using MQDFramework.Modding;

namespace MQDFramework
{
    /// <summary>A patch context backed by a Harmony instance.</summary>
    public sealed class HarmonyPatchContext : IPatchContext
    {
        /// <summary>Creates a context.</summary>
        /// <param name="id">The Harmony id.</param>
        /// <param name="harmony">The Harmony instance owning the patches of this context.</param>
        public HarmonyPatchContext(string id, Harmony harmony)
        {
            Id = id;
            Harmony = harmony;
        }

        /// <inheritdoc />
        public string Id { get; }

        /// <summary>Gets the Harmony instance for this context.</summary>
        public Harmony Harmony { get; }
    }

    /// <summary>Creates <see cref="HarmonyPatchContext"/> instances.</summary>
    public sealed class HarmonyPatchContextFactory : IPatchContextFactory
    {
        /// <inheritdoc />
        public IPatchContext Create(string id)
        {
            return new HarmonyPatchContext(id, new Harmony(id));
        }
    }
}
