using System;
using ChatGPTUsageFloating.Platform;

namespace ChatGPTUsageFloating.UI
{
    public static class PlanBadgeFormatter
    {
        public static string Format(string detectedPlan, PlanDisplayMode displayMode)
        {
            switch (displayMode)
            {
                case PlanDisplayMode.Plus:
                    return "PLUS";
                case PlanDisplayMode.Pro5x:
                    return "PRO 5X";
                case PlanDisplayMode.Pro20x:
                    return "PRO 20X";
                default:
                    if (string.Equals(detectedPlan, "plus", StringComparison.OrdinalIgnoreCase))
                        return "PLUS";
                    if (string.Equals(detectedPlan, "pro", StringComparison.OrdinalIgnoreCase))
                        return "PRO";
                    return "CHATGPT";
            }
        }
    }
}
