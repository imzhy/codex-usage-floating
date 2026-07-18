using System.Collections.Generic;
using System.Drawing;
using ChatGPTUsageFloating.UI;

namespace ChatGPTUsageFloating.Tests
{
    internal static class DpiLayoutTests
    {
        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase("DPI layout preserves logical client size at 125 percent", ScalesAt125Percent));
            tests.Add(new TestCase("DPI layout rescales a captured mouse offset", RescalesCapturedOffset));
        }

        private static void ScalesAt125Percent()
        {
            AssertEx.Equal(new Size(340, 214), DpiLayout.ScaleClientSize(340, 214, 96));
            AssertEx.Equal(new Size(425, 268), DpiLayout.ScaleClientSize(340, 214, 120));
        }

        private static void RescalesCapturedOffset()
        {
            AssertEx.Equal(new Point(30, 15), DpiLayout.ScalePoint(new Point(20, 10), 96, 144));
            AssertEx.Equal(new Point(20, 10), DpiLayout.ScalePoint(new Point(30, 15), 144, 96));
        }
    }
}
