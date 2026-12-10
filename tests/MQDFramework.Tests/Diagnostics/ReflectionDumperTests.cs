using System;
using System.Collections.Generic;
using System.Linq;
using MQDFramework.Diagnostics;
using Xunit;

namespace MQDFramework.Tests.Diagnostics
{
    public class ReflectionDumperTests
    {
        private class Simple
        {
            public int A = 1;
            public string B { get; set; } = "x";
        }

        private class Sample
        {
            public int Count { get; set; } = 3;

            private readonly string _secret = "hidden";

            public string Reveal()
            {
                return _secret;
            }
        }

        private class Thrower
        {
            public int Bad
            {
                get { throw new InvalidOperationException("boom"); }
            }

            public int After { get; set; } = 7;
        }

        private class Inner
        {
            public int Bad
            {
                get { throw new InvalidOperationException("deep"); }
            }

            public int Good { get; set; } = 5;
        }

        private class Middle
        {
            public Inner I = new Inner();
        }

        private class Outer
        {
            public Middle M = new Middle();
        }

        private class SelfRef
        {
            public SelfRef Self;
            public int Tail = 9;

            public SelfRef()
            {
                Self = this;
            }
        }

        private class Ping
        {
            public Pong Other;
        }

        private class Pong
        {
            public Ping Back;
        }

        private class Shared
        {
            public Simple First;
            public Simple Second;
        }

        private class Node
        {
            public string Name;
            public Node Next;
        }

        private class WithText
        {
            public string Text;
        }

        private class WithList
        {
            public List<int> Items;
        }

        private class WithMap
        {
            public Dictionary<string, int> Map = new Dictionary<string, int> { { "a", 1 }, { "b", 2 } };
        }

        private class WithSequence
        {
            public IEnumerable<int> Forever = Count();

            private static IEnumerable<int> Count()
            {
                int i = 0;
                while (true)
                {
                    yield return i++;
                }
            }
        }

        private class ThrowingSequence
        {
            public IEnumerable<int> Seq = Fail();

            private static IEnumerable<int> Fail()
            {
                yield return 1;
                throw new InvalidOperationException("enum");
            }
        }

        private struct BadToStringStruct
        {
            public int X { get; set; }

            public override string ToString()
            {
                throw new InvalidOperationException("nope");
            }
        }

        private struct GoodToStringStruct
        {
            public override string ToString()
            {
                return "(1, 2)";
            }
        }

        private class BadToStringClass
        {
            public int Value = 4;

            public override string ToString()
            {
                throw new InvalidOperationException("nope");
            }
        }

        private class HoldsBad
        {
            public BadToStringStruct S = default(BadToStringStruct);
            public BadToStringClass C = new BadToStringClass();
            public GoodToStringStruct G = default(GoodToStringStruct);
            public int Last = 1;
        }

        private class WithStaticAndIndexer
        {
            public static int StaticValue = 99;
            public int Instance = 1;

            public int this[int i]
            {
                get { return i; }
            }
        }

        private class WithNull
        {
            public string Name = null;
            public Simple Child = null;
        }

        private class Base
        {
            private readonly int _baseSecret = 11;
            public int BaseValue { get; set; } = 12;

            public int ReadSecret()
            {
                return _baseSecret;
            }
        }

        private class Derived : Base
        {
            public int DerivedValue = 13;
        }

        private class Kinds
        {
            public double D = 1.5;
            public bool Flag = true;
            public DayOfWeek Day = DayOfWeek.Friday;
            public Type T = typeof(int);
        }

        private class Linked
        {
            public Linked Next;
        }

        [Fact]
        public void Dumps_public_and_private_fields_and_properties()
        {
            var text = ReflectionDumper.Dump(new Sample());

            Assert.Contains("Count = 3", text);
            Assert.Contains("_secret = hidden", text);
        }

        [Fact]
        public void Output_format_is_type_name_then_indented_members()
        {
            Assert.Equal("Simple\n  A = 1\n  B = x", ReflectionDumper.Dump(new Simple()));
        }

        [Fact]
        public void IncludeNonPublic_false_omits_private_members()
        {
            var text = ReflectionDumper.Dump(new Sample(), new ReflectionDumpOptions { IncludeNonPublic = false });

            Assert.Contains("Count = 3", text);
            Assert.DoesNotContain("_secret", text);
        }

        [Fact]
        public void Inherited_private_members_are_included_without_duplicates()
        {
            var text = ReflectionDumper.Dump(new Derived());

            Assert.Contains("DerivedValue = 13", text);
            Assert.Contains("_baseSecret = 11", text);
            Assert.Single(text.Split('\n'), l => l.Contains("BaseValue = 12"));
        }

        [Fact]
        public void Throwing_getter_prints_throws_marker_and_continues()
        {
            var text = ReflectionDumper.Dump(new Thrower());

            Assert.Contains("Bad = <throws InvalidOperationException>", text);
            Assert.Contains("After = 7", text);
        }

        [Fact]
        public void Throwing_getter_deep_in_nested_object_prints_marker_and_continues()
        {
            var text = ReflectionDumper.Dump(new Outer(), new ReflectionDumpOptions { MaxDepth = 4 });

            Assert.Equal(
                "Outer\n  M = Middle\n    I = Inner\n      Bad = <throws InvalidOperationException>\n      Good = 5",
                text);
        }

        [Fact]
        public void Self_reference_prints_cycle_marker_and_terminates()
        {
            var text = ReflectionDumper.Dump(new SelfRef());

            Assert.Contains("Self = <cycle>", text);
            Assert.Contains("Tail = 9", text);
        }

        [Fact]
        public void Mutual_reference_prints_cycle_marker_and_terminates()
        {
            var ping = new Ping { Other = new Pong() };
            ping.Other.Back = ping;

            var text = ReflectionDumper.Dump(ping, new ReflectionDumpOptions { MaxDepth = 10 });

            Assert.Equal("Ping\n  Other = Pong\n    Back = <cycle>", text);
        }

        [Fact]
        public void Shared_but_acyclic_reference_is_not_reported_as_cycle()
        {
            var shared = new Simple();
            var text = ReflectionDumper.Dump(new Shared { First = shared, Second = shared });

            Assert.DoesNotContain("<cycle>", text);
            Assert.Contains("First = Simple", text);
            Assert.Contains("Second = Simple", text);
        }

        [Fact]
        public void Nesting_beyond_MaxDepth_prints_type_name_only()
        {
            var chain = new Node { Name = "a", Next = new Node { Name = "b", Next = new Node { Name = "c", Next = new Node { Name = "d" } } } };

            var text = ReflectionDumper.Dump(chain);

            Assert.Equal("Node\n  Name = a\n  Next = Node\n    Name = b\n    Next = Node", text);
        }

        [Fact]
        public void MaxDepth_zero_prints_only_the_type_name()
        {
            Assert.Equal("Simple", ReflectionDumper.Dump(new Simple(), new ReflectionDumpOptions { MaxDepth = 0 }));
        }

        [Fact]
        public void Huge_MaxDepth_on_very_long_chain_terminates_without_stack_overflow()
        {
            var head = new Linked();
            var current = head;
            for (int i = 0; i < 100000; i++)
            {
                current.Next = new Linked();
                current = current.Next;
            }

            var text = ReflectionDumper.Dump(head, new ReflectionDumpOptions { MaxDepth = int.MaxValue });

            Assert.True(text.Split('\n').Length < 200);
        }

        [Fact]
        public void String_longer_than_MaxValueLength_is_truncated_with_ellipsis()
        {
            var text = ReflectionDumper.Dump(new WithText { Text = new string('a', 50) }, new ReflectionDumpOptions { MaxValueLength = 10 });

            Assert.Equal("WithText\n  Text = aaaaaaaaaa...", text);
        }

        [Fact]
        public void String_within_MaxValueLength_is_not_truncated()
        {
            var text = ReflectionDumper.Dump(new WithText { Text = "short" }, new ReflectionDumpOptions { MaxValueLength = 5 });

            Assert.Equal("WithText\n  Text = short", text);
        }

        [Fact]
        public void Newlines_in_strings_are_escaped_so_lines_stay_intact()
        {
            var text = ReflectionDumper.Dump(new WithText { Text = "a\r\nb" });

            Assert.Equal("WithText\n  Text = a\\r\\nb", text);
        }

        [Fact]
        public void Collection_shows_first_MaxCollectionItems_then_more_marker()
        {
            var text = ReflectionDumper.Dump(new WithList { Items = Enumerable.Range(0, 25).ToList() });

            Assert.Contains("Items = List<Int32>", text);
            Assert.Contains("[19] = 19", text);
            Assert.DoesNotContain("[20] =", text);
            Assert.Contains("(5 more)", text);
        }

        [Fact]
        public void Collection_within_limit_has_no_more_marker()
        {
            var text = ReflectionDumper.Dump(new WithList { Items = new List<int> { 4, 5 } });

            Assert.Equal("WithList\n  Items = List<Int32>\n    [0] = 4\n    [1] = 5", text);
        }

        [Fact]
        public void Dictionary_shows_keyed_entries()
        {
            var text = ReflectionDumper.Dump(new WithMap());

            Assert.Equal("WithMap\n  Map = Dictionary<String, Int32>\n    [a] = 1\n    [b] = 2", text);
        }

        [Fact]
        public void Dictionary_respects_MaxCollectionItems()
        {
            var map = new WithMap();
            var text = ReflectionDumper.Dump(map, new ReflectionDumpOptions { MaxCollectionItems = 1 });

            Assert.Equal("WithMap\n  Map = Dictionary<String, Int32>\n    [a] = 1\n    (1 more)", text);
        }

        [Fact]
        public void Infinite_enumerable_terminates_with_bounded_more_marker()
        {
            var text = ReflectionDumper.Dump(new WithSequence(), new ReflectionDumpOptions { MaxCollectionItems = 3 });

            Assert.Contains("[2] = 2", text);
            Assert.DoesNotContain("[3] =", text);
            Assert.Contains("+ more)", text);
        }

        [Fact]
        public void Throwing_enumerable_prints_marker_after_items_already_read()
        {
            var text = ReflectionDumper.Dump(new ThrowingSequence());

            Assert.Contains("[0] = 1", text);
            Assert.Contains("<throws InvalidOperationException>", text);
        }

        [Fact]
        public void Huge_collection_with_unbounded_options_is_capped_by_line_limit()
        {
            var text = ReflectionDumper.Dump(
                new WithList { Items = Enumerable.Range(0, 50000).ToList() },
                new ReflectionDumpOptions { MaxCollectionItems = int.MaxValue });

            var lines = text.Split('\n');
            Assert.True(lines.Length < 20000);
            Assert.Equal("... (output truncated)", lines[lines.Length - 1]);
        }

        [Fact]
        public void Struct_with_throwing_ToString_prints_safe_marker_and_continues()
        {
            var text = ReflectionDumper.Dump(new HoldsBad());

            Assert.Contains("S = <ToString throws InvalidOperationException>", text);
            Assert.Contains("G = (1, 2)", text);
            Assert.Contains("Last = 1", text);
        }

        [Fact]
        public void Class_with_throwing_ToString_does_not_crash_and_prints_type_name()
        {
            var text = ReflectionDumper.Dump(new HoldsBad());

            Assert.Contains("C = BadToStringClass", text);
            Assert.Contains("Value = 4", text);
        }

        [Fact]
        public void Root_with_throwing_ToString_does_not_crash()
        {
            var text = ReflectionDumper.Dump(new BadToStringClass());

            Assert.Equal("BadToStringClass\n  Value = 4", text);
        }

        [Fact]
        public void Static_members_and_indexers_are_skipped()
        {
            var text = ReflectionDumper.Dump(new WithStaticAndIndexer());

            Assert.Equal("WithStaticAndIndexer\n  Instance = 1", text);
        }

        [Fact]
        public void Null_members_print_null()
        {
            Assert.Equal("WithNull\n  Name = null\n  Child = null", ReflectionDumper.Dump(new WithNull()));
        }

        [Fact]
        public void Primitives_enums_and_types_use_invariant_text()
        {
            var text = ReflectionDumper.Dump(new Kinds());

            Assert.Contains("D = 1.5", text);
            Assert.Contains("Flag = True", text);
            Assert.Contains("Day = Friday", text);
            Assert.Contains("T = System.Int32", text);
        }

        [Fact]
        public void Null_target_returns_null_text()
        {
            Assert.Equal("null", ReflectionDumper.Dump(null));
        }

        [Fact]
        public void Default_options_match_the_documented_values()
        {
            var o = new ReflectionDumpOptions();

            Assert.Equal(2, o.MaxDepth);
            Assert.Equal(200, o.MaxValueLength);
            Assert.Equal(20, o.MaxCollectionItems);
            Assert.True(o.IncludeNonPublic);
        }

        private sealed class ThrowingTypeName : System.Reflection.TypeDelegator
        {
            public ThrowingTypeName()
                : base(typeof(int))
            {
            }

            public override string ToString()
            {
                throw new TypeLoadException("cannot load type");
            }
        }

        [Fact]
        public void Dump_ThrowingPropertyGetter_DoesNotThrow_AndNamesException()
        {
            var text = ReflectionDumper.Dump(new Thrower());

            Assert.Contains("Bad = <throws InvalidOperationException>", text);
            Assert.Contains("After = 7", text);
        }

        [Fact]
        public void Dump_TargetWhoseInspectionThrows_ReturnsFailureLine_InsteadOfThrowing()
        {
            var text = ReflectionDumper.Dump(new ThrowingTypeName());

            Assert.Equal("(dump failed: TypeLoadException: cannot load type)", text);
        }
    }
}
