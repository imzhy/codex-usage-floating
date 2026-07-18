using System.Collections.Generic;
using ChatGPTUsageFloating.Platform;
using ChatGPTUsageFloating.UI;

namespace ChatGPTUsageFloating.Tests
{
    internal static class CapsuleLayoutTests
    {
        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase("capsule content flow is vertical only on side edges", SelectsContentFlowForDockEdge));
            tests.Add(new TestCase("capsule exposes only five-hour and weekly metrics", ExposesOnlyUsageMetrics));
        }

        private static void SelectsContentFlowForDockEdge()
        {
            AssertEx.Equal(CapsuleContentFlow.Vertical, CapsuleLayout.GetContentFlow(DockEdge.Left));
            AssertEx.Equal(CapsuleContentFlow.Vertical, CapsuleLayout.GetContentFlow(DockEdge.Right));
            AssertEx.Equal(CapsuleContentFlow.Horizontal, CapsuleLayout.GetContentFlow(DockEdge.Top));
            AssertEx.Equal(CapsuleContentFlow.Horizontal, CapsuleLayout.GetContentFlow(DockEdge.Bottom));
            AssertEx.Equal(CapsuleContentFlow.Horizontal, CapsuleLayout.GetContentFlow(DockEdge.None));
        }

        private static void ExposesOnlyUsageMetrics()
        {
            AssertEx.Equal(2, CapsuleLayout.MetricLabels.Count);
            AssertEx.Equal("5H", CapsuleLayout.MetricLabels[0]);
            AssertEx.Equal("7D", CapsuleLayout.MetricLabels[1]);
        }
    }
}
