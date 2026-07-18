using System.Collections.Generic;
using ChatGPTUsageFloating.Platform;
using ChatGPTUsageFloating.UI;

namespace ChatGPTUsageFloating.Tests
{
    internal static class PlanBadgeFormatterTests
    {
        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase("plan badge auto-detects plus and pro", AutoDetectsKnownPlans));
            tests.Add(new TestCase("plan badge applies exact manual tier overrides", AppliesManualOverrides));
        }

        private static void AutoDetectsKnownPlans()
        {
            AssertEx.Equal("PLUS", PlanBadgeFormatter.Format("plus", PlanDisplayMode.Auto));
            AssertEx.Equal("PRO", PlanBadgeFormatter.Format("PRO", PlanDisplayMode.Auto));
            AssertEx.Equal("CHATGPT", PlanBadgeFormatter.Format(null, PlanDisplayMode.Auto));
        }

        private static void AppliesManualOverrides()
        {
            AssertEx.Equal("PLUS", PlanBadgeFormatter.Format("pro", PlanDisplayMode.Plus));
            AssertEx.Equal("PRO 5X", PlanBadgeFormatter.Format("pro", PlanDisplayMode.Pro5x));
            AssertEx.Equal("PRO 20X", PlanBadgeFormatter.Format("plus", PlanDisplayMode.Pro20x));
        }
    }
}
