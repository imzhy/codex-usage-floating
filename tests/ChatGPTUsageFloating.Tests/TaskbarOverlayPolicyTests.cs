using System.Collections.Generic;
using ChatGPTUsageFloating.UI;

namespace ChatGPTUsageFloating.Tests
{
    internal static class TaskbarOverlayPolicyTests
    {
        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase("taskbar widget refreshes on foreground and shell window events", RefreshesOnRelevantEvents));
            tests.Add(new TestCase("taskbar overlay ignores inactive and child accessibility events", IgnoresIrrelevantEvents));
        }

        private static void RefreshesOnRelevantEvents()
        {
            AssertEx.True(TaskbarOverlayPolicy.ShouldRefresh(
                true,
                TaskbarOverlayPolicy.EventSystemForeground,
                0,
                0,
                false));
            AssertEx.True(TaskbarOverlayPolicy.ShouldRefresh(
                true,
                TaskbarOverlayPolicy.EventObjectShow,
                TaskbarOverlayPolicy.ObjectIdWindow,
                TaskbarOverlayPolicy.ChildIdSelf,
                false));
            AssertEx.True(TaskbarOverlayPolicy.ShouldRefresh(
                true,
                TaskbarOverlayPolicy.EventObjectReorder,
                TaskbarOverlayPolicy.ObjectIdWindow,
                TaskbarOverlayPolicy.ChildIdSelf,
                false));
            AssertEx.True(TaskbarOverlayPolicy.ShouldRefresh(
                true,
                TaskbarOverlayPolicy.EventObjectLocationChange,
                TaskbarOverlayPolicy.ObjectIdWindow,
                TaskbarOverlayPolicy.ChildIdSelf,
                true));
            AssertEx.True(TaskbarOverlayPolicy.ShouldRefresh(
                true,
                TaskbarOverlayPolicy.EventObjectLocationChange,
                -4,
                7,
                true));
        }

        private static void IgnoresIrrelevantEvents()
        {
            AssertEx.False(TaskbarOverlayPolicy.ShouldRefresh(
                false,
                TaskbarOverlayPolicy.EventSystemForeground,
                0,
                0,
                false));
            AssertEx.False(TaskbarOverlayPolicy.ShouldRefresh(
                true,
                TaskbarOverlayPolicy.EventObjectShow,
                -4,
                0,
                false));
            AssertEx.False(TaskbarOverlayPolicy.ShouldRefresh(
                true,
                TaskbarOverlayPolicy.EventObjectLocationChange,
                TaskbarOverlayPolicy.ObjectIdWindow,
                TaskbarOverlayPolicy.ChildIdSelf,
                false));
            AssertEx.False(TaskbarOverlayPolicy.ShouldRefresh(true, 0x8005, 0, 0, false));
        }
    }
}
