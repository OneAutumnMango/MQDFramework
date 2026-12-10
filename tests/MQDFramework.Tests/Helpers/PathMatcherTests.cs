using System.Linq;
using MQDFramework.Helpers;
using Xunit;

namespace MQDFramework.Tests.Helpers
{
    public class PathMatcherTests
    {
        // The matcher must agree with the old definition: string.Join("/", rootToLeaf) == path.
        private static bool Reference(string path, params string[] rootToLeaf)
        {
            return string.Join("/", rootToLeaf) == path;
        }

        private static bool Matcher(string path, params string[] rootToLeaf)
        {
            return PathMatcher.Matches(path, rootToLeaf.Reverse());
        }

        [Theory]
        [InlineData("Root/Child/Leaf", new[] { "Root", "Child", "Leaf" })]
        [InlineData("Root", new[] { "Root" })]
        [InlineData("Root/Child", new[] { "Root", "Child", "Leaf" })]
        [InlineData("Child/Leaf", new[] { "Root", "Child", "Leaf" })]
        [InlineData("Root/Child/Leaf/Extra", new[] { "Root", "Child", "Leaf" })]
        [InlineData("a/b", new[] { "a/b" })]
        [InlineData("a/b", new[] { "a", "b" })]
        [InlineData("a/b/c", new[] { "a/b", "c" })]
        [InlineData("a/b/c", new[] { "a", "b/c" })]
        [InlineData("a/b/c", new[] { "a/b/c" })]
        [InlineData("a/b/c", new[] { "a", "b", "c" })]
        [InlineData("/a", new[] { "", "a" })]
        [InlineData("a/", new[] { "a", "" })]
        [InlineData("a//b", new[] { "a", "", "b" })]
        [InlineData("a", new[] { "b" })]
        [InlineData("ab", new[] { "b" })]
        [InlineData("Root/Child", new[] { "Root", "Chil" })]
        [InlineData("x/Root", new[] { "Root" })]
        public void Agrees_with_joining_the_names(string path, string[] rootToLeaf)
        {
            Assert.Equal(Reference(path, rootToLeaf), Matcher(path, rootToLeaf));
        }

        [Fact]
        public void A_name_containing_a_slash_still_matches_the_joined_path()
        {
            Assert.True(Matcher("a/b/c", "a/b", "c"));
            Assert.True(Matcher("a/b", "a/b"));
        }

        [Fact]
        public void Case_is_significant()
        {
            Assert.False(Matcher("root/child", "Root", "Child"));
        }

        [Fact]
        public void Null_or_empty_chain_does_not_match()
        {
            Assert.False(PathMatcher.Matches("a", new string[0]));
            Assert.False(PathMatcher.Matches(null, new[] { "a" }));
            Assert.False(PathMatcher.Matches("a", null));
        }
    }
}
