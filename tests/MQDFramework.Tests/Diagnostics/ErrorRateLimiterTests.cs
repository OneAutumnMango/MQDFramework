using System;
using MQDFramework.Diagnostics;
using Xunit;

namespace MQDFramework.Tests.Diagnostics
{
    public class ErrorRateLimiterTests
    {
        private sealed class FakeClock
        {
            public DateTime Now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            public DateTime Read()
            {
                return Now;
            }
        }

        [Fact]
        public void First_call_for_key_returns_true()
        {
            var clock = new FakeClock();
            var limiter = new ErrorRateLimiter(TimeSpan.FromSeconds(1), clock.Read);

            Assert.True(limiter.ShouldLog("modA"));
        }

        [Fact]
        public void Second_call_within_interval_returns_false()
        {
            var clock = new FakeClock();
            var limiter = new ErrorRateLimiter(TimeSpan.FromSeconds(1), clock.Read);

            Assert.True(limiter.ShouldLog("modA"));
            clock.Now += TimeSpan.FromMilliseconds(999);
            Assert.False(limiter.ShouldLog("modA"));
            Assert.False(limiter.ShouldLog("modA"));
        }

        [Fact]
        public void Call_after_interval_returns_true_again()
        {
            var clock = new FakeClock();
            var limiter = new ErrorRateLimiter(TimeSpan.FromSeconds(1), clock.Read);

            Assert.True(limiter.ShouldLog("modA"));
            clock.Now += TimeSpan.FromSeconds(1);
            Assert.True(limiter.ShouldLog("modA"));
            // The window restarts from the last logged time, not the last attempt.
            clock.Now += TimeSpan.FromMilliseconds(500);
            Assert.False(limiter.ShouldLog("modA"));
            clock.Now += TimeSpan.FromMilliseconds(500);
            Assert.True(limiter.ShouldLog("modA"));
        }

        [Fact]
        public void Clock_going_backwards_does_not_suppress_and_restarts_the_window()
        {
            var clock = new FakeClock();
            var limiter = new ErrorRateLimiter(TimeSpan.FromSeconds(1), clock.Read);

            Assert.True(limiter.ShouldLog("modA"));
            clock.Now -= TimeSpan.FromHours(1);
            Assert.True(limiter.ShouldLog("modA"));
            // The new, earlier time is recorded, so the interval counts from there.
            clock.Now += TimeSpan.FromMilliseconds(500);
            Assert.False(limiter.ShouldLog("modA"));
            clock.Now += TimeSpan.FromMilliseconds(500);
            Assert.True(limiter.ShouldLog("modA"));
        }

        [Fact]
        public void Keys_are_independent()
        {
            var clock = new FakeClock();
            var limiter = new ErrorRateLimiter(TimeSpan.FromSeconds(1), clock.Read);

            Assert.True(limiter.ShouldLog("modA"));
            Assert.True(limiter.ShouldLog("modB"));
            Assert.False(limiter.ShouldLog("modA"));
            Assert.False(limiter.ShouldLog("modB"));
            Assert.True(limiter.ShouldLog("modC"));
        }

        [Fact]
        public void Default_clock_is_used_when_none_given()
        {
            var limiter = new ErrorRateLimiter(TimeSpan.FromHours(1));

            Assert.True(limiter.ShouldLog("k"));
            Assert.False(limiter.ShouldLog("k"));
        }

        [Fact]
        public void Null_key_is_treated_as_empty_key()
        {
            var clock = new FakeClock();
            var limiter = new ErrorRateLimiter(TimeSpan.FromSeconds(1), clock.Read);

            Assert.True(limiter.ShouldLog(null));
            Assert.False(limiter.ShouldLog(null));
            Assert.False(limiter.ShouldLog(string.Empty));
        }
    }
}
