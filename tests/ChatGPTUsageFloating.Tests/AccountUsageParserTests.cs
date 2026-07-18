using System;
using System.Collections.Generic;
using ChatGPTUsageFloating.Data;
using ChatGPTUsageFloating.Domain;

namespace ChatGPTUsageFloating.Tests
{
    internal static class AccountUsageParserTests
    {
        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase("account usage parser prefers general limits over model limits", PrefersGeneralLimits));
            tests.Add(new TestCase("account usage parser maps five-hour and weekly seconds", MapsWindowSeconds));
            tests.Add(new TestCase("account usage parser permits a missing five-hour limit", PermitsMissingFiveHour));
            tests.Add(new TestCase("account usage parser rejects malformed responses", RejectsMalformedResponses));
        }

        private static void PrefersGeneralLimits()
        {
            const string json = "{\"plan_type\":\"pro\",\"rate_limit\":{\"primary_window\":{\"used_percent\":2,\"limit_window_seconds\":604800,\"reset_at\":1784804400},\"secondary_window\":null},\"additional_rate_limits\":[{\"limit_name\":\"GPT-5.3-Codex-Spark\",\"rate_limit\":{\"primary_window\":{\"used_percent\":0,\"limit_window_seconds\":604800,\"reset_at\":1784804400}}}]}";
            var observedAt = new DateTimeOffset(2026, 7, 16, 10, 0, 0, TimeSpan.Zero);

            UsageSnapshot snapshot;
            AssertEx.True(AccountUsageParser.TryParse(json, observedAt, out snapshot));
            AssertEx.Equal("ChatGPT", snapshot.LimitName);
            AssertEx.Equal("pro", snapshot.PlanType);
            AssertEx.Null(snapshot.FiveHour);
            AssertEx.NotNull(snapshot.Weekly);
            AssertEx.NearlyEqual(98d, snapshot.Weekly.RemainingPercent(observedAt));
        }

        private static void MapsWindowSeconds()
        {
            const string json = "{\"plan_type\":\"plus\",\"rate_limit\":{\"primary_window\":{\"used_percent\":25.5,\"limit_window_seconds\":18000,\"reset_at\":1784199600},\"secondary_window\":{\"used_percent\":40,\"limit_window_seconds\":604800,\"reset_at\":1784804400}}}";

            UsageSnapshot snapshot;
            AssertEx.True(AccountUsageParser.TryParse(json, DateTimeOffset.UtcNow, out snapshot));
            AssertEx.Equal(300, snapshot.FiveHour.WindowMinutes);
            AssertEx.Equal(10080, snapshot.Weekly.WindowMinutes);
            AssertEx.NearlyEqual(74.5d, 100d - snapshot.FiveHour.UsedPercent);
            AssertEx.NearlyEqual(60d, 100d - snapshot.Weekly.UsedPercent);
        }

        private static void PermitsMissingFiveHour()
        {
            const string json = "{\"plan_type\":\"pro\",\"rate_limit\":{\"primary_window\":{\"used_percent\":7,\"limit_window_seconds\":604800,\"reset_at\":1784804400}}}";

            UsageSnapshot snapshot;
            AssertEx.True(AccountUsageParser.TryParse(json, DateTimeOffset.UtcNow, out snapshot));
            AssertEx.Null(snapshot.FiveHour);
            AssertEx.NotNull(snapshot.Weekly);
        }

        private static void RejectsMalformedResponses()
        {
            UsageSnapshot snapshot;
            AssertEx.False(AccountUsageParser.TryParse("{broken", DateTimeOffset.UtcNow, out snapshot));
            AssertEx.False(AccountUsageParser.TryParse("{\"plan_type\":\"pro\"}", DateTimeOffset.UtcNow, out snapshot));
            AssertEx.False(AccountUsageParser.TryParse("{\"rate_limit\":{\"primary_window\":{\"used_percent\":\"nan\",\"limit_window_seconds\":604800,\"reset_at\":1784804400}}}", DateTimeOffset.UtcNow, out snapshot));
        }
    }
}
