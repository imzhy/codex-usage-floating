using System.Collections.Generic;
using ChatGPTUsageFloating.Data;
using ChatGPTUsageFloating.UI;

namespace ChatGPTUsageFloating.Tests
{
    internal static class ArchitectureTests
    {
        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase(
                "tests execute the real production assembly",
                TestsExecuteProductionAssembly));
            tests.Add(new TestCase(
                "production assembly excludes local session fallback types",
                ProductionExcludesLocalFallbackTypes));
            tests.Add(new TestCase(
                "production assembly uses ChatGPT identity",
                ProductionUsesChatGptIdentity));
            tests.Add(new TestCase(
                "build script has no legacy distribution cleanup",
                BuildScriptHasNoLegacyDistributionCleanup));
            tests.Add(new TestCase(
                "production excludes legacy compatibility layers",
                ProductionExcludesLegacyCompatibilityLayers));
            tests.Add(new TestCase(
                "usage formatter requires an explicit language",
                UsageFormatterRequiresExplicitLanguage));
        }

        private static void TestsExecuteProductionAssembly()
        {
            AssertEx.False(
                object.ReferenceEquals(typeof(UsageMonitor).Assembly, typeof(Program).Assembly),
                "Production sources must not be recompiled into the test executable.");
        }

        private static void ProductionExcludesLocalFallbackTypes()
        {
            var production = typeof(UsageMonitor).Assembly;
            AssertEx.Null(production.GetType("ChatGPTUsageFloating.Data.SessionUsageReader"));
            AssertEx.Null(production.GetType("ChatGPTUsageFloating.Data.SessionUsageSource"));
            AssertEx.Null(production.GetType("ChatGPTUsageFloating.Data.RateLimitParser"));
            AssertEx.Null(production.GetType("ChatGPTUsageFloating.Domain.UsageSourceKind"));
        }

        private static void ProductionUsesChatGptIdentity()
        {
            var production = typeof(UsageMonitor).Assembly;
            AssertEx.Equal("ChatGPTUsageFloating", production.GetName().Name);
            AssertEx.Equal("ChatGPTUsageFloating.exe", System.IO.Path.GetFileName(production.Location));
        }

        private static void BuildScriptHasNoLegacyDistributionCleanup()
        {
            var script = System.IO.File.ReadAllText(
                System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "build.ps1"));
            AssertEx.False(script.Contains("legacyProductName"));
            AssertEx.False(script.Contains("legacyDist"));
        }

        private static void ProductionExcludesLegacyCompatibilityLayers()
        {
            var production = typeof(UsageMonitor).Assembly;
            AssertEx.Null(production.GetType("ChatGPTUsageFloating.Platform.ProductIdentity"));
            AssertEx.Null(typeof(ChatGPTUsageFloating.Platform.AppSettings).GetField(
                "_legacyFilePath",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic));
            AssertEx.Null(typeof(ChatGPTUsageFloating.Platform.StartupRegistration).GetMethod(
                "MigrateLegacyRegistration",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static));
        }

        private static void UsageFormatterRequiresExplicitLanguage()
        {
            foreach (var method in typeof(UsageDisplayFormatter).GetMethods(
                System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.Static))
            {
                if (method.Name == "Create" && method.GetParameters().Length == 2)
                {
                    throw new System.InvalidOperationException(
                        "UsageDisplayFormatter.Create must require LanguageMode explicitly.");
                }
            }
        }
    }
}
