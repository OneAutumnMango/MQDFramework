using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MQDFramework.Logging;
using MQDFramework.Patching;
using MQDFramework.Tests.Helpers;
using Xunit;

namespace MQDFramework.Tests.Patching
{
    // Runs SafePatch against a real HarmonyX instance (no Unity needed). Patch classes are public nested types so
    // Harmony can reach them; each test uses its own Harmony id.
    public class SafePatchTests
    {
        public static class Target
        {
            [MethodImpl(MethodImplOptions.NoInlining)]
            public static int Value()
            {
                return 1;
            }

            [MethodImpl(MethodImplOptions.NoInlining)]
            public static int Other()
            {
                return 2;
            }
        }

        [HarmonyPatch(typeof(Target), nameof(Target.Value))]
        public static class GoodPatch
        {
            public static void Postfix(ref int __result)
            {
                __result = 10;
            }
        }

        [HarmonyPatch(typeof(Target), nameof(Target.Other))]
        public static class HalfBrokenPatch
        {
            public static void Postfix(ref int __result)
            {
                __result = 20;
            }

            // Resolves fine but cannot be applied: the result type does not match, so Harmony throws while
            // building the patched method, after Other has already been patched.
            [HarmonyPatch(typeof(Target), nameof(Target.Value))]
            [HarmonyPostfix]
            public static void Broken(ref string __result)
            {
            }
        }

        public static class NotAnnotated
        {
            public static void Postfix()
            {
            }
        }

        // [HarmonyPatch] only on the method, not on the class: HarmonyX applies nothing and returns null.
        public static class MethodLevelOnly
        {
            [HarmonyPatch(typeof(Target), nameof(Target.Value))]
            [HarmonyPostfix]
            public static void Postfix(ref int __result)
            {
                __result = 5;
            }
        }

        [HarmonyPatch]
        public static class EmptyAnnotated
        {
        }

        [HarmonyPatch(typeof(Target), nameof(Target.Value))]
        public static class ReverseOnly
        {
            [HarmonyReversePatch]
            public static int Original()
            {
                throw new NotImplementedException("stub");
            }
        }

        private static Harmony NewHarmony(string name)
        {
            return new Harmony("mqdframework.tests.safepatch." + name);
        }

        [Fact]
        public void Applies_a_good_class()
        {
            var harmony = NewHarmony(nameof(Applies_a_good_class));
            try
            {
                var log = new RecordingLog();
                var report = SafePatch.Apply(harmony, new[] { typeof(GoodPatch) }, log);

                Assert.Equal(1, report.AppliedCount);
                Assert.Equal(10, Target.Value());
            }
            finally
            {
                harmony.UnpatchSelf();
            }
        }

        [Fact]
        public void A_failing_class_is_reported_rolled_back_and_does_not_stop_the_rest()
        {
            var harmony = NewHarmony(nameof(A_failing_class_is_reported_rolled_back_and_does_not_stop_the_rest));
            try
            {
                var log = new RecordingLog();
                var report = SafePatch.Apply(harmony, new[] { typeof(HalfBrokenPatch), typeof(GoodPatch) }, log);

                Assert.Equal(1, report.FailedCount);
                Assert.False(report.Results[0].Applied);
                Assert.True(report.Results[1].Applied);
                Assert.Contains("rolled back 2 partially applied", report.Results[0].Error);
                Assert.Equal(2, Target.Other());
                Assert.DoesNotContain(typeof(Target).GetMethod(nameof(Target.Other)), harmony.GetPatchedMethods());
            }
            finally
            {
                harmony.UnpatchSelf();
            }
        }

        [Fact]
        public void A_class_without_annotations_fails_with_the_reworded_message()
        {
            var harmony = NewHarmony(nameof(A_class_without_annotations_fails_with_the_reworded_message));
            var log = new RecordingLog();
            var report = SafePatch.Apply(harmony, new[] { typeof(NotAnnotated) }, log);

            Assert.False(report.Results[0].Applied);
            Assert.Contains("class-level [HarmonyPatch]", report.Results[0].Error);
            Assert.DoesNotContain("not annotated", report.Results[0].Error);
        }

        [Fact]
        public void A_class_with_only_method_level_attributes_fails_and_patches_nothing()
        {
            var harmony = NewHarmony(nameof(A_class_with_only_method_level_attributes_fails_and_patches_nothing));
            var report = SafePatch.Apply(harmony, new[] { typeof(MethodLevelOnly) }, new RecordingLog());

            Assert.False(report.Results[0].Applied);
            Assert.Equal(1, Target.Value());
        }

        [Fact]
        public void A_class_that_patches_no_method_is_applied_with_a_warning_and_a_note()
        {
            var harmony = NewHarmony(nameof(A_class_that_patches_no_method_is_applied_with_a_warning_and_a_note));
            var log = new RecordingLog();
            var report = SafePatch.Apply(harmony, new[] { typeof(EmptyAnnotated) }, log);

            Assert.True(report.Results[0].Applied);
            Assert.Equal("no methods were patched", report.Results[0].Error);
            Assert.True(log.Has(LogLevel.Warning));
        }

        [Fact]
        public void A_reverse_only_class_is_applied_without_the_no_methods_warning()
        {
            var harmony = NewHarmony(nameof(A_reverse_only_class_is_applied_without_the_no_methods_warning));
            try
            {
                var log = new RecordingLog();
                var report = SafePatch.Apply(harmony, new[] { typeof(ReverseOnly) }, log);

                Assert.True(report.Results[0].Applied);
                Assert.Null(report.Results[0].Error);
                Assert.False(log.Has(LogLevel.Warning));
                Assert.Equal(1, ReverseOnly.Original());
            }
            finally
            {
                harmony.UnpatchSelf();
            }
        }

        [Fact]
        public void A_null_log_and_null_type_do_not_throw()
        {
            var harmony = NewHarmony(nameof(A_null_log_and_null_type_do_not_throw));
            var report = SafePatch.Apply(harmony, new Type[] { null }, null);

            Assert.Equal(1, report.FailedCount);
        }
    }
}
