using System;
using System.Collections.Generic;
using System.Threading;
using BepInEx;
using HarmonyLib;
using MQDFramework.Assets;
using MQDFramework.Content;
using MQDFramework.Modding;
using MQDFramework.UI;
using UnityEngine;

namespace MQDFramework.Reload
{
    /// <summary>
    /// Base class for mods that BepInEx ScriptEngine can reload at runtime. When ScriptEngine destroys the plugin,
    /// everything created through this class is cleaned up: modules are unloaded, Harmony patches removed, owned
    /// game objects destroyed, asset bundles unloaded and the content ids, overlay and mod registrations removed. The new build then registers again
    /// from its own <c>Awake</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Cleanup runs from this class's private <c>OnDestroy</c> and also from a small hidden component that is added to
    /// the plugin's game object the first time <see cref="RegisterMod"/>, <see cref="RegisterContent"/>, <see cref="Modules"/>,
    /// <see cref="Harmony"/>, <see cref="Bundles"/> or <see cref="CreateOwnedObject"/> is used. A derived class that declares its own <c>OnDestroy</c> (which hides this
    /// one, because Unity calls only the most derived method) therefore does not disable cleanup; the cleanup runs at
    /// most once. Prefer <see cref="OnBeforeCleanup"/> for work that must happen before the framework cleans up.
    /// </para>
    /// <para>
    /// The mod and overlay registrations are removed only if they still belong to this instance, so a name clash with
    /// another mod can never remove or replace that mod's entries. If the name is still registered by an older build of
    /// the same plugin (same GUID) whose destruction has not run yet, the new build takes the registrations over: the old
    /// build's modules are unloaded and its entries replaced (the overlay section keeps its expanded and enabled state),
    /// and the old build's later cleanup leaves the new entries alone. Each instance gets its own generation number from
    /// a counter in the framework assembly: module patch contexts use the id <c>{guid}#{generation}.{moduleName}</c> and
    /// the <see cref="Harmony"/> instance <c>{guid}.{generation}</c>, so two builds never share a Harmony id. Reloading is
    /// therefore safe whether ScriptEngine destroys the old plugin before or after it adds the new one.
    /// </para>
    /// <para>
    /// State kept outside this class (a mod's own statics, third-party event subscriptions) is not cleaned up
    /// automatically. The framework assemblies themselves stay in <c>BepInEx/plugins</c> and are not reloaded.
    /// </para>
    /// </remarks>
    public abstract class ReloadableMod : BaseUnityPlugin
    {
        // Both statics live in the framework assembly, which ScriptEngine never reloads, so they survive mod reloads.
        private static readonly Dictionary<string, ReloadableMod> OverlayOwners = new Dictionary<string, ReloadableMod>(StringComparer.Ordinal);
        private static int _generationCounter;

        private readonly List<GameObject> _ownedObjects = new List<GameObject>();
        private readonly int _generation = Interlocked.Increment(ref _generationCounter);
        private ModuleManager _modules;
        private Harmony _harmony;
        private BundleLoader _bundles;
        private string _registeredModName;

        // What this instance actually registered. Cleanup removes a registration only if the registry still
        // holds exactly this object, so entries owned by another mod (or a newer generation) are never touched.
        private ModuleManager _ourManager;
        private Action _ourDraw;
        private string _ourGuid;
        private bool _cleanedUp;
        private bool _sentinelAdded;
        private bool _sentinelWarned;

        /// <summary>
        /// Gets the module registry of this mod. After <see cref="RegisterMod"/> it is the one held by the framework's
        /// <c>ModManager</c>; if the framework is unavailable, or the property is used before <see cref="RegisterMod"/>
        /// has been called, it is a standalone registry that is still unloaded on destroy. Never null.
        /// </summary>
        protected ModuleManager Modules
        {
            get
            {
                EnsureCleanupSentinel();
                if (_modules == null)
                {
                    _modules = CreateStandaloneModules();
                }

                return _modules;
            }
        }

        /// <summary>
        /// Gets the Harmony instance of this plugin, created on first use. Its id is the plugin GUID plus a per-instance
        /// generation number (<c>{guid}.{generation}</c>), so a late <c>UnpatchSelf</c> of an old generation can never
        /// remove the patches of a new one. Patches made with it are removed on destroy.
        /// </summary>
        protected Harmony Harmony
        {
            get
            {
                EnsureCleanupSentinel();
                if (_harmony == null)
                {
                    _harmony = new Harmony(PluginGuid + "." + Generation);
                }

                return _harmony;
            }
        }

        /// <summary>
        /// Gets the asset bundle loader of this plugin, created on first use. Every bundle loaded through it is unloaded
        /// (with <c>Unload(true)</c>, which also destroys the assets loaded from it) when this plugin is destroyed, after
        /// the owned objects have been passed to Destroy (Unity removes them at the end of the frame) and before the
        /// content ids are removed. Never null. Loading bundles has not been verified in a real game yet.
        /// </summary>
        protected BundleLoader Bundles
        {
            get
            {
                EnsureCleanupSentinel();
                if (_bundles == null)
                {
                    _bundles = new BundleLoader(PluginGuid, Generation, new BepInExLogAdapter(Logger));
                }

                return _bundles;
            }
        }

        // Unique per instance for the whole game session, assigned when the instance is created, so a higher
        // generation always means a later-created build.
        private int Generation
        {
            get { return _generation; }
        }

        // Prefix of this instance's module patch context ids; differs between generations of the same plugin.
        private string PatchIdPrefix
        {
            get { return PluginGuid + "#" + Generation; }
        }

        private string PluginGuid
        {
            get
            {
                var guid = Info?.Metadata?.GUID;
                return string.IsNullOrEmpty(guid) ? GetType().FullName : guid;
            }
        }

        /// <summary>
        /// Registers this mod with the framework (<c>FrameworkPlugin.Mods</c> using the plugin GUID, and the overlay
        /// registry). Problems are logged and never thrown. A second successful call in the same plugin logs a warning and
        /// is ignored. If the name is already used by another mod nothing is registered and an error is logged; the call
        /// may then be retried with another name. If the name is still registered by an older build of this plugin (same
        /// GUID) that has not been destroyed yet, its registrations are taken over and its modules unloaded.
        /// </summary>
        /// <param name="name">Unique mod name shown in the overlay.</param>
        /// <param name="description">Short description shown in the overlay.</param>
        /// <param name="drawUI">Callback that draws the mod's controls inside the overlay.</param>
        /// <param name="priority">Overlay sort order; lower values are listed first.</param>
        protected void RegisterMod(string name, string description, Action drawUI, int priority = 100)
        {
            try
            {
                if (_registeredModName != null)
                {
                    Logger.LogWarning($"RegisterMod was already called for '{_registeredModName}'; ignoring the call for '{name}'.");
                    return;
                }

                if (string.IsNullOrEmpty(name))
                {
                    Logger.LogError("RegisterMod needs a non-empty name; nothing was registered.");
                    return;
                }

                if (drawUI == null)
                {
                    Logger.LogError($"RegisterMod for '{name}' needs a draw callback; nothing was registered.");
                    return;
                }

                EnsureCleanupSentinel();

                // The name is recorded only once it is ours, so a retry after a name clash is not refused as a repeat.
                if (RegisterWithModManager(name))
                {
                    _registeredModName = name;
                    RegisterWithUI(name, description, drawUI, priority);
                }
            }
            catch (Exception ex)
            {
                Logger.LogError($"RegisterMod failed: {ex}");
            }
        }

        /// <summary>
        /// Claims a content id for this mod in the framework's content registry (<c>FrameworkPlugin.Content</c>), so two
        /// mods cannot use the same id. The id is released when this plugin is destroyed. Problems are logged and never thrown.
        /// </summary>
        /// <remarks>
        /// Call it from <c>Awake</c> of the build. If an older build of this plugin (same GUID) still holds the id, this
        /// build takes it over and the old build's cleanup leaves it alone. Generations are assigned in the order the builds
        /// are created, so if a newer build already holds the id, an older build is refused (false, logged) and does not take
        /// it back. It is still best to register only from the build's own <c>Awake</c>.
        /// A build whose cleanup has already run registers nothing and returns false.
        /// </remarks>
        /// <param name="contentId">The content id, for example <c>weapon:sword</c>. Must not be null or empty.</param>
        /// <returns>
        /// True when this build now owns the id (new, already its own, or taken over from an older build). False when another
        /// mod owns it, a newer build of this plugin holds it, the id is invalid, cleanup already ran or the framework
        /// registry is unavailable; the reason is logged.
        /// </returns>
        protected bool RegisterContent(string contentId)
        {
            try
            {
                if (string.IsNullOrEmpty(contentId))
                {
                    Logger.LogError("RegisterContent needs a non-empty content id; nothing was registered.");
                    return false;
                }

                if (_cleanedUp)
                {
                    Logger.LogWarning($"RegisterContent ignored for '{contentId}': this build has already been cleaned up.");
                    return false;
                }

                var content = FrameworkPlugin.Content;
                if (content == null)
                {
                    Logger.LogError($"MQDFramework did not initialize (no content registry); content '{contentId}' is not registered.");
                    return false;
                }

                EnsureCleanupSentinel();

                switch (content.Register(contentId, PluginGuid, Generation))
                {
                    case ContentRegistration.OwnedByOther:
                        Logger.LogError($"content id already registered by another mod: {contentId}{DescribeOwner(content, contentId)}");
                        return false;
                    case ContentRegistration.HeldByNewerGeneration:
                        Logger.LogError($"content '{contentId}' is held by a newer build of this plugin; this older build did not take it back");
                        return false;
                    case ContentRegistration.Replaced:
                        Logger.LogInfo($"took over content '{contentId}' of an earlier build of this plugin.");
                        return true;
                    default:
                        return true;
                }
            }
            catch (Exception ex)
            {
                Logger.LogError($"RegisterContent failed for '{contentId}': {ex}");
                return false;
            }
        }

        // Names the current owner for an error message; never throws, so it cannot break the error path it belongs to.
        private static string DescribeOwner(ContentRegistry content, string contentId)
        {
            try
            {
                string owner;
                return content.TryGetOwner(contentId, out owner) ? $" (owner: {owner})" : string.Empty;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        /// <summary>Creates a game object that is destroyed when this plugin is destroyed.</summary>
        /// <param name="name">Name of the new game object.</param>
        /// <returns>The new game object.</returns>
        protected GameObject CreateOwnedObject(string name)
        {
            EnsureCleanupSentinel();
            var go = new GameObject(name);
            _ownedObjects.Add(go);
            return go;
        }

        /// <summary>Called first during cleanup, before modules are unloaded. Override to release resources the mod holds itself. Exceptions are logged.</summary>
        protected virtual void OnBeforeCleanup()
        {
        }

        // Returns false if registration must stop because the name belongs to another mod.
        private bool RegisterWithModManager(string name)
        {
            var mods = FrameworkPlugin.Mods;
            if (mods == null)
            {
                Logger.LogError($"MQDFramework did not initialize (no mod manager); '{name}' is not registered with it.");
                return true;
            }

            try
            {
                ModuleManager registered;
                var result = mods.RegisterOrReplace(name, PluginGuid, PatchIdPrefix, out registered);
                if (result == ModRegistration.NameTaken)
                {
                    Logger.LogError($"mod name already registered by another mod: {name}");
                    return false;
                }

                if (result == ModRegistration.Replaced)
                {
                    // ScriptEngine added this build before the old one was destroyed. The old build's modules were
                    // just unloaded; its own cleanup later sees that the entry is no longer its and leaves it alone.
                    Logger.LogInfo($"'{name}' took over the registration of an earlier build of this plugin; its modules were unloaded.");
                }

                _ourManager = registered;
                if (_modules == null)
                {
                    _modules = registered;
                }
                else if (_modules != registered)
                {
                    Logger.LogWarning($"Modules was used before RegisterMod; '{name}' keeps its own module registry, which the framework does not list. Call RegisterMod before you read Modules (for example first thing in Awake) to have the framework list it.");
                }
            }
            catch (Exception ex)
            {
                Logger.LogError($"Could not register '{name}' with the mod manager: {ex}");
            }

            return true;
        }

        private void RegisterWithUI(string name, string description, Action drawUI, int priority)
        {
            var ui = FrameworkPlugin.UIRegistry;
            if (ui == null)
            {
                Logger.LogError($"MQDFramework did not initialize (no overlay registry); '{name}' has no overlay entry.");
                return;
            }

            try
            {
                ModUIEntry existing;
                if (ui.TryGetMod(name, out existing) && !IsHeldByOlderBuildOfThisPlugin(name, existing))
                {
                    // The registry upserts, so registering would replace the other mod's draw callback.
                    Logger.LogError($"mod name already registered by another mod (overlay): {name}");
                    return;
                }

                // For an older build's entry this upsert keeps the section's expanded and enabled state. The old
                // build's cleanup then finds neither its draw callback nor itself as owner and leaves the entry alone.
                ui.RegisterMod(name, description, drawUI, priority);
                _ourDraw = drawUI;
                _ourGuid = PluginGuid;
                OverlayOwners[name] = this;
            }
            catch (Exception ex)
            {
                Logger.LogError($"Could not register '{name}' with the overlay: {ex}");
            }
        }

        // True if the overlay entry was registered by another, still registered instance of this plugin (an older build
        // that ScriptEngine has not destroyed yet). Compared by reference and GUID, never by name alone.
        private bool IsHeldByOlderBuildOfThisPlugin(string name, ModUIEntry existing)
        {
            ReloadableMod previous;
            if (!OverlayOwners.TryGetValue(name, out previous) || ReferenceEquals(previous, null) || ReferenceEquals(previous, this))
            {
                return false;
            }

            return previous._ourDraw != null
                && existing.Draw == previous._ourDraw
                && string.Equals(previous._ourGuid, PluginGuid, StringComparison.Ordinal);
        }

        private ModuleManager CreateStandaloneModules()
        {
            return new ModuleManager(PatchIdPrefix, new HarmonyPatchContextFactory(), new BepInExLogAdapter(Logger));
        }

        private void OnDestroy()
        {
            Cleanup();
        }

        // Adds the hidden component that also triggers cleanup, so a derived OnDestroy that hides ours cannot skip it.
        // Needs to run from Awake or later; if AddComponent fails it is retried on the next use and warned about once.
        private void EnsureCleanupSentinel()
        {
            if (_sentinelAdded || _cleanedUp)
            {
                return;
            }

            try
            {
                var sentinel = gameObject.AddComponent<CleanupSentinel>();
                sentinel.Owner = this;
                _sentinelAdded = true;
            }
            catch (Exception ex)
            {
                if (!_sentinelWarned)
                {
                    _sentinelWarned = true;
                    Logger.LogWarning($"Could not add the cleanup component; relying on OnDestroy of {GetType().Name}, which must not be hidden: {ex.Message}");
                }
            }
        }

        private void Cleanup()
        {
            if (_cleanedUp)
            {
                return;
            }

            _cleanedUp = true;

            RunCleanupStep("OnBeforeCleanup", OnBeforeCleanup);
            RunCleanupStep("unloading modules", () => _modules?.UnloadAll());
            RunCleanupStep("removing Harmony patches", () => _harmony?.UnpatchSelf());
            RunCleanupStep("destroying owned objects", DestroyOwnedObjects);
            RunCleanupStep("unloading asset bundles", () => _bundles?.UnloadAll(true));
            RunCleanupStep("removing content", () => FrameworkPlugin.Content?.RemoveGeneration(PluginGuid, Generation));
            RunCleanupStep("unregistering from the mod manager", () =>
            {
                ModuleManager current;
                var mods = FrameworkPlugin.Mods;
                if (_ourManager != null && mods != null && mods.TryGetModuleManager(_registeredModName, out current) && ReferenceEquals(current, _ourManager))
                {
                    mods.UnregisterMod(_registeredModName);
                }
            });
            RunCleanupStep("unregistering from the overlay", () =>
            {
                ModUIEntry entry;
                ReloadableMod owner;
                var ui = FrameworkPlugin.UIRegistry;
                var stillOwner = _ourDraw != null && OverlayOwners.TryGetValue(_registeredModName, out owner) && ReferenceEquals(owner, this);
                if (stillOwner)
                {
                    OverlayOwners.Remove(_registeredModName);
                    if (ui != null && ui.TryGetMod(_registeredModName, out entry) && entry.Draw == _ourDraw)
                    {
                        ui.UnregisterMod(_registeredModName);
                    }
                }
            });
        }

        private void DestroyOwnedObjects()
        {
            var objects = _ownedObjects.ToArray();
            _ownedObjects.Clear();
            foreach (var go in objects)
            {
                try
                {
                    if (go != null)
                    {
                        Destroy(go);
                    }
                }
                catch (Exception ex)
                {
                    Logger.LogError($"Could not destroy owned object: {ex}");
                }
            }
        }

        private void RunCleanupStep(string step, Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                Logger.LogError($"Cleanup step '{step}' failed: {ex}");
            }
        }

        private sealed class CleanupSentinel : MonoBehaviour
        {
            internal ReloadableMod Owner { get; set; }

            private void OnDestroy()
            {
                try
                {
                    Owner?.Cleanup();
                }
                catch (Exception)
                {
                    // Cleanup guards every step itself; nothing may escape a Unity callback.
                }
            }
        }
    }
}
