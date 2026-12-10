using System;
using MQDFramework.Content;
using Xunit;

namespace MQDFramework.Tests.Content
{
    public class ContentRegistryTests
    {
        [Fact]
        public void Register_free_id_returns_Registered_and_owner_is_found()
        {
            var registry = new ContentRegistry();

            Assert.Equal(ContentRegistration.Registered, registry.Register("sword", "guid.a"));

            Assert.True(registry.TryGetOwner("sword", out var owner));
            Assert.Equal("guid.a", owner);
            Assert.Equal(1, registry.Count);
        }

        [Fact]
        public void Register_same_owner_same_generation_returns_AlreadyRegistered_and_changes_nothing()
        {
            var registry = new ContentRegistry();
            Assert.Equal(ContentRegistration.Registered, registry.Register("sword", "guid.a", 1));

            Assert.Equal(ContentRegistration.AlreadyRegistered, registry.Register("sword", "guid.a", 1));

            Assert.Equal(1, registry.Count);
        }

        [Fact]
        public void Register_same_owner_newer_generation_returns_Replaced()
        {
            var registry = new ContentRegistry();
            registry.Register("sword", "guid.a", 1);

            Assert.Equal(ContentRegistration.Replaced, registry.Register("sword", "guid.a", 2));

            Assert.Equal(1, registry.Count);
        }

        [Fact]
        public void Register_older_generation_after_newer_returns_HeldByNewerGeneration_and_changes_nothing()
        {
            var registry = new ContentRegistry();
            registry.Register("sword", "guid.a", 2);

            Assert.Equal(ContentRegistration.HeldByNewerGeneration, registry.Register("sword", "guid.a", 1));

            Assert.True(registry.TryGetOwner("sword", out var owner));
            Assert.Equal("guid.a", owner);
            Assert.Equal(1, registry.Count);
            Assert.Equal(0, registry.RemoveGeneration("guid.a", 1));
            Assert.Equal(1, registry.RemoveGeneration("guid.a", 2));
        }

        [Fact]
        public void Register_by_other_owner_leaves_first_owners_generation_intact()
        {
            var registry = new ContentRegistry();
            registry.Register("sword", "guid.a", 3);

            Assert.Equal(ContentRegistration.OwnedByOther, registry.Register("sword", "guid.b", 5));

            Assert.Equal(1, registry.RemoveGeneration("guid.a", 3));
        }

        [Fact]
        public void Old_generation_cleanup_does_not_remove_entry_taken_over_by_new_generation()
        {
            var registry = new ContentRegistry();
            registry.Register("sword", "guid.a", 1);
            registry.Register("sword", "guid.a", 2);

            Assert.Equal(0, registry.RemoveGeneration("guid.a", 1));
            Assert.False(registry.Unregister("sword", "guid.a", 1));
            Assert.True(registry.TryGetOwner("sword", out _));

            Assert.Equal(1, registry.RemoveGeneration("guid.a", 2));
            Assert.Equal(0, registry.Count);
        }

        [Fact]
        public void Register_other_owner_returns_OwnedByOther_and_keeps_first_owner()
        {
            var registry = new ContentRegistry();
            registry.Register("sword", "guid.a");

            Assert.Equal(ContentRegistration.OwnedByOther, registry.Register("sword", "guid.b"));

            Assert.True(registry.TryGetOwner("sword", out var owner));
            Assert.Equal("guid.a", owner);
            Assert.Equal(1, registry.Count);
        }

        [Fact]
        public void GetContent_lists_only_that_owners_ids_sorted_ordinal()
        {
            var registry = new ContentRegistry();
            registry.Register("zeta", "guid.a");
            registry.Register("alpha", "guid.a");
            registry.Register("Zeta", "guid.a");
            registry.Register("beta", "guid.a");
            registry.Register("gamma", "guid.b");

            Assert.Equal(new[] { "Zeta", "alpha", "beta", "zeta" }, registry.GetContent("guid.a"));
            Assert.Equal(new[] { "gamma" }, registry.GetContent("guid.b"));
        }

        [Fact]
        public void GetContent_returns_a_new_list_each_call()
        {
            var registry = new ContentRegistry();
            registry.Register("sword", "guid.a");

            var first = registry.GetContent("guid.a");
            var second = registry.GetContent("guid.a");

            Assert.NotSame(first, second);
            ((System.Collections.Generic.IList<string>)first).Clear();
            Assert.Equal(new[] { "sword" }, registry.GetContent("guid.a"));
            Assert.Equal(1, registry.Count);
        }

        [Fact]
        public void GetContent_for_unknown_or_null_owner_returns_empty_list_not_null()
        {
            var registry = new ContentRegistry();
            registry.Register("sword", "guid.a");

            Assert.NotNull(registry.GetContent("guid.unknown"));
            Assert.Empty(registry.GetContent("guid.unknown"));
            Assert.NotNull(registry.GetContent(null));
            Assert.Empty(registry.GetContent(null));
        }

        [Fact]
        public void Unregister_requires_matching_owner_and_generation()
        {
            var registry = new ContentRegistry();
            registry.Register("sword", "guid.a", 1);

            Assert.False(registry.Unregister("sword", "guid.b", 1));
            Assert.False(registry.Unregister("sword", "guid.a", 2));
            Assert.True(registry.TryGetOwner("sword", out _));

            Assert.True(registry.Unregister("sword", "guid.a", 1));
            Assert.False(registry.TryGetOwner("sword", out _));
        }

        [Fact]
        public void RemoveOwner_removes_all_generations_of_that_owner_only_and_returns_count()
        {
            var registry = new ContentRegistry();
            registry.Register("sword", "guid.a", 1);
            registry.Register("shield", "guid.a", 2);
            registry.Register("bow", "guid.b", 1);

            Assert.Equal(2, registry.RemoveOwner("guid.a"));

            Assert.Equal(1, registry.Count);
            Assert.True(registry.TryGetOwner("bow", out var owner));
            Assert.Equal("guid.b", owner);
        }

        [Fact]
        public void Failed_reload_leaves_entries_removable_by_owner()
        {
            var registry = new ContentRegistry();
            registry.Register("sword", "guid.a", 1);
            registry.Register("shield", "guid.a", 1);

            Assert.Equal(2, registry.RemoveOwner("guid.a"));

            Assert.Equal(0, registry.Count);
        }

        [Fact]
        public void Ids_and_owners_are_case_sensitive_ordinal()
        {
            var registry = new ContentRegistry();

            Assert.Equal(ContentRegistration.Registered, registry.Register("Sword", "guid.a"));
            Assert.Equal(ContentRegistration.Registered, registry.Register("sword", "guid.a"));
            Assert.Equal(2, registry.Count);

            Assert.Equal(ContentRegistration.OwnedByOther, registry.Register("sword", "Guid.A"));
            Assert.Empty(registry.GetContent("Guid.A"));
        }

        [Fact]
        public void Register_throws_ArgumentException_for_null_or_empty_id_or_owner_and_lookups_do_not_throw()
        {
            var registry = new ContentRegistry();

            Assert.ThrowsAny<ArgumentException>(() => registry.Register(null, "guid.a"));
            Assert.ThrowsAny<ArgumentException>(() => registry.Register(string.Empty, "guid.a"));
            Assert.ThrowsAny<ArgumentException>(() => registry.Register("x", null));
            Assert.ThrowsAny<ArgumentException>(() => registry.Register("x", string.Empty));

            Assert.False(registry.TryGetOwner(null, out var owner));
            Assert.Null(owner);
            Assert.False(registry.TryGetOwner(string.Empty, out _));
            Assert.False(registry.Unregister(null, "guid.a"));
            Assert.False(registry.Unregister(string.Empty, "guid.a"));
            Assert.False(registry.Unregister("x", null));
            Assert.Equal(0, registry.RemoveOwner(null));
            Assert.Equal(0, registry.RemoveGeneration(null, 1));
            Assert.Equal(0, registry.Count);
        }

        [Fact]
        public void Clear_removes_everything()
        {
            var registry = new ContentRegistry();
            registry.Register("sword", "guid.a");
            registry.Register("bow", "guid.b");

            registry.Clear();

            Assert.Equal(0, registry.Count);
            Assert.False(registry.TryGetOwner("sword", out _));
            Assert.Empty(registry.GetContent("guid.a"));
        }
    }
}
