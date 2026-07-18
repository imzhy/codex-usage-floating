using System;
using System.Globalization;
using ChatGPTUsageFloating.Data;
using ChatGPTUsageFloating.Domain;
using ChatGPTUsageFloating.Platform;

namespace ChatGPTUsageFloating.UI
{
    public sealed class WindowDisplay
    {
        public WindowDisplay(
            string valueText,
            string detailText,
            double? remainingPercent,
            string compactValueText = null,
            string verticalCompactValueText = null)
        {
            ValueText = valueText;
            DetailText = detailText;
            RemainingPercent = remainingPercent;
            CompactValueText = compactValueText ?? valueText;
            VerticalCompactValueText = verticalCompactValueText ?? CompactValueText;
        }

        public string ValueText { get; private set; }

        public string DetailText { get; private set; }

        public double? RemainingPercent { get; private set; }

        public string CompactValueText { get; private set; }

        public string VerticalCompactValueText { get; private set; }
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
        public static UsageDisplayState Create(
            UsageSnapshot snapshot,
            DateTimeOffset now,
            LanguageMode languageMode)
        {
            return Create(
                snapshot == null ? UsageReadResult.Waiting : UsageReadResult.Success(snapshot),
                now,
                languageMode);
        }

        public static UsageDisplayState Create(
            UsageReadResult state,
            DateTimeOffset now,
            LanguageMode languageMode)
        {
            var text = UiText.For(languageMode);
            if (state == null || state.Status == UsageReadStatus.Waiting)
            {
                return FailureDisplay(
                    text.WaitingValue,
                    text.WaitingDetail,
                    text.WaitingSource,
                    "…",
                    "…");
            }
            if (state.Status == UsageReadStatus.NotSignedIn)
            {
                return FailureDisplay(
                    text.NotSignedInValue,
                    text.NotSignedInDetail,
                    text.NotSignedInValue,
                    text.NotSignedInCompact,
                    text.NotSignedInVerticalCompact);
            }
            if (state.Status == UsageReadStatus.NetworkError)
            {
                return FailureDisplay(
                    text.NetworkErrorValue,
                    text.NetworkErrorDetail,
                    text.NetworkErrorValue,
                    text.NetworkErrorCompact,
                    text.NetworkErrorVerticalCompact);
            }
            if (state.Status != UsageReadStatus.Success || state.Snapshot == null)
            {
                return FailureDisplay(
                    text.UnavailableValue,
                    text.UnavailableDetail,
                    text.UnavailableValue,
                    text.UnavailableCompact,
                    text.UnavailableVerticalCompact);
            }

            var snapshot = state.Snapshot;

            return new UsageDisplayState(
                FormatWindow(snapshot.FiveHour, now, true, text),
                FormatWindow(snapshot.Weekly, now, false, text),
                text.OnlineSource);
        }

        private static UsageDisplayState FailureDisplay(
            string valueText,
            string detailText,
            string sourceText,
            string compactValueText,
            string verticalCompactValueText)
        {
            var display = new WindowDisplay(
                valueText,
                detailText,
                null,
                compactValueText,
                verticalCompactValueText);
            return new UsageDisplayState(display, display, sourceText);
        }

        private static WindowDisplay FormatWindow(
            LimitWindow window,
            DateTimeOffset now,
            bool unavailableWhenMissing,
            UiText text)
        {
            if (window == null)
            {
                return unavailableWhenMissing
                    ? new WindowDisplay(
                        text.UnlimitedValue,
                        "-",
                        null,
                        text.UnlimitedValue,
                        "∞")
                    : new WindowDisplay(
                        text.WeeklyNoDataValue,
                        text.WeeklyWaitingDetail,
                        null,
                        "—",
                        "—");
            }

            var remaining = window.RemainingPercent(now);
            if (window.IsResetDue(now))
                return new WindowDisplay("100%", text.ResetWaitingDetail, remaining);

            return new WindowDisplay(
                FormatPercent(remaining),
                FormatResetCountdown(window.ResetsAt - now, text),
                remaining);
        }

        private static string FormatPercent(double value)
        {
            var roundedInteger = Math.Round(value, 0);
            var format = Math.Abs(value - roundedInteger) < 0.05 ? "0" : "0.0";
            return value.ToString(format, CultureInfo.InvariantCulture) + "%";
        }

        private static string FormatResetCountdown(TimeSpan remaining, UiText text)
        {
            var totalMinutes = Math.Max(0, (int)Math.Ceiling(remaining.TotalMinutes));
            if (totalMinutes <= 0)
                return text.ResetSoonDetail;

            if (remaining.TotalHours >= 24)
            {
                var totalHours = Math.Max(0, (int)Math.Floor(remaining.TotalHours));
                var days = totalHours / 24;
                var hours = totalHours % 24;
                return text.FormatDaysHoursCountdown(days, hours);
            }

            var countdownHours = totalMinutes / 60;
            var minutes = totalMinutes % 60;
            return text.FormatHoursMinutesCountdown(countdownHours, minutes);
        }
    }
}
