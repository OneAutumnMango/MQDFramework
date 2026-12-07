using System;
using System.Collections.Generic;
using BepInEx;
using HarmonyLib;
using MQDFramework.Modding;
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
    /// Derived classes must not declare their own <c>OnDestroy</c>: Unity would call only that one and skip the
    /// cleanup. Override <see cref="OnBeforeCleanup"/> instead. State kept outside this class (a mod's own statics,
    /// third-party event subscriptions) is not cleaned up automatically. The framework assemblies themselves stay
    /// in <c>BepInEx/plugins</c> and are not reloaded.
    /// </remarks>
    public abstract class ReloadableMod : BaseUnityPlugin
    {
        private readonly List<GameObject> _ownedObjects = new List<GameObject>();
        private ModuleManager _modules;
        private Harmony _harmony;
        private string _registeredModName;
        private bool _registeredWithMods;
        private bool _registeredWithUI;
        private bool _cleanedUp;

        /// <summary>
        /// Gets the module registry of this mod. After <see cref="RegisterMod"/> it is the one held by the framework's
        /// <c>ModManager</c>; if the framework is unavailable, or the property is used before <see cref="RegisterMod"/>
        /// has been called, it is a standalone registry that is still unloaded on destroy. Never null.
        /// </summary>
        protected ModuleManager Modules
        {
            get
            {
                if (_modules == null)
                {
                    _modules = CreateStandaloneModules();
                }

                return _modules;
            }
        }

        /// <summary>Gets the Harmony instance of this plugin, created on first use from the plugin GUID. Patches made with it are removed on destroy.</summary>
        protected Harmony Harmony
        {
            get
            {
                if (_harmony == null)
                {
                    _harmony = new Harmony(PluginGuid);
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

                _registeredModName = name;
                RegisterWithModManager(name);
                RegisterWithUI(name, description, drawUI, priority);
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
            var go = new GameObject(name);
            _ownedObjects.Add(go);
            return go;
        }

        /// <summary>Called first during cleanup, before modules are unloaded. Override to release resources the mod holds itself. Exceptions are logged.</summary>
        protected virtual void OnBeforeCleanup()
        {
        }

        private void RegisterWithModManager(string name)
        {
            var mods = FrameworkPlugin.Mods;
            if (mods == null)
            {
                Logger.LogError($"MQDFramework did not initialize (no mod manager); '{name}' is not registered with it.");
                return;
            }

            try
            {
                var registered = mods.RegisterMod(name, PluginGuid);
                _registeredWithMods = true;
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
                ui.RegisterMod(name, description, drawUI, priority);
                _registeredWithUI = true;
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
                if (_registeredWithMods)
                {
                    FrameworkPlugin.Mods?.UnregisterMod(_registeredModName);
                }
            });
            RunCleanupStep("unregistering from the overlay", () =>
            {
                if (_registeredWithUI)
                {
                    FrameworkPlugin.UIRegistry?.UnregisterMod(_registeredModName);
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
    }
}
