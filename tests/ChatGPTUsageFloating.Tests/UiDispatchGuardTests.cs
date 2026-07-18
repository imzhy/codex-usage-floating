using System.Collections.Generic;
using ChatGPTUsageFloating.UI;

namespace ChatGPTUsageFloating.Tests
{
    internal static class UiDispatchGuardTests
    {
        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase("UI dispatch requires a live form handle", RequiresLiveHandle));
        }

        private static void RequiresLiveHandle()
        {
            AssertEx.True(UiDispatchGuard.CanQueue(false, false, true));
            AssertEx.False(UiDispatchGuard.CanQueue(true, false, true));
            AssertEx.False(UiDispatchGuard.CanQueue(false, true, true));
            AssertEx.False(UiDispatchGuard.CanQueue(false, false, false));
        }
    }
}
