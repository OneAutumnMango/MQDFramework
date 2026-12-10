using System;
using BepInEx;
using BepInEx.Logging;
using MQDFramework.Config;
using MQDFramework.Content;
using MQDFramework.Helpers;
using MQDFramework.Logging;
using MQDFramework.Modding;
using MQDFramework.UI;
using UnityEngine;

namespace MQDFramework
{
    /// <summary>The BepInEx entry point of the framework.</summary>
    [BepInPlugin("com.mqdframework.core", "MQDFramework", "0.4.0")]
    public class FrameworkPlugin : BaseUnityPlugin
    {
        private LogCapture _capture;
        private GameObject _overlayObject;
        private OverlayWindow _overlay;
        private int _selfTestClicks;
        private bool _selfTestToggle;
        private float _selfTestSlider = 0.5f;

        /// <summary>Gets the running plugin instance, or null before <c>Awake</c>.</summary>
        public static FrameworkPlugin Instance { get; private set; }

        /// <summary>Gets the framework log source, or null before <c>Awake</c>.</summary>
        public static ManualLogSource Log { get; private set; }

        /// <summary>Gets the mod manager, or null if initialization failed.</summary>
        public static ModManager Mods { get; private set; }

        /// <summary>Gets the overlay mod registry, or null if initialization failed.</summary>
        public static ModUIRegistry UIRegistry { get; private set; }

        /// <summary>Gets the content id registry, or null if initialization failed.</summary>
        public static ContentRegistry Content { get; private set; }

        /// <summary>Gets the bound, normalized settings, or null if initialization failed.</summary>
        public static FrameworkSettings Settings { get; private set; }

        /// <summary>Gets the captured log lines, or null if initialization failed.</summary>
        public static LogRingBuffer LogBuffer { get; private set; }

        /// <summary>Gets the queue of module load/unload requests made by the overlay, or null if initialization failed.</summary>
        internal static ModuleToggleQueue ToggleQueue { get; private set; }

        /// <summary>Gets the overlay toggle key (F6 unless configured otherwise).</summary>
        public static KeyCode ToggleKey { get; private set; } = KeyCode.F6;

        private void Awake()
        {
            // Instance and Log are set first: the panel registrations below report their failures through Log.
            // Everything else is built into locals and published only once all of it exists, so a failed start
            // never leaves some of the registries set and others null.
            Instance = this;
            Log = Logger;
            try
            {
                var settings = ConfigBinder.Bind(Config);
                if (!string.Equals(ConfigBinder.RawAccentColor, settings.AccentColor, StringComparison.Ordinal))
                {
                    Logger.LogWarning($"Invalid AccentColor '{ConfigBinder.RawAccentColor}'; falling back to {settings.AccentColor}.");
                }

                StyleManager.Apply(settings);

                var toggleKey = KeyCode.F6;
                KeyCode key;
                // KeyCode.None is a defined value but can never be pressed, so it is invalid as a toggle key.
                if (Enum.TryParse(settings.ToggleKey, true, out key) && Enum.IsDefined(typeof(KeyCode), key) && key != KeyCode.None)
                {
                    toggleKey = key;
                }
                else
                {
                    Logger.LogWarning($"Invalid ToggleKey '{settings.ToggleKey}'; falling back to F6.");
                }

                var logBuffer = new LogRingBuffer(settings.LogBufferSize);
                _capture = new LogCapture(logBuffer);
                BepInEx.Logging.Logger.Listeners.Add(_capture);

                var mods = new ModManager(new HarmonyPatchContextFactory(), new BepInExLogAdapter(Logger));
                var uiRegistry = new ModUIRegistry();
                var content = new ContentRegistry();
                var toggleQueue = new ModuleToggleQueue();

                CreateOverlay();
                ToolsPanel.Register(uiRegistry);
                PluginsPanel.Register(uiRegistry);
                ModulesPanel.Register(uiRegistry);
                if (settings.EnableSelfTest)
                {
                    RegisterSelfTest(uiRegistry);
                }

                Settings = settings;
                ToggleKey = toggleKey;
                LogBuffer = logBuffer;
                Mods = mods;
                UIRegistry = uiRegistry;
                Content = content;
                ToggleQueue = toggleQueue;

                Logger.LogInfo($"MQDFramework {Info.Metadata.Version} loaded");
                Logger.LogInfo($"Game version {OrUnknown(GameVersion.Current)}, Unity {OrUnknown(GameVersion.Unity)}");
            }
            catch (Exception ex)
            {
                Logger.LogError($"MQDFramework failed to initialize: {ex}");
                ResetState();
                Release();
            }
        }

        private void Update()
        {
            // Module toggles requested by the overlay are applied here, outside any IMGUI event.
            try
            {
                var queue = ToggleQueue;
                var mods = Mods;
                if (queue != null && mods != null && queue.Pending > 0)
                {
                    queue.Drain(mods, new BepInExLogAdapter(Logger));
                }
            }
            catch (Exception ex)
            {
                Logger.LogError($"MQDFramework could not apply module toggles: {ex}");
            }
        }

        private static string OrUnknown(string value)
        {
            return string.IsNullOrEmpty(value) ? "(unknown)" : value;
        }

        private void CreateOverlay()
        {
            try
            {
                _overlayObject = new GameObject("MQDFrameworkOverlay");

                // Same flags BepInEx gives its own manager object: hidden from the hierarchy, kept out of saves and
                // out of unused-asset unloading. DontDestroyOnLoad still keeps it across scene loads and
                // OnDestroy still destroys it explicitly.
                _overlayObject.hideFlags = HideFlags.HideAndDontSave;
                DontDestroyOnLoad(_overlayObject);
                _overlay = _overlayObject.AddComponent<OverlayWindow>();
            }
            catch (Exception ex)
            {
                Logger.LogError($"MQDFramework could not create the overlay: {ex}");
            }
        }

        private void RegisterSelfTest(ModUIRegistry registry)
        {
            try
            {
                registry.RegisterMod("MQDFramework Self-Test", "Checks that the overlay widgets work.", DrawSelfTest, 1000);
                registry.RegisterMod("Self-Test (throws)", "Always throws; checks that errors stay isolated.", DrawThrowingSelfTest, 1001);
                registry.RegisterMod("Self-Test (throws in group)", "Throws while layout groups are open; checks that the layout is restored.", DrawThrowingInGroupSelfTest, 1002);
            }
            catch (Exception ex)
            {
                Logger.LogError($"MQDFramework could not register the self-test entries: {ex}");
            }
        }

        private void DrawSelfTest()
        {
            if (UIComponents.Button("Click me"))
            {
                _selfTestClicks++;
            }

            UIComponents.Label("Clicks: " + _selfTestClicks);
            _selfTestToggle = UIComponents.Toggle("Toggle", _selfTestToggle);
            _selfTestSlider = UIComponents.Slider("Slider", _selfTestSlider, 0f, 1f);
        }

        private void DrawThrowingSelfTest()
        {
            throw new InvalidOperationException("Self-test failure (intentional).");
        }

        private void DrawThrowingInGroupSelfTest()
        {
            GUILayout.BeginVertical();
            GUILayout.BeginHorizontal();
            UIComponents.Label("About to throw inside two open groups.");
            throw new InvalidOperationException("Self-test failure inside open layout groups (intentional).");
        }

        private void OnDestroy()
        {
            // Release first: the overlay saves its position through Settings before they are cleared.
            Release();
            if (Instance == this)
            {
                ResetState();
                Instance = null;
                Log = null;
            }
        }

        // Clears every static so a destroyed (or failed) plugin does not keep its registries alive or reachable.
        private static void ResetState()
        {
            Mods = null;
            UIRegistry = null;
            Content = null;
            ToggleQueue = null;
            LogBuffer = null;
            Settings = null;
        }

        private void Release()
        {
            try
            {
                if (_overlay != null)
                {
                    // Destroy is deferred to the end of the frame, after Settings is cleared, so save now.
                    _overlay.SaveNow();
                    _overlay = null;
                }

                if (_overlayObject != null)
                {
                    Destroy(_overlayObject);
                    _overlayObject = null;
                }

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
