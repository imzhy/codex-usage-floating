using System;
using System.Collections.Generic;
using ChatGPTUsageFloating.Domain;

namespace ChatGPTUsageFloating.Tests
{
    internal static class LimitWindowTests
    {
        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase("clamps remaining percentage to valid display bounds", ClampsRemaining));
            tests.Add(new TestCase("treats a reached reset timestamp as fully reset", TreatsExpiredAsReset));
        }

        private static void ClampsRemaining()
        {
            var future = new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);
            var now = future.AddMinutes(-1);
            AssertEx.NearlyEqual(100, new LimitWindow(-20, 300, future).RemainingPercent(now));
            AssertEx.NearlyEqual(0, new LimitWindow(130, 300, future).RemainingPercent(now));
        }

        private static void TreatsExpiredAsReset()
        {
            var reset = new DateTimeOffset(2026, 7, 16, 10, 0, 0, TimeSpan.Zero);
            var window = new LimitWindow(92, 300, reset);
            AssertEx.NearlyEqual(8, window.RemainingPercent(reset.AddTicks(-1)));
            AssertEx.NearlyEqual(100, window.RemainingPercent(reset));
            AssertEx.NearlyEqual(100, window.RemainingPercent(reset.AddSeconds(1)));
        }
    }
}
