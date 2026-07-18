using System;
using System.Collections.Generic;

namespace ChatGPTUsageFloating.Tests
{
    internal sealed class TestCase
    {
        public TestCase(string name, Action body)
        {
            Name = name;
            Body = body;
        }

        public string Name { get; private set; }
        public Action Body { get; private set; }
    }

    internal static class AssertEx
    {
        public static void True(bool value, string message = null)
        {
            if (!value)
                throw new InvalidOperationException(message ?? "Expected true, got false.");
        }

        public static void False(bool value, string message = null)
        {
            if (value)
                throw new InvalidOperationException(message ?? "Expected false, got true.");
        }

        public static void Null(object value, string message = null)
        {
            if (value != null)
                throw new InvalidOperationException(message ?? "Expected null.");
        }

        public static void NotNull(object value, string message = null)
        {
            if (value == null)
                throw new InvalidOperationException(message ?? "Expected a non-null value.");
        }

        public static void Equal<T>(T expected, T actual, string message = null)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
                throw new InvalidOperationException(message ?? string.Format("Expected {0}, got {1}.", expected, actual));
        }

        public static void NearlyEqual(double expected, double actual, double tolerance = 0.001)
        {
            if (Math.Abs(expected - actual) > tolerance)
                throw new InvalidOperationException(string.Format("Expected {0}, got {1}.", expected, actual));
        }
    }

    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            var tests = new List<TestCase>();
            ArchitectureTests.Register(tests);
            AccountUsageParserTests.Register(tests);
            AccountUsageSourceTests.Register(tests);
            AuthCredentialsReaderTests.Register(tests);
            LimitWindowTests.Register(tests);
            UsageMonitorTests.Register(tests);
            AppSettingsTests.Register(tests);
            ThemeResolverTests.Register(tests);
            ThemePaletteTests.Register(tests);
            LocalizationTests.Register(tests);
            TrayMenuFactoryTests.Register(tests);
            UsageColorScaleTests.Register(tests);
            PlanBadgeFormatterTests.Register(tests);
            EdgeDockingTests.Register(tests);
            TaskbarPlacementTests.Register(tests);
            UsageDisplayModePolicyTests.Register(tests);
            DockDragGestureTests.Register(tests);
            FloatingDragPolicyTests.Register(tests);
            CapsuleLayoutTests.Register(tests);
            FloatingVisualStyleTests.Register(tests);
            CompactWidgetLayoutTests.Register(tests);
            TaskbarOverlayPolicyTests.Register(tests);
            MenuOutsideClickPolicyTests.Register(tests);
            NativeHookLifecycleTests.Register(tests);
            TaskbarOcclusionGuardTests.Register(tests);
            LayeredWindowSurfaceTests.Register(tests);
            LayeredWindowCompositorTests.Register(tests);
            StartupRegistrationTests.Register(tests);
            UsageDisplayFormatterTests.Register(tests);
            UiDispatchGuardTests.Register(tests);
            DpiLayoutTests.Register(tests);
            StartupToggleStateTests.Register(tests);
            IconAssetTests.Register(tests);
            ApplicationIconLoaderTests.Register(tests);

            var failures = 0;
            foreach (var test in tests)
            {
                try
                {
                    test.Body();
                    Console.WriteLine("[PASS] " + test.Name);
                }
                catch (Exception exception)
                {
                    failures++;
                    Console.WriteLine("[FAIL] " + test.Name);
                    Console.WriteLine("       " + exception.Message);
                }
            }

            Console.WriteLine();
            Console.WriteLine(string.Format("{0} passed, {1} failed", tests.Count - failures, failures));
            return failures == 0 ? 0 : 1;
        }

    }
}
