using System;
using System.Collections.Generic;
using System.Drawing;
using ChatGPTUsageFloating.UI;

namespace ChatGPTUsageFloating.Tests
{
    internal static class TaskbarOcclusionGuardTests
    {
        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase("taskbar guard ignores non-overlapping windows above", IgnoresNonOverlappingWindows));
            tests.Add(new TestCase("taskbar guard detects a covering window", DetectsCoveringWindow));
        }

        private static void IgnoresNonOverlappingWindows()
        {
            var widget = new IntPtr(10);
            var backend = new FakeOcclusionBackend();
            backend.Above[widget] = new IntPtr(11);
            backend.Above[new IntPtr(11)] = IntPtr.Zero;
            backend.Bounds[new IntPtr(11)] = new Rectangle(0, 0, 20, 20);
            AssertEx.False(TaskbarOcclusionGuard.IsOccluded(
                widget,
                new Rectangle(100, 100, 120, 30),
                backend));
        }

        private static void DetectsCoveringWindow()
        {
            var backend = new FakeOcclusionBackend();
            backend.Above[new IntPtr(10)] = new IntPtr(99);
            backend.Above[new IntPtr(99)] = IntPtr.Zero;
            backend.Bounds[new IntPtr(99)] = new Rectangle(90, 90, 200, 100);
            AssertEx.True(TaskbarOcclusionGuard.IsOccluded(
                new IntPtr(10),
                new Rectangle(100, 100, 120, 30),
                backend));
        }

        private sealed class FakeOcclusionBackend : ITaskbarOcclusionBackend
        {
            public readonly Dictionary<IntPtr, IntPtr> Above =
                new Dictionary<IntPtr, IntPtr>();
            public readonly Dictionary<IntPtr, Rectangle> Bounds =
                new Dictionary<IntPtr, Rectangle>();

            public IntPtr GetWindowAbove(IntPtr window)
            {
                IntPtr above;
                return Above.TryGetValue(window, out above) ? above : IntPtr.Zero;
            }

            public bool IsWindowVisible(IntPtr window)
            {
                return true;
            }

            public bool TryGetBounds(IntPtr window, out Rectangle bounds)
            {
                return Bounds.TryGetValue(window, out bounds);
            }
        }
    }
}
