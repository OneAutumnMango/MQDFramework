using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using BepInEx;
using MQDFramework.Diagnostics;
using MQDFramework.Logging;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MQDFramework.Helpers
{
    /// <summary>
    /// Dumps the scene hierarchy as text or JSON. Only scene objects are covered (no prefab assets);
    /// dumps run on demand and never automatically.
    /// </summary>
    public static class SceneDumper
    {
        private const int MaxDepthCeiling = 256;

        /// <summary>
        /// Builds nodes for the root objects of every loaded scene plus the <c>DontDestroyOnLoad</c> objects,
        /// down to <paramref name="maxDepth"/> (roots are depth 0), without a node limit. Components are listed
        /// by type name; missing components are skipped. <see cref="SceneNode.Active"/> is the object's <c>activeSelf</c>,
        /// not its active-in-hierarchy state, so children of an inactive parent show as active. <see cref="SceneNodeFormatter"/> clamps the depth to 256
        /// when formatting, so deeper levels never show up in a dump.
        /// </summary>
        /// <param name="maxDepth">Deepest level included; a negative value yields no nodes.</param>
        /// <returns>The root nodes.</returns>
        public static List<SceneNode> BuildNodes(int maxDepth)
        {
            int omitted;
            return BuildNodes(maxDepth, int.MaxValue, out omitted);
        }

        /// <summary>Builds nodes like <see cref="BuildNodes(int)"/>, creating at most <paramref name="maxNodes"/> of them.</summary>
        /// <param name="maxDepth">Deepest level included; a negative value yields no nodes.</param>
        /// <param name="maxNodes">Maximum number of nodes created (pre-order, so the first ones in hierarchy order win).</param>
        /// <returns>The root nodes.</returns>
        public static List<SceneNode> BuildNodes(int maxDepth, int maxNodes)
        {
            int omitted;
            return BuildNodes(maxDepth, maxNodes, out omitted);
        }

        /// <summary>
        /// Builds nodes like <see cref="BuildNodes(int, int)"/> and also reports how many objects were left out
        /// because of the depth or node limit. Left-out objects are only counted (transforms are visited, no
        /// components are read and no nodes are created), so memory stays bounded in huge scenes.
        /// </summary>
        /// <param name="maxDepth">Deepest level included; a negative value yields no nodes.</param>
        /// <param name="maxNodes">Maximum number of nodes created.</param>
        /// <param name="omitted">The number of objects that were not turned into nodes.</param>
        /// <returns>The root nodes.</returns>
        public static List<SceneNode> BuildNodes(int maxDepth, int maxNodes, out int omitted)
        {
            var nodes = new List<SceneNode>();
            omitted = 0;
            var shown = 0;
            foreach (var go in GetRootObjects())
            {
                if (maxDepth < 0 || shown >= maxNodes)
                {
                    omitted = Add(omitted, CountTree(go.transform));
                    continue;
                }

                nodes.Add(BuildTree(go, maxDepth, maxNodes, ref shown, ref omitted));
            }

            return nodes;
        }

        /// <summary>
        /// Dumps the scene hierarchy. The depth from <paramref name="options"/> is clamped to 256 (the formatter's
        /// ceiling) before the tree is built, and at most <c>MaxNodes</c> nodes are built; the objects left out are
        /// included in the <c>(truncated: N nodes omitted)</c> footer or the JSON <c>truncated</c> field.
        /// </summary>
        /// <param name="options">Limits; <c>null</c> uses the defaults.</param>
        /// <param name="json">Whether to produce JSON instead of indented text.</param>
        /// <returns>The dump text.</returns>
        public static string Dump(SceneFormatOptions options, bool json)
        {
            options = options ?? new SceneFormatOptions();
            var effective = new SceneFormatOptions
            {
                MaxDepth = Math.Min(options.MaxDepth, MaxDepthCeiling),
                MaxNodes = options.MaxNodes,
            };
            int omitted;
            var nodes = BuildNodes(effective.MaxDepth, effective.MaxNodes, out omitted);
            effective.OmittedNodes = Add(omitted, options.OmittedNodes);
            return json ? SceneNodeFormatter.ToJson(nodes, effective) : SceneNodeFormatter.ToText(nodes, effective);
        }

        /// <summary>
        /// Dumps the scene hierarchy to <c>&lt;BepInEx root&gt;/MQDFramework/dumps/scene-yyyyMMdd-HHmmss.txt|json</c>
        /// (UTF-8, no byte order mark). If the name is taken (same second), <c>-1</c>, <c>-2</c>, ... is appended; an existing dump is never overwritten.
        /// </summary>
        /// <param name="options">Limits; <c>null</c> uses the defaults.</param>
        /// <param name="json">Whether to write JSON instead of indented text.</param>
        /// <returns>The full path of the written file, or <c>null</c> if the dump failed (the failure is logged).</returns>
        public static string DumpToFile(SceneFormatOptions options, bool json)
        {
            try
            {
                var text = Dump(options, json);
                var dir = Path.Combine(Path.Combine(Paths.BepInExRootPath, "MQDFramework"), "dumps");
                Directory.CreateDirectory(dir);
                var stem = "scene-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
                var extension = json ? ".json" : ".txt";
                var path = Path.GetFullPath(Path.Combine(dir, stem + extension));
                for (var n = 1; File.Exists(path); n++)
                {
                    path = Path.GetFullPath(Path.Combine(dir, stem + "-" + n.ToString(CultureInfo.InvariantCulture) + extension));
                }

                File.WriteAllText(path, text, new UTF8Encoding(false));
                return path;
            }
            catch (Exception ex)
            {
                new BepInExLogAdapter(FrameworkPlugin.Log).Error($"Scene dump failed: {ex}");
                return null;
            }
        }

        private static List<GameObject> GetRootObjects()
        {
            var roots = new List<GameObject>();
            var seenScenes = new HashSet<int>();
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.IsValid() || !scene.isLoaded)
                {
                    continue;
                }

                seenScenes.Add(scene.handle);
                roots.AddRange(scene.GetRootGameObjects());
            }

            // DontDestroyOnLoad objects live in a scene that SceneManager does not enumerate (Unity 2018.4).
            var extra = new List<GameObject>();
            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (go != null && go.scene.IsValid() && go.transform.parent == null && !seenScenes.Contains(go.scene.handle))
                {
                    extra.Add(go);
                }
            }

            extra.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            roots.AddRange(extra);
            return roots;
        }

        private sealed class Frame
        {
            public Transform Transform;
            public SceneNode Node;
            public int Depth;
            public int Index;
        }

        private static int Add(int a, int b)
        {
            var sum = (long)a + b;
            return sum > int.MaxValue ? int.MaxValue : (int)sum;
        }

        // Iterative so a deep hierarchy cannot overflow the stack. Pre-order, so the node limit keeps the first nodes.
        private static SceneNode BuildTree(GameObject root, int maxDepth, int maxNodes, ref int shown, ref int omitted)
        {
            var rootNode = CreateNode(root);
            shown++;
            var stack = new Stack<Frame>();
            stack.Push(new Frame { Transform = root.transform, Node = rootNode, Depth = 0 });
            while (stack.Count > 0)
            {
                var top = stack.Peek();
                if (top.Index >= top.Transform.childCount)
                {
                    stack.Pop();
                    continue;
                }

                var child = top.Transform.GetChild(top.Index++);
                if (top.Depth + 1 > maxDepth || shown >= maxNodes)
                {
                    omitted = Add(omitted, CountTree(child));
                    continue;
                }

                var node = CreateNode(child.gameObject);
                shown++;
                top.Node.Children.Add(node);
                stack.Push(new Frame { Transform = child, Node = node, Depth = top.Depth + 1 });
            }

            return rootNode;
        }

        // Counts a transform and all its descendants without creating nodes or reading components.
        private static int CountTree(Transform start)
        {
            var count = 0;
            var pending = new Stack<Transform>();
            pending.Push(start);
            while (pending.Count > 0)
            {
                var t = pending.Pop();
                count = Add(count, 1);
                for (var i = 0; i < t.childCount; i++)
                {
                    pending.Push(t.GetChild(i));
                }
            }

            return count;
        }

        private static SceneNode CreateNode(GameObject go)
        {
            var node = new SceneNode { Name = go.name, Active = go.activeSelf };
            foreach (var component in go.GetComponents<Component>())
            {
                if (component != null)
                {
                    node.Components.Add(component.GetType().Name);
                }
            }

            return node;
        }
    }
}
