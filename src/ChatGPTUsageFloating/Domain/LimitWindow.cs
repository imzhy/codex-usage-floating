using System;

namespace ChatGPTUsageFloating.Domain
{
    public sealed class LimitWindow
    {
        public LimitWindow(double usedPercent, int windowMinutes, DateTimeOffset resetsAt)
        {
            UsedPercent = usedPercent;
            WindowMinutes = windowMinutes;
            ResetsAt = resetsAt;
        }

        public double UsedPercent { get; private set; }

        public int WindowMinutes { get; private set; }

        public DateTimeOffset ResetsAt { get; private set; }

        public bool IsResetDue(DateTimeOffset now)
        {
            return now >= ResetsAt;
        }

        public double RemainingPercent(DateTimeOffset now)
        {
            if (IsResetDue(now))
                return 100d;

            return Math.Max(0d, Math.Min(100d, 100d - UsedPercent));
        }
    }
}
