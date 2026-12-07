using System.Collections.Generic;

namespace MQDFramework.Diagnostics
{
    /// <summary>
    /// Engine-neutral snapshot of one object in a scene hierarchy. Built by game-side code and rendered
    /// by <see cref="SceneNodeFormatter"/>.
    /// </summary>
    public sealed class SceneNode
    {
        /// <summary>Display name of the node.</summary>
        public string Name;

        /// <summary>
        /// Whether the node itself is active. Defaults to <c>true</c>. The plugin's <c>SceneDumper</c> fills it from
        /// <c>activeSelf</c>, not active-in-hierarchy, so a child of an inactive parent is still reported as active.
        /// </summary>
        public bool Active = true;

        /// <summary>Type names of the components attached to the node.</summary>
        public List<string> Components = new List<string>();

        /// <summary>Child nodes.</summary>
        public List<SceneNode> Children = new List<SceneNode>();
    }
}
