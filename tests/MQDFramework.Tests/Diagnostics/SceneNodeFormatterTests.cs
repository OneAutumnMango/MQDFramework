using MQDFramework.Diagnostics;
using Xunit;

namespace MQDFramework.Tests.Diagnostics
{
    public class SceneNodeFormatterTests
    {
        private static SceneNode Node(string name, bool active = true, string[] components = null, params SceneNode[] children)
        {
            var n = new SceneNode { Name = name, Active = active };
            if (components != null)
            {
                n.Components.AddRange(components);
            }

            n.Children.AddRange(children);
            return n;
        }

        private static SceneNode Chain(int length)
        {
            var root = new SceneNode { Name = "n0" };
            var current = root;
            for (int i = 1; i < length; i++)
            {
                var next = new SceneNode { Name = "n" + i };
                current.Children.Add(next);
                current = next;
            }

            return root;
        }

        private static SceneNode Wide(int count)
        {
            var root = new SceneNode { Name = "root" };
            for (int i = 0; i < count; i++)
            {
                root.Children.Add(new SceneNode { Name = "c" + i });
            }

            return root;
        }

        [Fact]
        public void ToText_indents_children_marks_inactive_and_lists_components()
        {
            var tree = Node(
                "Root",
                true,
                new[] { "Transform", "Camera" },
                Node("Child", false, new[] { "Transform" }, Node("Leaf")),
                Node("Other"));

            var text = SceneNodeFormatter.ToText(new[] { tree });

            Assert.Equal("Root (Transform, Camera)\n  Child [inactive] (Transform)\n    Leaf\n  Other", text);
        }

        [Fact]
        public void ToText_lists_multiple_roots_at_depth_zero()
        {
            var text = SceneNodeFormatter.ToText(new[] { Node("A"), Node("B") });

            Assert.Equal("A\nB", text);
        }

        [Fact]
        public void ToText_of_no_roots_is_empty()
        {
            Assert.Equal(string.Empty, SceneNodeFormatter.ToText(new SceneNode[0]));
            Assert.Equal(string.Empty, SceneNodeFormatter.ToText(null));
        }

        [Fact]
        public void ToText_omits_nodes_deeper_than_MaxDepth_and_appends_truncated_footer()
        {
            var tree = Node("A", true, null, Node("B", true, null, Node("C", true, null, Node("D")), Node("E")));

            var text = SceneNodeFormatter.ToText(new[] { tree }, new SceneFormatOptions { MaxDepth = 1 });

            Assert.Equal("A\n  B\n(truncated: 3 nodes omitted)", text);
        }

        [Fact]
        public void ToText_MaxDepth_zero_shows_roots_only()
        {
            var text = SceneNodeFormatter.ToText(new[] { Node("A", true, null, Node("B")) }, new SceneFormatOptions { MaxDepth = 0 });

            Assert.Equal("A\n(truncated: 1 nodes omitted)", text);
        }

        [Fact]
        public void ToText_stops_at_MaxNodes_and_reports_omitted_count()
        {
            var text = SceneNodeFormatter.ToText(new[] { Wide(9) }, new SceneFormatOptions { MaxNodes = 4 });

            Assert.Equal("root\n  c0\n  c1\n  c2\n(truncated: 6 nodes omitted)", text);
        }

        [Fact]
        public void ToText_MaxNodes_counts_whole_omitted_subtrees()
        {
            var tree = Node("A", true, null, Node("B", true, null, Node("C"), Node("D")), Node("E", true, null, Node("F")));

            var text = SceneNodeFormatter.ToText(new[] { tree }, new SceneFormatOptions { MaxNodes = 2 });

            Assert.Equal("A\n  B\n(truncated: 4 nodes omitted)", text);
        }

        [Fact]
        public void OmittedNodes_is_added_to_the_truncated_count_in_text_and_json()
        {
            var roots = new[] { Node("A") };
            var options = new SceneFormatOptions { OmittedNodes = 5 };

            Assert.Equal("A\n(truncated: 5 nodes omitted)", SceneNodeFormatter.ToText(roots, options));
            Assert.StartsWith("{\"truncated\":5,", SceneNodeFormatter.ToJson(roots, options));
            Assert.Equal("A\n(truncated: 6 nodes omitted)", SceneNodeFormatter.ToText(new[] { Node("A", true, null, Node("B")) }, new SceneFormatOptions { MaxDepth = 0, OmittedNodes = 5 }));
            Assert.Equal("A", SceneNodeFormatter.ToText(roots, new SceneFormatOptions { OmittedNodes = -3 }));
        }

        [Fact]
        public void ToText_without_truncation_has_no_footer()
        {
            var text = SceneNodeFormatter.ToText(new[] { Node("A", true, null, Node("B")) });

            Assert.DoesNotContain("truncated", text);
        }

        [Fact]
        public void ToText_handles_hierarchy_50000_deep_without_stack_overflow_or_quadratic_output()
        {
            var text = SceneNodeFormatter.ToText(new[] { Chain(50000) }, new SceneFormatOptions { MaxDepth = int.MaxValue, MaxNodes = int.MaxValue });

            // depth is clamped to 256 internally: 257 nodes shown, the rest omitted
            Assert.StartsWith("n0\n  n1\n", text);
            Assert.True(text.Length < 200000);
            Assert.EndsWith("(truncated: 49743 nodes omitted)", text);
        }

        [Fact]
        public void ToText_with_default_options_reports_nodes_below_depth_limit_for_deep_hierarchy()
        {
            var text = SceneNodeFormatter.ToText(new[] { Chain(50000) });

            // default MaxDepth 8 shows depths 0..8 (9 nodes); the rest are omitted
            Assert.EndsWith("(truncated: 49991 nodes omitted)", text);
        }

        [Fact]
        public void ToJson_handles_hierarchy_50000_deep_without_stack_overflow()
        {
            var json = SceneNodeFormatter.ToJson(new[] { Chain(50000) }, new SceneFormatOptions { MaxDepth = int.MaxValue, MaxNodes = int.MaxValue });

            Assert.StartsWith("{\"truncated\":49743,\"roots\":[{\"name\":\"n0\"", json);
            Assert.EndsWith("]}", json);
        }

        [Fact]
        public void ToJson_deep_chain_within_limits_is_balanced()
        {
            var json = SceneNodeFormatter.ToJson(new[] { Chain(200) }, new SceneFormatOptions { MaxDepth = 1000 });

            Assert.StartsWith("{\"truncated\":0,", json);
            Assert.Equal(200, json.Split(new[] { "{\"name\"" }, System.StringSplitOptions.None).Length - 1);
            Assert.Equal(201, json.Split(new[] { "]}" }, System.StringSplitOptions.None).Length - 1);
        }

        [Fact]
        public void Cyclic_node_graph_terminates()
        {
            var a = new SceneNode { Name = "A" };
            var b = new SceneNode { Name = "B" };
            a.Children.Add(b);
            b.Children.Add(a);

            var text = SceneNodeFormatter.ToText(new[] { a }, new SceneFormatOptions { MaxDepth = int.MaxValue, MaxNodes = int.MaxValue });

            Assert.Equal("A\n  B", text);
        }

        [Fact]
        public void Null_entries_in_children_and_components_are_ignored()
        {
            var a = new SceneNode { Name = "A" };
            a.Children.Add(null);
            a.Children.Add(new SceneNode { Name = null });
            a.Components.Add(null);
            a.Components.Add("T");

            Assert.Equal("A (T)\n  ", SceneNodeFormatter.ToText(new[] { a }));
        }

        [Fact]
        public void ToJson_exact_output_for_two_node_tree()
        {
            var tree = Node("A", true, new[] { "Transform" }, Node("B", false));

            var json = SceneNodeFormatter.ToJson(new[] { tree });

            Assert.Equal(
                "{\"truncated\":0,\"roots\":[{\"name\":\"A\",\"active\":true,\"components\":[\"Transform\"],\"children\":[{\"name\":\"B\",\"active\":false,\"components\":[],\"children\":[]}]}]}",
                json);
        }

        [Fact]
        public void ToJson_separates_siblings_and_roots_with_commas()
        {
            var json = SceneNodeFormatter.ToJson(new[]
            {
                Node("A", true, new[] { "X", "Y" }, Node("B"), Node("C")),
                Node("D"),
            });

            Assert.Equal(
                "{\"truncated\":0,\"roots\":[" +
                "{\"name\":\"A\",\"active\":true,\"components\":[\"X\",\"Y\"],\"children\":[" +
                "{\"name\":\"B\",\"active\":true,\"components\":[],\"children\":[]}," +
                "{\"name\":\"C\",\"active\":true,\"components\":[],\"children\":[]}]}," +
                "{\"name\":\"D\",\"active\":true,\"components\":[],\"children\":[]}]}",
                json);
        }

        [Fact]
        public void ToJson_of_no_roots_is_empty_roots_array()
        {
            Assert.Equal("{\"truncated\":0,\"roots\":[]}", SceneNodeFormatter.ToJson(null));
        }

        [Fact]
        public void ToJson_escapes_quotes_backslashes_newlines_and_control_characters_in_names()
        {
            var tree = Node("a\"b\\c\nd\re\tf\u0001g", true, new[] { "x\"y" });

            var json = SceneNodeFormatter.ToJson(new[] { tree });

            Assert.Equal(
                "{\"truncated\":0,\"roots\":[{\"name\":\"a\\\"b\\\\c\\nd\\re\\tf\\u0001g\",\"active\":true,\"components\":[\"x\\\"y\"],\"children\":[]}]}",
                json);
        }

        [Fact]
        public void ToJson_reports_truncated_count()
        {
            var tree = Node("A", true, null, Node("B", true, null, Node("C"), Node("D")), Node("E"));

            var json = SceneNodeFormatter.ToJson(new[] { tree }, new SceneFormatOptions { MaxDepth = 1 });

            Assert.Equal(
                "{\"truncated\":2,\"roots\":[{\"name\":\"A\",\"active\":true,\"components\":[],\"children\":[" +
                "{\"name\":\"B\",\"active\":true,\"components\":[],\"children\":[]}," +
                "{\"name\":\"E\",\"active\":true,\"components\":[],\"children\":[]}]}]}",
                json);
        }

        [Fact]
        public void ToJson_MaxNodes_reports_omitted_count()
        {
            var json = SceneNodeFormatter.ToJson(new[] { Wide(5) }, new SceneFormatOptions { MaxNodes = 3 });

            Assert.StartsWith("{\"truncated\":3,", json);
            Assert.DoesNotContain("\"c2\"", json);
        }

        [Fact]
        public void Default_options_match_the_documented_values()
        {
            var o = new SceneFormatOptions();

            Assert.Equal(8, o.MaxDepth);
            Assert.Equal(20000, o.MaxNodes);
            var n = new SceneNode();
            Assert.True(n.Active);
            Assert.NotNull(n.Components);
            Assert.NotNull(n.Children);
        }

        [Fact]
        public void Format_NameWithNewline_IsEscaped()
        {
            var text = SceneNodeFormatter.ToText(new[] { Node("a\nb\rc", true, null, Node("child")) });

            Assert.Equal("a\\nb\\rc\n  child", text);
            Assert.DoesNotContain("a\nb", text);
        }

        [Fact]
        public void Format_MaxOmittedNodes_DoesNotOverflow()
        {
            var options = new SceneFormatOptions { MaxDepth = 0, OmittedNodes = int.MaxValue };
            var roots = new[] { Node("A", true, null, Node("B"), Node("C")) };

            var text = SceneNodeFormatter.ToText(roots, options);
            var json = SceneNodeFormatter.ToJson(roots, options);

            Assert.Equal("A\n(truncated: " + int.MaxValue + " nodes omitted)", text);
            Assert.StartsWith("{\"truncated\":" + int.MaxValue + ",", json);
        }
    }
}
