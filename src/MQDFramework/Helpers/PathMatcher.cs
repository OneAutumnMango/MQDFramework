using System.Collections.Generic;

namespace MQDFramework.Helpers
{
    /// <summary>
    /// Compares a slash-joined hierarchy path with an object's chain of names without building the object's path.
    /// The result is the same as comparing <c>string.Join("/", namesRootToLeaf)</c> with the path, including for
    /// names that themselves contain a slash. It uses no Unity types, so it can be unit tested.
    /// </summary>
    internal static class PathMatcher
    {
        /// <summary>Matches <paramref name="name"/> against the tail of the first <paramref name="end"/> characters of the path.</summary>
        /// <param name="path">The full path.</param>
        /// <param name="end">The exclusive end of the part of the path still to be matched; moved to where the name starts.</param>
        /// <param name="name">The next name, walking from the leaf towards the root.</param>
        /// <returns><c>true</c> if the name ends the remaining path.</returns>
        internal static bool TryConsumeName(string path, ref int end, string name)
        {
            if (name == null || name.Length > end)
            {
                return false;
            }

            var start = end - name.Length;
            if (string.CompareOrdinal(path, start, name, 0, name.Length) != 0)
            {
                return false;
            }

            end = start;
            return true;
        }

        /// <summary>Consumes the <c>/</c> that must precede a name that has a parent.</summary>
        /// <param name="path">The full path.</param>
        /// <param name="end">The exclusive end of the part of the path still to be matched.</param>
        /// <returns><c>true</c> if a slash was there.</returns>
        internal static bool TryConsumeSeparator(string path, ref int end)
        {
            if (end < 1 || path[end - 1] != '/')
            {
                return false;
            }

            end--;
            return true;
        }

        /// <summary>Tests a whole chain of names, leaf first, against a path.</summary>
        /// <param name="path">The path.</param>
        /// <param name="namesLeafToRoot">The names from the leaf up to the root; must not be empty.</param>
        /// <returns><c>true</c> if the names joined root first with <c>/</c> equal the path.</returns>
        internal static bool Matches(string path, IEnumerable<string> namesLeafToRoot)
        {
            if (path == null || namesLeafToRoot == null)
            {
                return false;
            }

            var end = path.Length;
            var first = true;
            foreach (var name in namesLeafToRoot)
            {
                if (!first && !TryConsumeSeparator(path, ref end))
                {
                    return false;
                }

                if (!TryConsumeName(path, ref end, name))
                {
                    return false;
                }

                first = false;
            }

            return !first && end == 0;
        }
    }
}
