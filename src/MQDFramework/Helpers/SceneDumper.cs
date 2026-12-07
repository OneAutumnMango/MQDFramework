using System;
using System.Collections.Generic;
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
        /// <summary>
        /// Builds nodes for the root objects of every loaded scene plus the <c>DontDestroyOnLoad</c> objects,
        /// down to <paramref name="maxDepth"/> (roots are depth 0). Components are listed by type name;
        /// missing components are skipped. <see cref="SceneNodeFormatter"/> clamps the depth to 256 when
        /// formatting, so deeper levels never show up in a dump.
        /// </summary>
        /// <param name="maxDepth">Deepest level included; a negative value yields no nodes.</param>
        /// <returns>The root nodes.</returns>
        public static List<SceneNode> BuildNodes(int maxDepth)
        {
            var nodes = new List<SceneNode>();
            if (maxDepth < 0)
            {
                return nodes;
            }

            foreach (var go in GetRootObjects())
            {
                nodes.Add(BuildTree(go, maxDepth));
            }

            return nodes;
        }

        /// <summary>
        /// Dumps the scene hierarchy. The depth from <paramref name="options"/> is passed through to the
        /// formatter, which clamps it to 256.
        /// </summary>
        /// <param name="options">Limits; <c>null</c> uses the defaults.</param>
        /// <param name="json">Whether to produce JSON instead of indented text.</param>
        /// <returns>The dump text.</returns>
        public static string Dump(SceneFormatOptions options, bool json)
        {
            options = options ?? new SceneFormatOptions();
            var nodes = BuildNodes(options.MaxDepth);
            return json ? SceneNodeFormatter.ToJson(nodes, options) : SceneNodeFormatter.ToText(nodes, options);
        }

        /// <summary>
        /// Dumps the scene hierarchy to <c>&lt;BepInEx root&gt;/MQDFramework/dumps/scene-yyyyMMdd-HHmmss.txt|json</c>
        /// (UTF-8, no byte order mark). A dump taken within the same second as another of the same kind overwrites it.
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
                var file = "scene-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + (json ? ".json" : ".txt");
                var path = Path.GetFullPath(Path.Combine(dir, file));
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

        private static SceneNode BuildTree(GameObject root, int maxDepth)
        {
            // Iterative so a deep hierarchy cannot overflow the stack.
            var rootNode = CreateNode(root);
            var pending = new Stack<KeyValuePair<Transform, KeyValuePair<SceneNode, int>>>();
            pending.Push(new KeyValuePair<Transform, KeyValuePair<SceneNode, int>>(
                root.transform, new KeyValuePair<SceneNode, int>(rootNode, 0)));

            while (pending.Count > 0)
            {
                var item = pending.Pop();
                var depth = item.Value.Value;
                if (depth >= maxDepth)
                {
                    continue;
                }

                var parent = item.Key;
                for (var i = 0; i < parent.childCount; i++)
                {
                    var child = parent.GetChild(i);
                    var node = CreateNode(child.gameObject);
                    item.Value.Key.Children.Add(node);
                    pending.Push(new KeyValuePair<Transform, KeyValuePair<SceneNode, int>>(
                        child, new KeyValuePair<SceneNode, int>(node, depth + 1)));
                }
            }

            return rootNode;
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
