using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;

namespace MQDFramework.Diagnostics
{
    /// <summary>Limits applied by <see cref="SceneNodeFormatter"/>.</summary>
    public sealed class SceneFormatOptions
    {
        /// <summary>
        /// Deepest level that is shown; roots are at depth 0, so nodes at a depth greater than this are omitted.
        /// Defaults to 8. Values above an internal limit of 256 are clamped.
        /// </summary>
        public int MaxDepth = 8;

        /// <summary>Maximum number of nodes shown in total; further nodes are omitted. Defaults to 20000.</summary>
        public int MaxNodes = 20000;

        /// <summary>
        /// Number of nodes the caller already left out when it built the tree (for example to bound memory).
        /// It is added to the omitted count shown in the <c>(truncated: N nodes omitted)</c> footer and the JSON
        /// <c>truncated</c> field. Defaults to 0; negative values are treated as 0. The shown count is clamped to
        /// <see cref="int.MaxValue"/>.
        /// </summary>
        public int OmittedNodes;
    }

    /// <summary>
    /// Renders <see cref="SceneNode"/> hierarchies as indented text or compact JSON. Traversal is iterative,
    /// so arbitrarily deep hierarchies cannot overflow the stack; output is bounded by
    /// <see cref="SceneFormatOptions"/>. A node reachable more than once (a shared or cyclic graph) is shown once.
    /// Lines are separated by <c>\n</c>.
    /// </summary>
    public static class SceneNodeFormatter
    {
        // Text indents two spaces per level, so output size grows quadratically with depth; cap it.
        private const int HardMaxDepth = 256;

        private sealed class ReferenceComparer : IEqualityComparer<SceneNode>
        {
            public bool Equals(SceneNode x, SceneNode y)
            {
                return ReferenceEquals(x, y);
            }

            public int GetHashCode(SceneNode obj)
            {
                return RuntimeHelpers.GetHashCode(obj);
            }
        }

        private sealed class Frame
        {
            public SceneNode Node;
            public List<SceneNode> Children;
            public int Depth;
            public int Index;
            public int Emitted;
        }

        /// <summary>
        /// Formats the hierarchy as text: one line per node,
        /// <c>{2*depth spaces}{Name}[ [inactive]][ (Component, ...)]</c>, followed by a
        /// <c>(truncated: N nodes omitted)</c> line when limits omitted any nodes.
        /// </summary>
        /// <param name="roots">Root nodes; may be <c>null</c>.</param>
        /// <param name="o">Limits; <c>null</c> uses the defaults.</param>
        /// <returns>The text, without a trailing newline.</returns>
        public static string ToText(IEnumerable<SceneNode> roots, SceneFormatOptions o = null)
        {
            var sb = new StringBuilder();
            bool anyLine = false;
            long omitted = Walk(
                roots,
                o,
                (node, depth, first) =>
                {
                    if (anyLine)
                    {
                        sb.Append('\n');
                    }

                    anyLine = true;
                    sb.Append(' ', depth * 2);
                    AppendEscapedLine(sb, node.Name);
                    if (!node.Active)
                    {
                        sb.Append(" [inactive]");
                    }

                    var components = VisibleComponents(node);
                    if (components.Count > 0)
                    {
                        sb.Append(" (").Append(string.Join(", ", components)).Append(')');
                    }
                },
                null);

            if (omitted > 0)
            {
                if (anyLine)
                {
                    sb.Append('\n');
                }

                sb.Append("(truncated: ").Append(Clamp(omitted)).Append(" nodes omitted)");
            }

            return sb.ToString();
        }

        /// <summary>
        /// Formats the hierarchy as compact JSON:
        /// <c>{"truncated":N,"roots":[{"name":..,"active":..,"components":[..],"children":[..]}]}</c>,
        /// where <c>truncated</c> is the number of omitted nodes.
        /// </summary>
        /// <param name="roots">Root nodes; may be <c>null</c>.</param>
        /// <param name="o">Limits; <c>null</c> uses the defaults.</param>
        /// <returns>The JSON text.</returns>
        public static string ToJson(IEnumerable<SceneNode> roots, SceneFormatOptions o = null)
        {
            var body = new StringBuilder();
            long omitted = Walk(
                roots,
                o,
                (node, depth, first) =>
                {
                    if (!first)
                    {
                        body.Append(',');
                    }

                    body.Append("{\"name\":");
                    AppendJsonString(body, node.Name);
                    body.Append(",\"active\":").Append(node.Active ? "true" : "false");
                    body.Append(",\"components\":[");
                    var components = VisibleComponents(node);
                    for (int i = 0; i < components.Count; i++)
                    {
                        if (i > 0)
                        {
                            body.Append(',');
                        }

                        AppendJsonString(body, components[i]);
                    }

                    body.Append("],\"children\":[");
                },
                (node, depth) => body.Append("]}"));

            var result = new StringBuilder();
            result.Append("{\"truncated\":").Append(Clamp(omitted)).Append(",\"roots\":[").Append(body).Append("]}");
            return result.ToString();
        }

        private static int Clamp(long omitted)
        {
            return (int)Math.Min(omitted, int.MaxValue);
        }

        // A name with a line break would split its text line in two; show it as a backslash escape instead.
        private static void AppendEscapedLine(StringBuilder sb, string value)
        {
            if (value == null)
            {
                return;
            }

            foreach (char c in value)
            {
                if (c == '\n')
                {
                    sb.Append("\\n");
                }
                else if (c == '\r')
                {
                    sb.Append("\\r");
                }
                else
                {
                    sb.Append(c);
                }
            }
        }

        private static List<string> VisibleComponents(SceneNode node)
        {
            var result = new List<string>();
            if (node.Components != null)
            {
                foreach (var c in node.Components)
                {
                    if (c != null)
                    {
                        result.Add(c);
                    }
                }
            }

            return result;
        }

        private delegate void EnterHandler(SceneNode node, int depth, bool firstSibling);

        private delegate void LeaveHandler(SceneNode node, int depth);

        /// <summary>
        /// Pre-order walk with an explicit stack. Calls <paramref name="enter"/> for each shown node and
        /// <paramref name="leave"/> after its children. Returns the number of nodes not shown.
        /// </summary>
        private static long Walk(IEnumerable<SceneNode> roots, SceneFormatOptions options, EnterHandler enter, LeaveHandler leave)
        {
            var effective = options ?? new SceneFormatOptions();
            int maxDepth = Math.Min(effective.MaxDepth, HardMaxDepth);
            int maxNodes = effective.MaxNodes;
            var seen = new HashSet<SceneNode>(new ReferenceComparer());
            var stack = new Stack<Frame>();
            stack.Push(new Frame { Node = null, Children = roots == null ? new List<SceneNode>() : new List<SceneNode>(roots), Depth = -1 });
            int shown = 0;
            long omitted = Math.Max(0, effective.OmittedNodes);

            while (stack.Count > 0)
            {
                var top = stack.Peek();
                if (top.Index >= top.Children.Count)
                {
                    stack.Pop();
                    if (top.Node != null && leave != null)
                    {
                        leave(top.Node, top.Depth);
                    }

                    continue;
                }

                var child = top.Children[top.Index++];
                if (child == null || seen.Contains(child))
                {
                    continue;
                }

                int depth = top.Depth + 1;
                if (depth > maxDepth || shown >= maxNodes)
                {
                    omitted += CountSubtree(child, seen);
                    continue;
                }

                seen.Add(child);
                shown++;
                enter(child, depth, top.Emitted++ == 0);
                stack.Push(new Frame { Node = child, Children = child.Children ?? new List<SceneNode>(), Depth = depth });
            }

            return omitted;
        }

        private static int CountSubtree(SceneNode start, HashSet<SceneNode> seen)
        {
            int count = 0;
            var pending = new Stack<SceneNode>();
            pending.Push(start);
            while (pending.Count > 0)
            {
                var node = pending.Pop();
                if (node == null || !seen.Add(node))
                {
                    continue;
                }

                count++;
                if (node.Children != null)
                {
                    foreach (var c in node.Children)
                    {
                        pending.Push(c);
                    }
                }
            }

            return count;
        }

        private static void AppendJsonString(StringBuilder sb, string value)
        {
            sb.Append('"');
            if (value != null)
            {
                foreach (char c in value)
                {
                    switch (c)
                    {
                        case '"':
                            sb.Append("\\\"");
                            break;
                        case '\\':
                            sb.Append("\\\\");
                            break;
                        case '\n':
                            sb.Append("\\n");
                            break;
                        case '\r':
                            sb.Append("\\r");
                            break;
                        case '\t':
                            sb.Append("\\t");
                            break;
                        default:
                            if (c < 0x20)
                            {
                                sb.Append("\\u").Append(((int)c).ToString("x4"));
                            }
                            else
                            {
                                sb.Append(c);
                            }

                            break;
                    }
                }
            }

            sb.Append('"');
        }
    }
}
