using System.Linq;
using MQDFramework.Diagnostics;
using Xunit;

namespace MQDFramework.Tests.Diagnostics
{
    public class PluginListFormatterTests
    {
        [Fact]
        public void Format_null_returns_empty()
        {
            Assert.Empty(PluginListFormatter.Format(null));
        }

        [Fact]
        public void Format_empty_returns_empty()
        {
            Assert.Empty(PluginListFormatter.Format(new PluginSummary[0]));
        }

        [Fact]
        public void Format_line_shape()
        {
            var lines = PluginListFormatter.Format(new[] { new PluginSummary("Alpha", "1.2.3", "com.a.alpha") });

            Assert.Equal(new[] { "Alpha v1.2.3 (com.a.alpha)" }, lines.ToArray());
        }

        [Fact]
        public void Format_sorts_by_name_ignoring_case()
        {
            var lines = PluginListFormatter.Format(new[]
            {
                new PluginSummary("beta", "1", "g.b"),
                new PluginSummary("Alpha", "1", "g.a"),
                new PluginSummary("gamma", "1", "g.c"),
            });

            Assert.Equal(new[] { "Alpha v1 (g.a)", "beta v1 (g.b)", "gamma v1 (g.c)" }, lines.ToArray());
        }

        [Fact]
        public void Format_same_name_orders_by_guid_ordinal()
        {
            var lines = PluginListFormatter.Format(new[]
            {
                new PluginSummary("X", "1", "b.x"),
                new PluginSummary("X", "1", "a.x"),
            });

            Assert.Equal(new[] { "X v1 (a.x)", "X v1 (b.x)" }, lines.ToArray());
        }

        [Fact]
        public void Format_skips_null_entries()
        {
            var lines = PluginListFormatter.Format(new[] { null, new PluginSummary("A", "1", "g"), null });

            Assert.Equal(new[] { "A v1 (g)" }, lines.ToArray());
        }

        [Fact]
        public void Format_empty_name_falls_back_to_guid()
        {
            var lines = PluginListFormatter.Format(new[] { new PluginSummary("", "1.0", "g.id") });

            Assert.Equal(new[] { "g.id v1.0 (g.id)" }, lines.ToArray());
        }

        [Fact]
        public void Format_empty_version_omits_v_part()
        {
            var lines = PluginListFormatter.Format(new[] { new PluginSummary("N", null, "g") });

            Assert.Equal(new[] { "N (g)" }, lines.ToArray());
        }

        [Fact]
        public void Format_all_fields_empty_does_not_throw()
        {
            var lines = PluginListFormatter.Format(new[] { new PluginSummary("", "", "") });

            Assert.Single(lines);
            Assert.NotNull(lines[0]);
        }
    }
}
