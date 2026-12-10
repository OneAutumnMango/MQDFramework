using System.Collections;
using System.Reflection;
using UnityEngine;

namespace MQDFramework.UI
{
    /// <summary>
    /// Reads and restores the depth of Unity's IMGUI layout group stack, so that a draw callback that throws
    /// while it has layout groups open cannot unbalance the rest of the window. Uses reflection on Unity internals
    /// (resolved once, never throws); when they are not available the guard reports so and does nothing.
    /// It only closes the vertical and scroll groups it can see on the layout stack: groups opened with
    /// <c>GUILayout.BeginArea</c> or <c>GUI.BeginGroup</c> are not repaired, and a callback that closes more groups than
    /// it opened is not detected.
    /// </summary>
    internal static class LayoutGuard
    {
        /// <summary>The outcome of <see cref="Restore"/>.</summary>
        internal enum RestoreResult
        {
            /// <summary>The layout stack is back at the requested depth.</summary>
            Restored,

            /// <summary>The depth could not be read or restored (Unity internals not found or not usable).</summary>
            Unsupported,

            /// <summary>More groups were open than the guard is willing to close; it gave up.</summary>
            DepthCapReached,
        }

        internal const int MaxClosedGroups = 64;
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
        /// <returns>Whether the stack was restored, could not be read or restored, or the group cap was hit.</returns>
        internal static RestoreResult Restore(int depth)
        {
            try
            {
                if (depth < 0)
                {
                    return RestoreResult.Unsupported;
                }

                for (var i = 0; i < MaxClosedGroups; i++)
                {
                    var cache = GetCache();
                    var stack = GetStack(cache);
                    if (stack == null)
                    {
                        return RestoreResult.Unsupported;
                    }

                    if (stack.Count <= depth)
                    {
                        return RestoreResult.Restored;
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

                // The last group closed in the loop may have been the one that brought the stack back to depth.
                var final = GetStack(GetCache());
                if (final == null)
                {
                    return RestoreResult.Unsupported;
                }

                return final.Count <= depth ? RestoreResult.Restored : RestoreResult.DepthCapReached;
            }
            catch
            {
                return RestoreResult.Unsupported;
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
