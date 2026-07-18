using System;
using System.Collections.Generic;
using System.Globalization;
using System.Web.Script.Serialization;
using ChatGPTUsageFloating.Domain;

namespace ChatGPTUsageFloating.Data
{
    public static class AccountUsageParser
    {
        private const int FiveHourSeconds = 18000;
        private const int WeeklySeconds = 604800;

        public static bool TryParse(
            string json,
            DateTimeOffset observedAt,
            out UsageSnapshot snapshot)
        {
            snapshot = null;
            if (string.IsNullOrWhiteSpace(json))
                return false;

            try
            {
                var serializer = new JavaScriptSerializer();
                var root = serializer.DeserializeObject(json) as IDictionary<string, object>;
                var rateLimit = GetDictionary(root, "rate_limit", "rateLimit");
                if (rateLimit == null)
                    return false;

                LimitWindow fiveHour = null;
                LimitWindow weekly = null;
                MapWindow(GetDictionary(rateLimit, "primary_window", "primaryWindow"), ref fiveHour, ref weekly);
                MapWindow(GetDictionary(rateLimit, "secondary_window", "secondaryWindow"), ref fiveHour, ref weekly);
                if (fiveHour == null && weekly == null)
                    return false;

                snapshot = new UsageSnapshot(
                    observedAt,
                    fiveHour,
                    weekly,
                    "ChatGPT",
                    GetString(root, "plan_type", "planType"));
                return true;
            }
            catch (ArgumentException)
            {
                return false;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
            catch (FormatException)
            {
                return false;
            }
            catch (OverflowException)
            {
                return false;
            }
        }

        private static void MapWindow(
            IDictionary<string, object> data,
            ref LimitWindow fiveHour,
            ref LimitWindow weekly)
        {
            if (data == null)
                return;

            double usedPercent;
            int windowSeconds;
            long resetAt;
            if (!TryGetDouble(data, out usedPercent, "used_percent", "usedPercent") ||
                !TryGetInt(data, out windowSeconds, "limit_window_seconds", "limitWindowSeconds") ||
                !TryGetLong(data, out resetAt, "reset_at", "resetAt", "resets_at", "resetsAt") ||
                double.IsNaN(usedPercent) ||
                double.IsInfinity(usedPercent))
            {
                return;
            }

            DateTimeOffset resetTime;
            try
            {
                resetTime = DateTimeOffset.FromUnixTimeSeconds(resetAt);
            }
            catch (ArgumentOutOfRangeException)
            {
                return;
            }

            LimitWindow window;
            if (windowSeconds == FiveHourSeconds)
            {
                window = new LimitWindow(usedPercent, windowSeconds / 60, resetTime);
                fiveHour = window;
            }
            else if (windowSeconds == WeeklySeconds)
            {
                window = new LimitWindow(usedPercent, windowSeconds / 60, resetTime);
                weekly = window;
            }
        }

        private static IDictionary<string, object> GetDictionary(
            IDictionary<string, object> data,
            params string[] names)
        {
            object value;
            return TryGet(data, out value, names) ? value as IDictionary<string, object> : null;
        }

        private static string GetString(IDictionary<string, object> data, params string[] names)
        {
            object value;
            return TryGet(data, out value, names) && value != null
                ? Convert.ToString(value, CultureInfo.InvariantCulture)
                : null;
        }

        private static bool TryGetDouble(
            IDictionary<string, object> data,
            out double result,
            params string[] names)
        {
            object value;
            result = 0d;
            return TryGet(data, out value, names) &&
                   value != null &&
                   double.TryParse(
                       Convert.ToString(value, CultureInfo.InvariantCulture),
                       NumberStyles.Float,
                       CultureInfo.InvariantCulture,
                       out result);
        }

        private static bool TryGetInt(
            IDictionary<string, object> data,
            out int result,
            params string[] names)
        {
            object value;
            result = 0;
            return TryGet(data, out value, names) &&
                   value != null &&
                   int.TryParse(
                       Convert.ToString(value, CultureInfo.InvariantCulture),
                       NumberStyles.Integer,
                       CultureInfo.InvariantCulture,
                       out result);
        }

        private static bool TryGetLong(
            IDictionary<string, object> data,
            out long result,
            params string[] names)
        {
            object value;
            result = 0;
            return TryGet(data, out value, names) &&
                   value != null &&
                   long.TryParse(
                       Convert.ToString(value, CultureInfo.InvariantCulture),
                       NumberStyles.Integer,
                       CultureInfo.InvariantCulture,
                       out result);
        }

        private static bool TryGet(
            IDictionary<string, object> data,
            out object value,
            params string[] names)
        {
            value = null;
            if (data == null)
                return false;

            foreach (var name in names)
            {
                if (data.TryGetValue(name, out value))
                    return true;
            }

            return false;
        }
    }
}
