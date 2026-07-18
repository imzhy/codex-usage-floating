using System;

namespace ChatGPTUsageFloating.Domain
{
    public sealed class UsageSnapshot
    {
        public UsageSnapshot(
            DateTimeOffset observedAt,
            LimitWindow fiveHour,
            LimitWindow weekly,
            string limitName)
            : this(
                observedAt,
                fiveHour,
                weekly,
                limitName,
                null)
        {
        }

        public UsageSnapshot(
            DateTimeOffset observedAt,
            LimitWindow fiveHour,
            LimitWindow weekly,
            string limitName,
            string planType)
        {
            ObservedAt = observedAt;
            FiveHour = fiveHour;
            Weekly = weekly;
            LimitName = string.IsNullOrWhiteSpace(limitName) ? "ChatGPT" : limitName.Trim();
            PlanType = string.IsNullOrWhiteSpace(planType) ? null : planType.Trim().ToLowerInvariant();
        }

        public DateTimeOffset ObservedAt { get; private set; }

        public LimitWindow FiveHour { get; private set; }

        public LimitWindow Weekly { get; private set; }

        public string LimitName { get; private set; }

        public string PlanType { get; private set; }

    }
}
