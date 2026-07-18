using System.Collections.Generic;
using ChatGPTUsageFloating.Platform;
using ChatGPTUsageFloating.UI;

namespace ChatGPTUsageFloating.Tests
{
    internal static class UsageDisplayModePolicyTests
    {
        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase(
                "taskbar mode commits only after placement succeeds",
                CommitsTaskbarOnlyAfterPlacement));
            tests.Add(new TestCase(
                "floating mode does not use activation when embedded in taskbar",
                SuppressesActivationOnlyForTaskbar));
        }

        private static void CommitsTaskbarOnlyAfterPlacement()
        {
            AssertEx.Equal(
                UsageDisplayMode.Taskbar,
                UsageDisplayModePolicy.ResolveRequestedMode(
                    UsageDisplayMode.Floating,
                    UsageDisplayMode.Taskbar,
                    true));
            AssertEx.Equal(
                UsageDisplayMode.Floating,
                UsageDisplayModePolicy.ResolveRequestedMode(
                    UsageDisplayMode.Floating,
                    UsageDisplayMode.Taskbar,
                    false));
            AssertEx.Equal(
                UsageDisplayMode.Floating,
                UsageDisplayModePolicy.ResolveRequestedMode(
                    UsageDisplayMode.Taskbar,
                    UsageDisplayMode.Floating,
                    false));
        }

        private static void SuppressesActivationOnlyForTaskbar()
        {
            AssertEx.True(
                UsageDisplayModePolicy.ShouldShowWithoutActivation(
                    UsageDisplayMode.Taskbar));
            AssertEx.False(
                UsageDisplayModePolicy.ShouldShowWithoutActivation(
                    UsageDisplayMode.Floating));
        }
    }
}
