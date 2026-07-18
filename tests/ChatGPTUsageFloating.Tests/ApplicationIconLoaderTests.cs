using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using ChatGPTUsageFloating.UI;

namespace ChatGPTUsageFloating.Tests
{
    internal static class ApplicationIconLoaderTests
    {
        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase("Application icon loader extracts the test executable icon", ExtractsTestExecutableIcon));
            tests.Add(new TestCase("Application icon loader returns the supplied fallback for a missing executable", ReturnsSuppliedFallbackForMissingExecutable));
        }

        private static void ExtractsTestExecutableIcon()
        {
            var fallback = SystemIcons.Warning;
            var icon = ApplicationIconLoader.Load(Assembly.GetExecutingAssembly().Location, fallback);

            AssertEx.NotNull(icon);
            AssertEx.False(object.ReferenceEquals(fallback, icon), "Expected the executable icon rather than the fallback.");
            icon.Dispose();
        }

        private static void ReturnsSuppliedFallbackForMissingExecutable()
        {
            var fallback = SystemIcons.Warning;
            var missingExecutable = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(),
                "ChatGPTUsageFloating-missing-" + Guid.NewGuid().ToString("N") + ".exe");

            var icon = ApplicationIconLoader.Load(missingExecutable, fallback);

            AssertEx.True(object.ReferenceEquals(fallback, icon), "Expected the exact supplied fallback object.");
        }
    }
}
