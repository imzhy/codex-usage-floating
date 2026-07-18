using System;
using System.Collections.Generic;
using ChatGPTUsageFloating.Data;
using ChatGPTUsageFloating.Domain;
using ChatGPTUsageFloating.Platform;
using ChatGPTUsageFloating.UI;

namespace ChatGPTUsageFloating.Tests
{
    internal static class UsageDisplayFormatterTests
    {
        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase("display marks a missing five-hour window unavailable", MarksFiveHourUnavailable));
            tests.Add(new TestCase("display reports reset windows as full while awaiting fresh data", ReportsResetWindow));
            tests.Add(new TestCase("display formats a twenty-minute countdown", FormatsTwentyMinuteCountdown));
            tests.Add(new TestCase("display formats a two-hour five-minute countdown", FormatsTwoHourFiveMinuteCountdown));
            tests.Add(new TestCase("display formats a twenty-three-hour fifty-nine-minute countdown", FormatsTwentyThreeHourFiftyNineMinuteCountdown));
            tests.Add(new TestCase("display formats an exact one-day countdown", FormatsExactOneDayCountdown));
            tests.Add(new TestCase("display omits minutes from a multi-day countdown", FormatsMultiDayCountdown));
            tests.Add(new TestCase("display identifies online account usage", IdentifiesOnlineData));
            tests.Add(new TestCase("display prompts while waiting for online usage", PromptsWhileWaiting));
            tests.Add(new TestCase("display prompts when ChatGPT is not signed in", PromptsWhenNotSignedIn));
            tests.Add(new TestCase("display prompts on network failure", PromptsOnNetworkFailure));
            tests.Add(new TestCase("display prompts when usage is unavailable", PromptsWhenUnavailable));
        }

        private static void MarksFiveHourUnavailable()
        {
            var now = new DateTimeOffset(2026, 7, 16, 10, 0, 0, TimeSpan.Zero);
            var snapshot = new UsageSnapshot(
                now,
                null,
                new LimitWindow(7, 10080, now.AddDays(3)),
                "Weekly only");

            var display = UsageDisplayFormatter.Create(snapshot, now, LanguageMode.Chinese);

            AssertEx.Equal("∞", display.FiveHour.ValueText);
            AssertEx.Equal("∞", display.FiveHour.CompactValueText);
            AssertEx.Equal("∞", display.FiveHour.VerticalCompactValueText);
            AssertEx.Equal("-", display.FiveHour.DetailText);
            AssertEx.Null(display.FiveHour.RemainingPercent);
            AssertEx.Equal("93%", display.Weekly.ValueText);
        }

        private static void ReportsResetWindow()
        {
            var now = new DateTimeOffset(2026, 7, 16, 10, 0, 0, TimeSpan.Zero);
            var snapshot = new UsageSnapshot(
                now.AddHours(-1),
                new LimitWindow(92, 300, now),
                null,
                "ChatGPT");

            var display = UsageDisplayFormatter.Create(snapshot, now, LanguageMode.Chinese);

            AssertEx.Equal("100%", display.FiveHour.ValueText);
            AssertEx.Equal("已重置 · 等待", display.FiveHour.DetailText);
            AssertEx.NearlyEqual(100, display.FiveHour.RemainingPercent.Value);
            AssertEx.Equal("暂无数据", display.Weekly.ValueText);
        }

        private static void FormatsTwentyMinuteCountdown()
        {
            AssertActiveCountdown(TimeSpan.FromMinutes(20), "0时20分后重置");
        }

        private static void FormatsTwoHourFiveMinuteCountdown()
        {
            var now = new DateTimeOffset(2026, 7, 16, 10, 0, 0, TimeSpan.Zero);
            var snapshot = new UsageSnapshot(
                now,
                new LimitWindow(25.5, 300, now.AddHours(2).AddMinutes(5)),
                null,
                "ChatGPT");

            var display = UsageDisplayFormatter.Create(snapshot, now, LanguageMode.Chinese);

            AssertEx.Equal("74.5%", display.FiveHour.ValueText);
            AssertEx.Equal("2时5分后重置", display.FiveHour.DetailText);
        }

        private static void FormatsTwentyThreeHourFiftyNineMinuteCountdown()
        {
            AssertActiveCountdown(TimeSpan.FromHours(23).Add(TimeSpan.FromMinutes(59)), "23时59分后重置");
        }

        private static void FormatsExactOneDayCountdown()
        {
            AssertActiveCountdown(TimeSpan.FromDays(1), "1天0时后重置");
        }

        private static void FormatsMultiDayCountdown()
        {
            AssertActiveCountdown(
                TimeSpan.FromDays(3).Add(TimeSpan.FromHours(5)).Add(TimeSpan.FromMinutes(59)),
                "3天5时后重置");
        }

        private static void AssertActiveCountdown(TimeSpan remaining, string expected)
        {
            var now = new DateTimeOffset(2026, 7, 16, 10, 0, 0, TimeSpan.Zero);
            var snapshot = new UsageSnapshot(
                now,
                new LimitWindow(25.5, 300, now.Add(remaining)),
                null,
                "ChatGPT");

            var display = UsageDisplayFormatter.Create(snapshot, now, LanguageMode.Chinese);

            AssertEx.Equal(expected, display.FiveHour.DetailText);
        }

        private static void IdentifiesOnlineData()
        {
            var now = new DateTimeOffset(2026, 7, 16, 10, 0, 0, TimeSpan.Zero);
            var account = new UsageSnapshot(
                now,
                null,
                new LimitWindow(2, 10080, now.AddDays(2)),
                "ChatGPT",
                "pro");
            AssertEx.Equal("在线", UsageDisplayFormatter.Create(account, now, LanguageMode.Chinese).SourceText);
        }

        private static void PromptsWhileWaiting()
        {
            AssertFailurePrompt(UsageReadResult.Waiting, "等待数据", "正在连接 ChatGPT", "…");
        }

        private static void PromptsWhenNotSignedIn()
        {
            AssertFailurePrompt(
                UsageReadResult.Failure(UsageReadStatus.NotSignedIn),
                "未登录",
                "请登录 ChatGPT",
                "登录");
        }

        private static void PromptsOnNetworkFailure()
        {
            AssertFailurePrompt(
                UsageReadResult.Failure(UsageReadStatus.NetworkError),
                "网络失败",
                "请检查网络",
                "网络");
        }

        private static void PromptsWhenUnavailable()
        {
            AssertFailurePrompt(
                UsageReadResult.Failure(UsageReadStatus.Unavailable),
                "无法获取",
                "ChatGPT 用量不可用",
                "失败");
        }

        private static void AssertFailurePrompt(
            UsageReadResult state,
            string expectedValue,
            string expectedDetail,
            string expectedCompact)
        {
            var display = UsageDisplayFormatter.Create(state, DateTimeOffset.UtcNow, LanguageMode.Chinese);
            AssertEx.Equal(expectedValue, display.FiveHour.ValueText);
            AssertEx.Equal(expectedDetail, display.FiveHour.DetailText);
            AssertEx.Equal(expectedCompact, display.FiveHour.CompactValueText);
            AssertEx.Equal(expectedValue, display.Weekly.ValueText);
            AssertEx.Equal(expectedDetail, display.Weekly.DetailText);
            AssertEx.Equal(expectedCompact, display.Weekly.CompactValueText);
            AssertEx.Null(display.FiveHour.RemainingPercent);
            AssertEx.Null(display.Weekly.RemainingPercent);
        }
    }
}
