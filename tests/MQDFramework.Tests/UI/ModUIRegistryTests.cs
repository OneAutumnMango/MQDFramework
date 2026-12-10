using System;
using System.Linq;
using MQDFramework.UI;
using Xunit;

namespace MQDFramework.Tests.UI
{
    public class ModUIRegistryTests
    {
        private static readonly Action Noop = () => { };

        private static string[] Names(ModUIRegistry registry)
        {
            return registry.GetAllMods().Select(m => m.ModName).ToArray();
        }

        [Fact]
        public void GetAllMods_sorts_by_priority_then_name()
        {
            var registry = new ModUIRegistry();
            registry.RegisterMod("Zeta", "z", Noop, 50);
            registry.RegisterMod("beta", "b", Noop);
            registry.RegisterMod("Beta", "B", Noop);
            registry.RegisterMod("Alpha", "a", Noop, 200);
            registry.RegisterMod("Omega", "o", Noop, 50);

            Assert.Equal(new[] { "Omega", "Zeta", "Beta", "beta", "Alpha" }, Names(registry));
            Assert.Equal(5, registry.GetAllMods().Count);
        }

        [Fact]
        public void RegisterMod_again_preserves_IsExpanded_and_IsEnabled_and_updates_description_draw_priority_and_resorts()
        {
            var registry = new ModUIRegistry();
            Action firstDraw = () => { };
            Action secondDraw = () => { };
            registry.RegisterMod("A", "first", firstDraw, 10);
            registry.RegisterMod("B", "b", Noop, 20);
            Assert.True(registry.TryGetMod("A", out var original));
            original.IsExpanded = true;
            original.IsEnabled = false;
            Assert.Equal(new[] { "A", "B" }, Names(registry));

            registry.RegisterMod("A", "second", secondDraw, 30);

            Assert.Equal(2, registry.GetAllMods().Count);
            Assert.True(registry.TryGetMod("A", out var again));
            Assert.Same(original, again);
            Assert.True(again.IsExpanded);
            Assert.False(again.IsEnabled);
            Assert.Equal("second", again.Description);
            Assert.Same(secondDraw, again.Draw);
            Assert.Equal(30, again.Priority);
            Assert.Equal(new[] { "B", "A" }, Names(registry));
        }

        [Fact]
        public void RegisterMod_defaults_are_priority_100_enabled_and_collapsed()
        {
            var registry = new ModUIRegistry();
            registry.RegisterMod("A", "desc", Noop);

            Assert.True(registry.TryGetMod("A", out var entry));
            Assert.Equal("A", entry.ModName);
            Assert.Equal("desc", entry.Description);
            Assert.Equal(100, entry.Priority);
            Assert.True(entry.IsEnabled);
            Assert.False(entry.IsExpanded);
        }

        [Fact]
        public void Cache_is_invalidated_on_register_reregister_with_new_priority_and_unregister()
        {
            var registry = new ModUIRegistry();
            Assert.Empty(registry.GetAllMods());

            registry.RegisterMod("B", "b", Noop, 20);
            Assert.Equal(new[] { "B" }, Names(registry));

            registry.RegisterMod("A", "a", Noop, 10);
            Assert.Equal(new[] { "A", "B" }, Names(registry));

            registry.RegisterMod("A", "a", Noop, 30);
            Assert.Equal(new[] { "B", "A" }, Names(registry));

            Assert.True(registry.UnregisterMod("B"));
            Assert.Equal(new[] { "A" }, Names(registry));

            registry.Clear();
            Assert.Empty(registry.GetAllMods());
        }

        [Fact]
        public void GetAllMods_returns_stable_snapshot_that_later_mutation_does_not_change()
        {
            var registry = new ModUIRegistry();
            registry.RegisterMod("A", "a", Noop);
            var before = registry.GetAllMods();

            registry.RegisterMod("B", "b", Noop);

            Assert.Single(before);
            Assert.Equal(2, registry.GetAllMods().Count);
        }

        [Fact]
        public void UnregisterMod_removes_entry_and_returns_false_for_unknown()
        {
            var registry = new ModUIRegistry();
            registry.RegisterMod("A", "a", Noop);

            Assert.False(registry.UnregisterMod("Nope"));
            Assert.True(registry.UnregisterMod("A"));
            Assert.False(registry.UnregisterMod("A"));
            Assert.False(registry.TryGetMod("A", out var entry));
            Assert.Null(entry);
            Assert.Empty(registry.GetAllMods());
        }

        [Fact]
        public void TryGetMod_returns_registered_entry()
        {
            var registry = new ModUIRegistry();
            registry.RegisterMod("A", "desc", Noop, 5);

            Assert.True(registry.TryGetMod("A", out var entry));
            Assert.Equal("A", entry.ModName);
            Assert.Equal("desc", entry.Description);
            Assert.Equal(5, entry.Priority);
            Assert.False(registry.TryGetMod("B", out var missing));
            Assert.Null(missing);
        }

        [Fact]
        public void RegisterMod_rejects_null_or_empty_name()
        {
            var registry = new ModUIRegistry();
            Assert.Throws<ArgumentException>(() => registry.RegisterMod(null, "d", Noop));
            Assert.Throws<ArgumentException>(() => registry.RegisterMod("", "d", Noop));
            Assert.Throws<ArgumentNullException>(() => registry.RegisterMod("A", "d", null));
        }

        [Fact]
        public void GetAllMods_AfterPriorityChange_ReflectsNewOrder()
        {
            var registry = new ModUIRegistry();
            registry.RegisterMod("A", "a", Noop, 10);
            registry.RegisterMod("B", "b", Noop, 20);
            Assert.Equal(new[] { "A", "B" }, Names(registry));

            registry.TryGetMod("A", out var a);
            a.Priority = 30;

            Assert.Equal(new[] { "B", "A" }, Names(registry));
        }

        [Fact]
        public void GetAllMods_AfterModNameChange_ReflectsNewOrder()
        {
            var registry = new ModUIRegistry();
            registry.RegisterMod("A", "a", Noop);
            registry.RegisterMod("B", "b", Noop);
            Assert.Equal(new[] { "A", "B" }, Names(registry));

            registry.TryGetMod("A", out var a);
            a.ModName = "Z";

            Assert.Equal(new[] { "B", "Z" }, Names(registry));
        }
    }
}
