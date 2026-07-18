using System;
using System.Globalization;
using ChatGPTUsageFloating.Data;
using ChatGPTUsageFloating.Domain;

namespace ChatGPTUsageFloating.UI
{
    public sealed class WindowDisplay
    {
        public WindowDisplay(string valueText, string detailText, double? remainingPercent)
        {
            ValueText = valueText;
            DetailText = detailText;
            RemainingPercent = remainingPercent;
        }

        public string ValueText { get; private set; }

        public string DetailText { get; private set; }

        public double? RemainingPercent { get; private set; }

        public string CompactValueText
        {
            get
            {
                if (RemainingPercent.HasValue)
                    return ValueText;
                if (string.Equals(ValueText, "不可用", StringComparison.Ordinal))
                    return "N/A";
                if (string.Equals(ValueText, "等待数据", StringComparison.Ordinal))
                    return "…";
                if (string.Equals(ValueText, "未登录", StringComparison.Ordinal))
                    return "登录";
                if (string.Equals(ValueText, "网络失败", StringComparison.Ordinal))
                    return "网络";
                if (string.Equals(ValueText, "无法获取", StringComparison.Ordinal))
                    return "失败";
                if (string.Equals(ValueText, "无限制", StringComparison.Ordinal))
                    return ValueText;
                return "—";
            }
        }
    }

    public sealed class UsageDisplayState
    {
        public UsageDisplayState(WindowDisplay fiveHour, WindowDisplay weekly, string sourceText)
        {
            FiveHour = fiveHour;
            Weekly = weekly;
            SourceText = sourceText;
        }

        public WindowDisplay FiveHour { get; private set; }

        public WindowDisplay Weekly { get; private set; }

        public string SourceText { get; private set; }
    }

    public static class UsageDisplayFormatter
    {
        public static UsageDisplayState Create(UsageSnapshot snapshot, DateTimeOffset now)
        {
            return Create(
                snapshot == null ? UsageReadResult.Waiting : UsageReadResult.Success(snapshot),
                now);
        }

        public static UsageDisplayState Create(UsageReadResult state, DateTimeOffset now)
        {
            if (state == null || state.Status == UsageReadStatus.Waiting)
                return FailureDisplay("等待数据", "正在连接 ChatGPT", "等待连接");
            if (state.Status == UsageReadStatus.NotSignedIn)
                return FailureDisplay("未登录", "请登录 ChatGPT", "未登录");
            if (state.Status == UsageReadStatus.NetworkError)
                return FailureDisplay("网络失败", "请检查网络", "网络失败");
            if (state.Status != UsageReadStatus.Success || state.Snapshot == null)
                return FailureDisplay("无法获取", "ChatGPT 用量不可用", "无法获取");

            var snapshot = state.Snapshot;

            return new UsageDisplayState(
                FormatWindow(snapshot.FiveHour, now, true),
                FormatWindow(snapshot.Weekly, now, false),
                "在线");
        }

        private static UsageDisplayState FailureDisplay(
            string valueText,
            string detailText,
            string sourceText)
        {
            var display = new WindowDisplay(valueText, detailText, null);
            return new UsageDisplayState(display, display, sourceText);
        }

        private static WindowDisplay FormatWindow(
            LimitWindow window,
            DateTimeOffset now,
            bool unavailableWhenMissing)
        {
            if (window == null)
            {
                return unavailableWhenMissing
                    ? new WindowDisplay("无限制", "-", null)
                    : new WindowDisplay("暂无数据", "等待周额度", null);
            }

            var remaining = window.RemainingPercent(now);
            if (window.IsResetDue(now))
                return new WindowDisplay("100%", "已重置 · 等待", remaining);

            return new WindowDisplay(
                FormatPercent(remaining),
                FormatResetCountdown(window.ResetsAt - now),
                remaining);
        }

        private static string FormatPercent(double value)
        {
            var roundedInteger = Math.Round(value, 0);
            var format = Math.Abs(value - roundedInteger) < 0.05 ? "0" : "0.0";
            return value.ToString(format, CultureInfo.InvariantCulture) + "%";
        }

        private static string FormatResetCountdown(TimeSpan remaining)
        {
            var totalMinutes = Math.Max(0, (int)Math.Ceiling(remaining.TotalMinutes));
            if (totalMinutes <= 0)
                return "即将重置";

            if (remaining.TotalHours >= 24)
            {
                var totalHours = Math.Max(0, (int)Math.Floor(remaining.TotalHours));
                var days = totalHours / 24;
                var hours = totalHours % 24;
                return string.Format(CultureInfo.InvariantCulture, "{0}天{1}时后重置", days, hours);
            }

            var countdownHours = totalMinutes / 60;
            var minutes = totalMinutes % 60;
            return string.Format(CultureInfo.InvariantCulture, "{0}时{1}分后重置", countdownHours, minutes);
        }
    }
}
