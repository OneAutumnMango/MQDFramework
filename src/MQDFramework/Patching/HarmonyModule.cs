using System;
using HarmonyLib;
using MQDFramework.Logging;
using MQDFramework.Modding;

namespace MQDFramework
{
    /// <summary>A module whose load and unload apply and remove Harmony patches.</summary>
    public abstract class HarmonyModule : BaseModule
    {
        /// <summary>Initializes the module.</summary>
        /// <param name="log">Optional log for lifecycle messages.</param>
        protected HarmonyModule(ILog log = null)
            : base(log)
        {
        }

        /// <summary>Applies this module's patches.</summary>
        /// <param name="harmony">The Harmony instance of this module's patch context.</param>
        protected abstract void ApplyPatches(Harmony harmony);

        /// <summary>Removes this module's patches. The default unpatches everything this Harmony instance patched.</summary>
        /// <param name="harmony">The Harmony instance of this module's patch context.</param>
        protected virtual void RemovePatches(Harmony harmony)
        {
            harmony.UnpatchSelf();
        }

        /// <summary>
        /// Applies the patches. If <see cref="ApplyPatches"/> throws partway, <see cref="RemovePatches"/> is called to
        /// remove what was already applied (a failure there is ignored) and the original exception is rethrown, so the
        /// module stays unloaded with no patches left behind.
        /// </summary>
        /// <param name="ctx">This module's patch context; must be a <see cref="HarmonyPatchContext"/>.</param>
        protected override void OnLoad(IPatchContext ctx)
        {
            var harmony = GetHarmony(ctx);
            try
            {
                ApplyPatches(harmony);
            }
            catch
            {
                try
                {
                    RemovePatches(harmony);
                }
                catch
                {
                    // The original failure is the one that matters; it is rethrown below.
                }

                throw;
            }
        }

        /// <inheritdoc />
        protected override void OnUnload(IPatchContext ctx)
        {
            RemovePatches(GetHarmony(ctx));
        }

        private Harmony GetHarmony(IPatchContext ctx)
        {
            var hctx = ctx as HarmonyPatchContext;
            if (hctx == null)
            {
                throw new InvalidOperationException(
                    $"Module '{ModuleName}' needs a {nameof(HarmonyPatchContext)} but got '{(ctx == null ? "null" : ctx.GetType().Name)}'.");
            }

            return hctx.Harmony;
        }
    }
}
