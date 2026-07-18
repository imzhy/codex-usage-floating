using System.Collections.Generic;
using System.Drawing;
using ChatGPTUsageFloating.UI;

namespace ChatGPTUsageFloating.Tests
{
    internal static class UsageColorScaleTests
    {
        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase("usage color scale exposes exact status colors", ExposesExactStatusColors));
            tests.Add(new TestCase("usage color scale maps remaining percentage thresholds", MapsRemainingPercentageThresholds));
        }

        private static void ExposesExactStatusColors()
        {
            AssertColor("#52C41A", UsageColorScale.Healthy);
            AssertColor("#FAAD14", UsageColorScale.Warning);
            AssertColor("#FF4D4F", UsageColorScale.Danger);
        }

        private static void MapsRemainingPercentageThresholds()
        {
            AssertColor("#FF4D4F", UsageColorScale.ForRemaining(0));
            AssertColor("#FF4D4F", UsageColorScale.ForRemaining(19.9));
            AssertColor("#FAAD14", UsageColorScale.ForRemaining(20));
            AssertColor("#FAAD14", UsageColorScale.ForRemaining(49.9));
            AssertColor("#52C41A", UsageColorScale.ForRemaining(50));
            AssertColor("#52C41A", UsageColorScale.ForRemaining(100));
        }

        private static void AssertColor(string expectedHtml, Color actual)
        {
            AssertEx.Equal(ColorTranslator.FromHtml(expectedHtml).ToArgb(), actual.ToArgb());
        }
    }
}
