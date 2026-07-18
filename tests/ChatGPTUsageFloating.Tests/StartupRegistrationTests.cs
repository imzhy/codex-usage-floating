using System.Collections.Generic;
using System.Reflection;
using ChatGPTUsageFloating.Platform;

namespace ChatGPTUsageFloating.Tests
{
    internal static class StartupRegistrationTests
    {
        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase("startup command quotes executable paths", QuotesExecutablePath));
            tests.Add(new TestCase("startup registration uses the ChatGPT product name", UsesChatGptProductName));
            tests.Add(new TestCase("startup registration has no legacy product name", HasNoLegacyProductName));
        }

        private static void QuotesExecutablePath()
        {
            AssertEx.Equal(
                "\"C:\\Program Files\\ChatGPT Usage\\ChatGPTUsageFloating.exe\"",
                StartupRegistration.BuildCommandLine("C:\\Program Files\\ChatGPT Usage\\ChatGPTUsageFloating.exe"));
        }

        private static void UsesChatGptProductName()
        {
            var field = typeof(StartupRegistration).GetField("ValueName", BindingFlags.NonPublic | BindingFlags.Static);
            AssertEx.Equal("ChatGPTUsageFloating", (string)field.GetRawConstantValue());
        }

        private static void HasNoLegacyProductName()
        {
            var field = typeof(StartupRegistration).GetField("LegacyValueName", BindingFlags.NonPublic | BindingFlags.Static);
            AssertEx.Null(field);
        }
    }
}
