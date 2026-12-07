using System;
using System.Collections.Generic;
using MQDFramework.Config;
using MQDFramework.Diagnostics;
using UnityEngine;

namespace MQDFramework.UI
{
    /// <summary>
    /// The framework overlay: one draggable IMGUI window with a section per registered mod and a built-in log section.
    /// Nothing thrown by a mod's draw callback escapes this component.
    /// </summary>
    public sealed class OverlayWindow : MonoBehaviour
    {
        private const int WindowId = 0x4D5144;
        private const string LogSectionName = "Log";
        private const string OverlayErrorKey = "MQDFramework.Overlay";

        /// <summary>Height reserved for the window title bar and padding when sizing the scroll view.</summary>
        private const float ChromeHeight = 30f;

        /// <summary>Pixels of the window that must stay on screen so it can always be dragged back.</summary>
        private const float MinVisible = 60f;

        private const int MaxErrorMessageLength = 200;

        private readonly ErrorRateLimiter _errorLimiter = new ErrorRateLimiter(TimeSpan.FromSeconds(1));

        private bool _visible;
        private bool _rectInitialized;
        private Rect _rect;
        private Vector2 _scroll;
        private float _contentHeight;
        private bool _useScroll;
        private float _maxHeight;
        private bool _logExpanded;
        private bool _warnedNoLayoutRecovery;
        private IReadOnlyList<ModUIEntry> _mods;

        /// <summary>Gets a value indicating whether the overlay window is currently shown.</summary>
        public bool IsVisible
        {
            get { return _visible; }
        }

        /// <summary>
        /// Shows or hides the overlay. Hiding writes the window position back to the config file; so do quitting the
        /// game and destroying the overlay.
        /// </summary>
        public void Toggle()
        {
            _visible = !_visible;
            if (!_visible)
            {
                SavePosition();
            }
        }

        // Saving here too keeps a moved window's position when the game quits (or the overlay is destroyed) while
        // the overlay is still open. SavePosition guards itself and only writes values that changed.
        private void OnApplicationQuit()
        {
            SavePosition();
        }

        private void OnDestroy()
        {
            SavePosition();
        }

        private void Update()
        {
            try
            {
                if (FrameworkPlugin.Settings == null || FrameworkPlugin.UIRegistry == null || FrameworkPlugin.LogBuffer == null)
                {
                    return;
                }

                if (Input.GetKeyDown(FrameworkPlugin.ToggleKey))
                {
                    Toggle();
                }
            }
            catch (Exception ex)
            {
                LogFailure(OverlayErrorKey, "Overlay update failed", ex);
            }
        }

        private void OnGUI()
        {
            try
            {
                var settings = FrameworkPlugin.Settings;
                var registry = FrameworkPlugin.UIRegistry;
                if (!_visible || settings == null || registry == null || FrameworkPlugin.LogBuffer == null)
                {
                    return;
                }

                EnsureRect(settings);
                _maxHeight = settings.MaxWindowHeight;
                _mods = registry.GetAllMods();

                // The scroll decision must not change between the layout and repaint passes of one frame,
                // so it is only updated on the layout pass, from the height measured on the previous repaint.
                if (Event.current.type == EventType.Layout)
                {
                    _useScroll = _contentHeight > _maxHeight - ChromeHeight;
                    _rect.height = 0f;
                }

                _rect = GUILayout.Window(WindowId, _rect, DrawWindow, "MQDFramework", GUILayout.Width(settings.WindowWidth));
                KeepOnScreen();
            }
            catch (Exception ex)
            {
                LogFailure(OverlayErrorKey, "Overlay draw failed", ex);
            }
        }

        private void EnsureRect(FrameworkSettings settings)
        {
            if (_rectInitialized)
            {
                return;
            }

            _rect = new Rect(settings.WindowX, settings.WindowY, settings.WindowWidth, 0f);
            _rectInitialized = true;
        }

        private void KeepOnScreen()
        {
            _rect.x = Mathf.Clamp(_rect.x, MinVisible - _rect.width, Screen.width - MinVisible);
            _rect.y = Mathf.Clamp(_rect.y, 0f, Mathf.Max(0f, Screen.height - MinVisible));
        }

        private void SavePosition()
        {
            try
            {
                var settings = FrameworkPlugin.Settings;
                if (!_rectInitialized || settings == null)
                {
                    return;
                }

                var x = Mathf.Round(_rect.x);
                var y = Mathf.Round(_rect.y);
                settings.WindowX = x;
                settings.WindowY = y;

                var xEntry = ConfigBinder.WindowXEntry;
                if (xEntry != null && xEntry.Value != x)
                {
                    xEntry.Value = x;
                }

                var yEntry = ConfigBinder.WindowYEntry;
                if (yEntry != null && yEntry.Value != y)
                {
                    yEntry.Value = y;
                }
            }
            catch (Exception ex)
            {
                LogFailure(OverlayErrorKey, "Could not save the overlay window position", ex);
            }
        }

        private void DrawWindow(int id)
        {
            var scroll = _useScroll;
            if (scroll)
            {
                _scroll = GUILayout.BeginScrollView(_scroll, GUILayout.Height(_maxHeight - ChromeHeight));
            }

            try
            {
                GUILayout.BeginVertical();
                try
                {
                    DrawContent();
                }
                finally
                {
                    GUILayout.EndVertical();
                }

                if (Event.current.type == EventType.Repaint)
                {
                    _contentHeight = GUILayoutUtility.GetLastRect().height;
                }
            }
            finally
            {
                if (scroll)
                {
                    GUILayout.EndScrollView();
                }
            }

            GUI.DragWindow(new Rect(0f, 0f, 10000f, 20f));
        }

        private void DrawContent()
        {
            var mods = _mods;
            if (mods != null)
            {
                for (var i = 0; i < mods.Count; i++)
                {
                    DrawEntry(mods[i]);
                }
            }

            DrawLogSection();
        }

        private void DrawEntry(ModUIEntry entry)
        {
            // Read the state once: toggling mid-event must not change the number of controls drawn in this event.
            var expanded = entry.IsExpanded;
            var enabled = entry.IsEnabled;
            var name = entry.ModName;

            GUILayout.BeginVertical(GUI.skin.box);
            try
            {
                var clicked = GUILayout.Button(HeaderText(name, expanded, enabled), StyleManager.SectionHeader);
                if (expanded && enabled)
                {
                    if (!string.IsNullOrEmpty(entry.Description))
                    {
                        UIComponents.Label(entry.Description, StyleManager.Grey);
                    }

                    DrawGuarded(name, entry.Draw);
                }

                if (clicked)
                {
                    entry.IsExpanded = !expanded;
                }
            }
            finally
            {
                GUILayout.EndVertical();
            }
        }

        private void DrawLogSection()
        {
            var expanded = _logExpanded;
            GUILayout.BeginVertical(GUI.skin.box);
            try
            {
                var clicked = GUILayout.Button(HeaderText(LogSectionName, expanded, true), StyleManager.SectionHeader);
                if (expanded)
                {
                    DrawGuarded(LogSectionName, LogPanel.Draw);
                }

                if (clicked)
                {
                    _logExpanded = !expanded;
                }
            }
            finally
            {
                GUILayout.EndVertical();
            }
        }

        /// <summary>
        /// Runs a draw callback in its own layout group. A throwing callback is replaced by a red error row and logged
        /// at most once per second per name; layout groups the callback left open are closed (see <see cref="LayoutGuard"/>)
        /// and the group opened here is always closed, so the rest of the window keeps working.
        /// </summary>
        private void DrawGuarded(string name, Action draw)
        {
            GUILayout.BeginVertical();
            var depth = LayoutGuard.Depth();
            try
            {
                draw();
            }
            catch (Exception ex)
            {
                // Close groups the callback left open before drawing the error row and before the finally below
                // closes the group opened above; otherwise every outer End* call would be off by one.
                if (!LayoutGuard.Restore(depth))
                {
                    WarnNoLayoutRecovery();
                }

                var message = ex.Message ?? ex.GetType().Name;
                if (message.Length > MaxErrorMessageLength)
                {
                    message = message.Substring(0, MaxErrorMessageLength) + "...";
                }

                UIComponents.Label(name + " UI error: " + message, StyleManager.Red);
                LogFailure(name, name + " UI draw failed", ex);
            }
            finally
            {
                GUILayout.EndVertical();
            }
        }

        private void WarnNoLayoutRecovery()
        {
            if (_warnedNoLayoutRecovery)
            {
                return;
            }

            _warnedNoLayoutRecovery = true;
            try
            {
                var log = FrameworkPlugin.Log;
                if (log != null)
                {
                    log.LogWarning("Mod layout recovery is unavailable on this Unity version; a mod UI that throws while it has layout groups open can break the overlay.");
                }
            }
            catch
            {
                // Reporting a warning must never raise an error.
            }
        }

        private void LogFailure(string key, string context, Exception ex)
        {
            try
            {
                var log = FrameworkPlugin.Log;
                if (log != null && _errorLimiter.ShouldLog(key))
                {
                    log.LogError(context + ": " + ex);
                }
            }
            catch
            {
                // Reporting an error must never raise another one.
            }
        }

        private static string HeaderText(string name, bool expanded, bool enabled)
        {
            return (expanded ? "[-] " : "[+] ") + name + (enabled ? string.Empty : " (disabled)");
        }
    }
}
