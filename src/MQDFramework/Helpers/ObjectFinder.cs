using System.Collections.Generic;
using UnityEngine;

namespace MQDFramework.Helpers
{
    /// <summary>
    /// Finds scene objects, including inactive and <c>DontDestroyOnLoad</c> ones. Only objects that live in a
    /// scene are considered; prefab assets and other non-scene objects are never returned.
    /// </summary>
    public static class ObjectFinder
    {
        /// <summary>Finds all scene objects of a type.</summary>
        /// <typeparam name="T">A <see cref="GameObject"/> or <see cref="Component"/> type; other types never match, as they do not belong to a scene.</typeparam>
        /// <param name="includeInactive">Whether objects that are not active in the hierarchy are included.</param>
        /// <returns>The matches, in no guaranteed order.</returns>
        public static List<T> FindByType<T>(bool includeInactive = true)
            where T : UnityEngine.Object
        {
            var result = new List<T>();
            foreach (var obj in Resources.FindObjectsOfTypeAll<T>())
            {
                if (obj == null)
                {
                    continue;
                }

                var go = obj as GameObject;
                if (go == null)
                {
                    var component = obj as Component;
                    go = component == null ? null : component.gameObject;
                }

                if (IsSceneObject(go, includeInactive))
                {
                    result.Add(obj);
                }
            }

            return result;
        }

        /// <summary>Finds all scene GameObjects with exactly the given name.</summary>
        /// <param name="name">The name to match (case-sensitive).</param>
        /// <param name="includeInactive">Whether objects that are not active in the hierarchy are included.</param>
        /// <returns>The matches, in no guaranteed order.</returns>
        public static List<GameObject> FindByName(string name, bool includeInactive = true)
        {
            var result = new List<GameObject>();
            foreach (var go in FindByType<GameObject>(includeInactive))
            {
                if (go.name == name)
                {
                    result.Add(go);
                }
            }

            return result;
        }

        /// <summary>
        /// Finds a scene GameObject by its slash-joined hierarchy path, for example <c>Root/Child/Leaf</c>.
        /// Names are matched exactly; if several objects share the path, an arbitrary one of them is returned.
        /// </summary>
        /// <param name="path">The path as produced by <see cref="GetPath"/>.</param>
        /// <param name="includeInactive">Whether objects that are not active in the hierarchy are included.</param>
        /// <returns>A matching object, or <c>null</c> if there is none.</returns>
        public static GameObject FindByPath(string path, bool includeInactive = true)
        {
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            foreach (var go in FindByType<GameObject>(includeInactive))
            {
                if (PathMatches(go, path))
                {
                    return go;
                }
            }

            return null;
        }

        // Same result as GetPath(go) == path, without building a path string for every scanned object.
        private static bool PathMatches(GameObject go, string path)
        {
            var end = path.Length;
            var t = go.transform;
            while (true)
            {
                if (!PathMatcher.TryConsumeName(path, ref end, t.name))
                {
                    return false;
                }

                var parent = t.parent;
                if (parent == null)
                {
                    return end == 0;
                }

                if (!PathMatcher.TryConsumeSeparator(path, ref end))
                {
                    return false;
                }

                t = parent;
            }
        }

        /// <summary>Builds the slash-joined path of names from the root down to an object.</summary>
        /// <param name="go">The object; may be <c>null</c> or destroyed.</param>
        /// <returns>The path, or an empty string for a null or destroyed object.</returns>
        public static string GetPath(GameObject go)
        {
            if (go == null)
            {
                return string.Empty;
            }

            var names = new List<string>();
            for (var t = go.transform; t != null; t = t.parent)
            {
                names.Add(t.name);
            }

            names.Reverse();
            return string.Join("/", names.ToArray());
        }

        private static bool IsSceneObject(GameObject go, bool includeInactive)
        {
            if (go == null || !go.scene.IsValid())
            {
                return false;
            }

            return includeInactive || go.activeInHierarchy;
        }
    }
}
