using System.Collections.Generic;
using ChatGPTUsageFloating.UI;

namespace ChatGPTUsageFloating.Tests
{
    internal static class StartupToggleStateTests
    {
        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase("failed startup disable keeps the actual enabled state", KeepsActualStateOnFailure));
        }

        private static void KeepsActualStateOnFailure()
        {
            AssertEx.True(StartupToggleState.ResolveAfterAttempt(
                currentChecked: true,
                desiredChecked: false,
                operationSucceeded: false));
            AssertEx.True(StartupToggleState.ResolveAfterAttempt(
                currentChecked: false,
                desiredChecked: true,
                operationSucceeded: true));
            AssertEx.False(StartupToggleState.ResolveAfterAttempt(
                currentChecked: true,
                desiredChecked: false,
                operationSucceeded: true));
        }
    }
}
