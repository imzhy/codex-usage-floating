using System.Collections.Generic;
using ChatGPTUsageFloating.UI;

namespace ChatGPTUsageFloating.Tests
{
    internal static class TaskbarOverlayPolicyTests
    {
        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase("taskbar overlay restores on foreground and shell window events", RestoresOnRelevantEvents));
            tests.Add(new TestCase("taskbar overlay ignores inactive and child accessibility events", IgnoresIrrelevantEvents));
        }

        private static void RestoresOnRelevantEvents()
        {
            AssertEx.True(TaskbarOverlayPolicy.ShouldRestore(
                true,
                TaskbarOverlayPolicy.EventSystemForeground,
                0,
                0));
            AssertEx.True(TaskbarOverlayPolicy.ShouldRestore(
                true,
                TaskbarOverlayPolicy.EventObjectShow,
                TaskbarOverlayPolicy.ObjectIdWindow,
                TaskbarOverlayPolicy.ChildIdSelf));
            AssertEx.True(TaskbarOverlayPolicy.ShouldRestore(
                true,
                TaskbarOverlayPolicy.EventObjectReorder,
                TaskbarOverlayPolicy.ObjectIdWindow,
                TaskbarOverlayPolicy.ChildIdSelf));
        }

        private static void IgnoresIrrelevantEvents()
        {
            AssertEx.False(TaskbarOverlayPolicy.ShouldRestore(
                false,
                TaskbarOverlayPolicy.EventSystemForeground,
                0,
                0));
            AssertEx.False(TaskbarOverlayPolicy.ShouldRestore(
                true,
                TaskbarOverlayPolicy.EventObjectShow,
                -4,
                0));
            AssertEx.False(TaskbarOverlayPolicy.ShouldRestore(true, 0x8005, 0, 0));
        }
    }
}
