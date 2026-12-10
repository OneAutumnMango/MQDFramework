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
    [BepInPlugin("com.mqdframework.core", "MQDFramework", "0.3.0")]
    public class FrameworkPlugin : BaseUnityPlugin
    {
        private LogCapture _capture;
        private GameObject _overlayObject;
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
                // KeyCode.None is a defined value but can never be pressed, so it is invalid as a toggle key.
                if (Enum.TryParse(Settings.ToggleKey, true, out key) && Enum.IsDefined(typeof(KeyCode), key) && key != KeyCode.None)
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
                Content = new ContentRegistry();

                CreateOverlay();
                ToolsPanel.Register(UIRegistry);
                PluginsPanel.Register(UIRegistry);
                if (Settings.EnableSelfTest)
                {
                    RegisterSelfTest();
                }

                Log.LogInfo($"MQDFramework {Info.Metadata.Version} loaded");
                Log.LogInfo($"Game version {OrUnknown(GameVersion.Current)}, Unity {OrUnknown(GameVersion.Unity)}");
            }
            catch (Exception ex)
            {
                Logger.LogError($"MQDFramework failed to initialize: {ex}");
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
                DontDestroyOnLoad(_overlayObject);
                _overlayObject.AddComponent<OverlayWindow>();
            }
            catch (Exception ex)
            {
                Log.LogError($"MQDFramework could not create the overlay: {ex}");
            }
        }

        private void RegisterSelfTest()
        {
            try
            {
                UIRegistry.RegisterMod("MQDFramework Self-Test", "Checks that the overlay widgets work.", DrawSelfTest, 1000);
                UIRegistry.RegisterMod("Self-Test (throws)", "Always throws; checks that errors stay isolated.", DrawThrowingSelfTest, 1001);
                UIRegistry.RegisterMod("Self-Test (throws in group)", "Throws while layout groups are open; checks that the layout is restored.", DrawThrowingInGroupSelfTest, 1002);
            }
            catch (Exception ex)
            {
                Log.LogError($"MQDFramework could not register the self-test entries: {ex}");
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
            try
            {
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
