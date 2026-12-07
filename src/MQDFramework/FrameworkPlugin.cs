using System;
using BepInEx;
using BepInEx.Logging;
using MQDFramework.Config;
using MQDFramework.Logging;
using MQDFramework.Modding;
using MQDFramework.UI;
using UnityEngine;

namespace MQDFramework
{
    /// <summary>The BepInEx entry point of the framework.</summary>
    [BepInPlugin("com.mqdframework.core", "MQDFramework", "0.1.0")]
    public class FrameworkPlugin : BaseUnityPlugin
    {
        private LogCapture _capture;

        /// <summary>Gets the running plugin instance, or null before <c>Awake</c>.</summary>
        public static FrameworkPlugin Instance { get; private set; }

        /// <summary>Gets the framework log source, or null before <c>Awake</c>.</summary>
        public static ManualLogSource Log { get; private set; }

        /// <summary>Gets the mod manager, or null if initialization failed.</summary>
        public static ModManager Mods { get; private set; }

        /// <summary>Gets the overlay mod registry, or null if initialization failed.</summary>
        public static ModUIRegistry UIRegistry { get; private set; }

        /// <summary>Gets the bound, normalized settings, or null if initialization failed.</summary>
        public static FrameworkSettings Settings { get; private set; }

        /// <summary>Gets the captured log lines, or null if initialization failed.</summary>
        public static LogRingBuffer LogBuffer { get; private set; }

        /// <summary>Gets the overlay toggle key (F6 unless configured otherwise).</summary>
        public static KeyCode ToggleKey { get; private set; } = KeyCode.F6;

        private void Awake()
        {
            try
            {
                Instance = this;
                Log = Logger;

                Settings = ConfigBinder.Bind(Config);

                KeyCode key;
                if (Enum.TryParse(Settings.ToggleKey, true, out key) && Enum.IsDefined(typeof(KeyCode), key))
                {
                    ToggleKey = key;
                }
                else
                {
                    ToggleKey = KeyCode.F6;
                    Log.LogWarning($"Invalid ToggleKey '{Settings.ToggleKey}'; falling back to F6.");
                }

                LogBuffer = new LogRingBuffer(Settings.LogBufferSize);
                _capture = new LogCapture(LogBuffer);
                BepInEx.Logging.Logger.Listeners.Add(_capture);

                Mods = new ModManager(new HarmonyPatchContextFactory(), new BepInExLogAdapter(Logger));
                UIRegistry = new ModUIRegistry();

                Log.LogInfo("MQDFramework 0.1.0 loaded");
            }
            catch (Exception ex)
            {
                Logger.LogError($"MQDFramework failed to initialize: {ex}");
            }
        }

        private void OnDestroy()
        {
            try
            {
                if (_capture != null)
                {
                    BepInEx.Logging.Logger.Listeners.Remove(_capture);
                    _capture = null;
                }
            }
            catch (Exception ex)
            {
                Logger.LogError($"MQDFramework failed to shut down cleanly: {ex}");
            }
        }
    }
}
