using System;
using System.Globalization;
using MQDFramework.Logging;
using UnityEngine;

namespace MQDFramework.UI
{
    /// <summary>The built-in log view of the overlay: level filter, clear, auto-scroll and the latest log lines.</summary>
    public static class LogPanel
    {
        private const int MaxLines = 200;
        private const int MaxLineLength = 1000;
        private const float PanelHeight = 220f;

        private static readonly LogLevel[] Levels = { LogLevel.Debug, LogLevel.Info, LogLevel.Warning, LogLevel.Error };

        private static LogLevel? _minLevel;
        private static bool _autoScroll = true;
        private static Vector2 _scroll;
        private static long _lastTotal = -1;
        private static LogRingBuffer _cachedBuffer;
        private static long _cachedRevision = -1;
        private static LogLevel _cachedLevel;
        private static LogLevel[] _lineLevels;
        private static string[] _lineTexts;

        /// <summary>
        /// Draws the log panel. The visible lines are captured on an IMGUI layout pass so that the layout and
        /// repaint passes see the same number of controls even while other threads keep logging. The built lines are
        /// cached and rebuilt only when the buffer's <see cref="LogRingBuffer.Revision"/> or the level filter changes.
        /// </summary>
        public static void Draw()
        {
            var buffer = FrameworkPlugin.LogBuffer;
            if (buffer == null)
            {
                UIComponents.Label("Log buffer is not available.", StyleManager.Red);
                return;
            }

            if (_minLevel == null)
            {
                var settings = FrameworkPlugin.Settings;
                _minLevel = settings != null ? settings.MinLogLevel : LogLevel.Info;
            }

            var min = _minLevel.Value;
            if (_lineTexts == null || Event.current.type == EventType.Layout)
            {
                Capture(buffer, min);
            }

            GUILayout.BeginHorizontal();
            try
            {
                foreach (var level in Levels)
                {
                    if (UIComponents.Button(level.ToString(), 0, level == min ? StyleManager.Accent : (Color?)null))
                    {
                        _minLevel = level;
                    }
                }

                GUILayout.FlexibleSpace();
                if (UIComponents.Button("Clear", 60))
                {
                    buffer.Clear();
                }

                _autoScroll = UIComponents.Toggle("Auto-scroll", _autoScroll);
            }
            finally
            {
                GUILayout.EndHorizontal();
            }

            _scroll = GUILayout.BeginScrollView(_scroll, GUILayout.Height(PanelHeight));
            try
            {
                if (_lineTexts.Length == 0)
                {
                    UIComponents.Label("(no log lines)", StyleManager.Grey);
                }

                for (var i = 0; i < _lineTexts.Length; i++)
                {
                    UIComponents.Label(_lineTexts[i], ColorFor(_lineLevels[i]));
                }
            }
            finally
            {
                GUILayout.EndScrollView();
            }
        }

        private static void Capture(LogRingBuffer buffer, LogLevel min)
        {
            // Read the counters first: a line added before the snapshot then triggers one more rebuild and auto-scroll
            // on the next layout pass instead of being counted without ever having been shown.
            var revision = buffer.Revision;
            var total = buffer.TotalAdded;
            if (_lineTexts != null && ReferenceEquals(buffer, _cachedBuffer) && revision == _cachedRevision && min == _cachedLevel)
            {
                return;
            }

            var snapshot = buffer.Snapshot(min);
            var first = Math.Max(0, snapshot.Count - MaxLines);
            var count = snapshot.Count - first;
            var levels = new LogLevel[count];
            var texts = new string[count];
            for (var i = 0; i < count; i++)
            {
                var entry = snapshot[first + i];
                levels[i] = entry.Level;
                texts[i] = Format(entry);
            }

            _lineLevels = levels;
            _lineTexts = texts;
            _cachedBuffer = buffer;
            _cachedRevision = revision;
            _cachedLevel = min;

            if (total != _lastTotal)
            {
                _lastTotal = total;
                if (_autoScroll)
                {
                    _scroll.y = float.MaxValue;
                }
            }
        }

        private static string Format(LogEntry entry)
        {
            var time = entry.TimeUtc.ToLocalTime().ToString("HH:mm:ss", CultureInfo.InvariantCulture);
            var message = entry.Message ?? string.Empty;
            if (message.Length > MaxLineLength)
            {
                message = message.Substring(0, MaxLineLength) + "...";
            }

            return "[" + time + "] [" + entry.Source + "] " + message;
        }

        private static Color ColorFor(LogLevel level)
        {
            switch (level)
            {
                case LogLevel.Error:
                    return StyleManager.Red;
                case LogLevel.Warning:
                    return StyleManager.Accent;
                case LogLevel.Debug:
                    return StyleManager.Grey;
                default:
                    return Color.white;
            }
        }
    }
}
