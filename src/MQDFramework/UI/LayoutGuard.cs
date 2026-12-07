using System.Collections;
using System.Reflection;
using UnityEngine;

namespace MQDFramework.UI
{
    /// <summary>
    /// Reads and restores the depth of Unity's IMGUI layout group stack, so that a draw callback that throws
    /// while it has layout groups open cannot unbalance the rest of the window. Uses reflection on Unity internals
    /// (resolved once, never throws); when they are not available the guard reports so and does nothing.
    /// </summary>
    internal static class LayoutGuard
    {
        private const int MaxClosedGroups = 64;
        private const string ScrollGroupTypeName = "GUIScrollGroup";

        private static bool _resolved;
        private static FieldInfo _currentField;
        private static FieldInfo _layoutGroupsField;
        private static FieldInfo _topLevelField;

        /// <summary>Gets the current layout group depth, or -1 if it cannot be read.</summary>
        internal static int Depth()
        {
            try
            {
                var stack = GetStack(GetCache());
                return stack != null ? stack.Count : -1;
            }
            catch
            {
                return -1;
            }
        }

        /// <summary>
        /// Closes layout groups that are still open above <paramref name="depth"/>.
        /// </summary>
        /// <param name="depth">A value previously returned by <see cref="Depth"/>.</param>
        /// <returns><c>false</c> if the depth could not be read or restored; otherwise <c>true</c>.</returns>
        internal static bool Restore(int depth)
        {
            try
            {
                if (depth < 0)
                {
                    return false;
                }

                for (var i = 0; i < MaxClosedGroups; i++)
                {
                    var cache = GetCache();
                    var stack = GetStack(cache);
                    if (stack == null)
                    {
                        return false;
                    }

                    if (stack.Count <= depth)
                    {
                        return true;
                    }

                    var top = _topLevelField != null ? _topLevelField.GetValue(cache) : null;
                    if (top != null && top.GetType().Name == ScrollGroupTypeName)
                    {
                        GUILayout.EndScrollView();
                    }
                    else
                    {
                        GUILayout.EndVertical();
                    }
                }

                return false;
            }
            catch
            {
                return false;
            }
        }

        private static object GetCache()
        {
            if (!_resolved)
            {
                _resolved = true;
                const BindingFlags all = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                var utility = typeof(GUILayoutUtility);
                _currentField = utility.GetField("current", all);
                var cacheType = _currentField != null ? _currentField.FieldType : null;
                if (cacheType != null)
                {
                    _layoutGroupsField = cacheType.GetField("layoutGroups", all);
                    _topLevelField = cacheType.GetField("topLevel", all);
                }
            }

            return _currentField != null ? _currentField.GetValue(null) : null;
        }

        private static ICollection GetStack(object cache)
        {
            if (cache == null || _layoutGroupsField == null)
            {
                return null;
            }

            return _layoutGroupsField.GetValue(cache) as ICollection;
        }
    }
}
