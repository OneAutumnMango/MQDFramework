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

        // Error-limiter keys of the framework itself start with a control character, which a mod name cannot
        // reasonably contain, so a mod called "Log" or "MQDFramework.Overlay" cannot share a limiter slot with them.
        private const string OverlayErrorKey = "\u0001MQDFramework.Overlay";
        private const string LogErrorKey = "\u0001Log";

        /// <summary>IMGUI draws lower depths on top, so this keeps the overlay in front of the game's own OnGUI code.</summary>
        private const int OverlayGuiDepth = -1000;

        /// <summary>Width and height of the resize handle in the bottom-right corner, in pixels.</summary>
        private const float HandleSize = 16f;

        /// <summary>Height reserved for the window title bar, padding and the resize handle row when sizing the scroll view.</summary>
        private const float ChromeHeight = 30f + HandleSize;

        /// <summary>Pixels of the window that must stay on screen so it can always be dragged back.</summary>
        private const float MinVisible = 60f;

        private const int MaxErrorMessageLength = 200;

        // Hint for the resize handle's control id; a dedicated hint keeps the id stable whatever the content draws.
        private static readonly int HandleHint = "MQDFramework.ResizeHandle".GetHashCode();
        private static readonly GUIContent HandleContent = new GUIContent("//");

        private readonly ErrorRateLimiter _errorLimiter = new ErrorRateLimiter(TimeSpan.FromSeconds(1));

        private bool _visible;
        private bool _rectInitialized;
        private Rect _rect;
        private Vector2 _scroll;
        private float _contentHeight;
        private bool _useScroll;
        private float _maxHeight;
        private bool _logExpanded;
        private Vector2 _resizeStartMouse;
        private Vector2 _resizeStartSize;
        private float _resizeStartMax;
        private bool _resizing;
        private int _handleId;
        private bool _warnedNoLayoutRecovery;
        private bool _warnedLayoutCap;
        private IReadOnlyList<ModUIEntry> _mods;

        /// <summary>Gets a value indicating whether the overlay window is currently shown.</summary>
        public bool IsVisible
        {
            get { return _visible; }
        }

        /// <summary>
        /// Shows or hides the overlay. Hiding writes the window position and size back to the config file; so do
        /// quitting the game and destroying the overlay.
        /// </summary>
        public void Toggle()
        {
            _visible = !_visible;
            if (!_visible)
            {
                // Save first: EndResize writes GUIUtility.hotControl, and a throw there must not skip the save.
                SavePosition();
                EndResize();
            }
        }

        /// <summary>Writes the window position and size to the config now; used by the plugin before it clears the settings.</summary>
        internal void SaveNow()
        {
            SavePosition();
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
            EndResize();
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
                GUI.depth = OverlayGuiDepth;
                var settings = FrameworkPlugin.Settings;
                var registry = FrameworkPlugin.UIRegistry;
                if (!_visible || settings == null || registry == null || FrameworkPlugin.LogBuffer == null)
                {
                    EndResize();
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
            catch (ExitGUIException)
            {
                // Unity uses this to abandon the current OnGUI call (for example after a callback opened a modal
                // dialog); it is not an error and the engine expects it to propagate.
                throw;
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
                SaveEntry(ConfigBinder.WindowWidthEntry, Mathf.Round(settings.WindowWidth));
                SaveEntry(ConfigBinder.MaxWindowHeightEntry, Mathf.Round(settings.MaxWindowHeight));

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
                LogFailure(OverlayErrorKey, "Could not save the overlay window position and size", ex);
            }
        }

        private static void SaveEntry(BepInEx.Configuration.ConfigEntry<float> entry, float value)
        {
            if (entry != null && entry.Value != value)
            {
                entry.Value = value;
            }
        }

        private void DrawWindow(int id)
        {
            // Allocated first, in every event, before the scroll view and the content, so the handle's id never
            // depends on how many controls a mod draws.
            var handleId = GUIUtility.GetControlID(HandleHint, FocusType.Passive);
            _handleId = handleId;

            // A mouse release anywhere (whatever GetTypeForControl says for this control) ends a drag, and a drag whose
            // hot control was taken by someone else is over; the capture can therefore never stay stuck. Hiding the
            // overlay mid-drag ends it too (Toggle and OnGUI call EndResize).
            if (_resizing)
            {
                var current = Event.current;
                if (current.rawType == EventType.MouseUp)
                {
                    if (GUIUtility.hotControl == handleId)
                    {
                        current.Use();
                    }

                    EndResize();
                }
                else if (GUIUtility.hotControl != handleId)
                {
                    EndResize();
                }
            }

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

            DrawResizeHandle(handleId);
            GUI.DragWindow(new Rect(0f, 0f, 10000f, 20f));
        }

        // A small box in the bottom-right corner. Dragging it resizes the window: the width becomes WindowWidth, the
        // height becomes MaxWindowHeight (a window shorter than that still sizes itself to its content). The row, the
        // layout rect and the control id are created in every event, so the control count never changes between
        // Layout and Repaint; the size is only written to the settings here and saved by SavePosition. The handle is
        // painted with the box style on the control id allocated in DrawWindow, so it allocates no id of its own.
        private void DrawResizeHandle(int controlId)
        {
            Rect handle;
            GUILayout.BeginHorizontal();
            try
            {
                GUILayout.FlexibleSpace();
                handle = GUILayoutUtility.GetRect(HandleSize, HandleSize, GUILayout.Width(HandleSize), GUILayout.Height(HandleSize));
            }
            finally
            {
                GUILayout.EndHorizontal();
            }

            var e = Event.current;
            var settings = FrameworkPlugin.Settings;
            switch (e.GetTypeForControl(controlId))
            {
                case EventType.MouseDown:
                    if (e.button == 0 && settings != null && handle.Contains(e.mousePosition))
                    {
                        GUIUtility.hotControl = controlId;
                        _resizing = true;
                        _resizeStartMouse = GUIUtility.GUIToScreenPoint(e.mousePosition);

                        // Height: with a scroll view the window is as tall as the maximum; without, as tall as its content.
                        _resizeStartSize = new Vector2(settings.WindowWidth, _useScroll ? settings.MaxWindowHeight : _rect.height);
                        _resizeStartMax = settings.MaxWindowHeight;
                        e.Use();
                    }

                    break;
                case EventType.MouseDrag:
                    if (_resizing && GUIUtility.hotControl == controlId && settings != null)
                    {
                        var delta = GUIUtility.GUIToScreenPoint(e.mousePosition) - _resizeStartMouse;
                        float width, height;
                        WindowResize.Apply(_resizeStartSize.x, _resizeStartSize.y, delta.x, delta.y, Screen.width, Screen.height, out width, out height);
                        settings.WindowWidth = width;
                        settings.MaxWindowHeight = WindowResize.ResolveMaxHeight(_resizeStartMax, _resizeStartSize.y, height);
                        e.Use();
                    }

                    break;
                case EventType.Repaint:
                    GUI.skin.box.Draw(handle, HandleContent, controlId);
                    break;
            }
        }

        // Ends a drag: clears the flag and releases the mouse capture if the handle still holds it.
        private void EndResize()
        {
            if (_resizing && _handleId != 0 && GUIUtility.hotControl == _handleId)
            {
                GUIUtility.hotControl = 0;
            }

            _resizing = false;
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

                    DrawGuarded(name, name, entry.Draw);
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
                    DrawGuarded(LogSectionName, LogErrorKey, LogPanel.Draw);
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
        /// and the group opened here is always closed, so the rest of the window keeps working. An
        /// <see cref="ExitGUIException"/> is not an error: the layout is restored and the exception is rethrown, as Unity expects.
        /// </summary>
        private void DrawGuarded(string name, string errorKey, Action draw)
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
                var restored = LayoutGuard.Restore(depth);
                if (restored != LayoutGuard.RestoreResult.Restored)
                {
                    WarnNoLayoutRecovery(restored);
                }

                if (ex is ExitGUIException)
                {
                    // The finally block below still closes the group opened above.
                    throw;
                }

                var message = ex.Message ?? ex.GetType().Name;
                if (message.Length > MaxErrorMessageLength)
                {
                    message = message.Substring(0, MaxErrorMessageLength) + "...";
                }

                UIComponents.Label(name + " UI error: " + message, StyleManager.Red);
                LogFailure(errorKey, name + " UI draw failed", ex);
            }
            finally
            {
                GUILayout.EndVertical();
            }
        }

        private void WarnNoLayoutRecovery(LayoutGuard.RestoreResult result)
        {
            var capReached = result == LayoutGuard.RestoreResult.DepthCapReached;
            if (capReached ? _warnedLayoutCap : _warnedNoLayoutRecovery)
            {
                return;
            }

            if (capReached)
            {
                _warnedLayoutCap = true;
            }
            else
            {
                _warnedNoLayoutRecovery = true;
            }

            try
            {
                var log = FrameworkPlugin.Log;
                if (log != null)
                {
                    log.LogWarning(capReached
                        ? $"A mod UI left more than {LayoutGuard.MaxClosedGroups} layout groups open; layout recovery gave up and the overlay may draw wrongly until that mod is fixed."
                        : "Mod layout recovery is unavailable on this Unity version; a mod UI that throws while it has layout groups open can break the overlay.");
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
