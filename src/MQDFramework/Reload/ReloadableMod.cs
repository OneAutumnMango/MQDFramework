using System;
using System.Collections.Generic;
using System.Threading;
using BepInEx;
using HarmonyLib;
using MQDFramework.Modding;
using MQDFramework.UI;
using UnityEngine;

namespace MQDFramework.Reload
{
    /// <summary>
    /// Base class for mods that BepInEx ScriptEngine can reload at runtime. When ScriptEngine destroys the plugin,
    /// everything created through this class is cleaned up: modules are unloaded, Harmony patches removed, owned
    /// game objects destroyed and the overlay and mod registrations removed. The new build then registers again
    /// from its own <c>Awake</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Cleanup runs from this class's private <c>OnDestroy</c> and also from a small hidden component that is added to
    /// the plugin's game object the first time <see cref="RegisterMod"/>, <see cref="Modules"/>, <see cref="Harmony"/> or
    /// <see cref="CreateOwnedObject"/> is used. A derived class that declares its own <c>OnDestroy</c> (which hides this
    /// one, because Unity calls only the most derived method) therefore does not disable cleanup; the cleanup runs at
    /// most once. Prefer <see cref="OnBeforeCleanup"/> for work that must happen before the framework cleans up.
    /// </para>
    /// <para>
    /// The mod and overlay registrations are removed only if they still belong to this instance, so a name clash with
    /// another mod can never remove or replace that mod's entries. Module patch contexts created through the mod manager
    /// use the id <c>{guid}.{moduleName}</c> and are shared across reloads; correctness there relies on ScriptEngine
    /// destroying the old plugin (deferred to the end of the frame) before the new one is added a frame later.
    /// </para>
    /// <para>
    /// State kept outside this class (a mod's own statics, third-party event subscriptions) is not cleaned up
    /// automatically. The framework assemblies themselves stay in <c>BepInEx/plugins</c> and are not reloaded.
    /// </para>
    /// </remarks>
    public abstract class ReloadableMod : BaseUnityPlugin
    {
        private static int _harmonyInstanceCounter;

        private readonly List<GameObject> _ownedObjects = new List<GameObject>();
        private ModuleManager _modules;
        private Harmony _harmony;
        private string _registeredModName;

        // What this instance actually registered. Cleanup removes a registration only if the registry still
        // holds exactly this object, so entries owned by another mod (or a newer generation) are never touched.
        private ModuleManager _ourManager;
        private Action _ourDraw;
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
        /// counter, so a late <c>UnpatchSelf</c> of an old generation can never remove the patches of a new one.
        /// Patches made with it are removed on destroy.
        /// </summary>
        protected Harmony Harmony
        {
            get
            {
                EnsureCleanupSentinel();
                if (_harmony == null)
                {
                    _harmony = new Harmony(PluginGuid + "." + Interlocked.Increment(ref _harmonyInstanceCounter));
                }

                return _harmony;
            }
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
        /// registry). Problems are logged and never thrown. A second call in the same plugin logs a warning and is ignored.
        /// If the name is already used by another mod nothing is registered and an error is logged.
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
                _registeredModName = name;
                if (RegisterWithModManager(name))
                {
                    RegisterWithUI(name, description, drawUI, priority);
                }
            }
            catch (Exception ex)
            {
                Logger.LogError($"RegisterMod failed: {ex}");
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
                if (mods.TryGetModuleManager(name, out _))
                {
                    Logger.LogError($"mod name already registered by another mod: {name}");
                    return false;
                }

                var registered = mods.RegisterMod(name, PluginGuid);
                _ourManager = registered;
                if (_modules == null)
                {
                    _modules = registered;
                }
                else if (_modules != registered)
                {
                    Logger.LogWarning($"Modules was used before RegisterMod; '{name}' keeps its own module registry, which the framework does not list.");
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
                if (ui.TryGetMod(name, out _))
                {
                    // The registry upserts, so registering would replace the other mod's draw callback.
                    Logger.LogError($"mod name already registered by another mod (overlay): {name}");
                    return;
                }

                ui.RegisterMod(name, description, drawUI, priority);
                _ourDraw = drawUI;
            }
            catch (Exception ex)
            {
                Logger.LogError($"Could not register '{name}' with the overlay: {ex}");
            }
        }

        private ModuleManager CreateStandaloneModules()
        {
            return new ModuleManager(PluginGuid, new HarmonyPatchContextFactory(), new BepInExLogAdapter(Logger));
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
                var ui = FrameworkPlugin.UIRegistry;
                if (_ourDraw != null && ui != null && ui.TryGetMod(_registeredModName, out entry) && entry.Draw == _ourDraw)
                {
                    ui.UnregisterMod(_registeredModName);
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
