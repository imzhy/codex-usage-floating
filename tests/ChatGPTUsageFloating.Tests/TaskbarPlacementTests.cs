using System.Collections.Generic;
using System.Drawing;
using ChatGPTUsageFloating.Platform;
using ChatGPTUsageFloating.UI;

namespace ChatGPTUsageFloating.Tests
{
    internal static class TaskbarPlacementTests
    {
        private static readonly Size HorizontalSize = new Size(158, 30);
        private static readonly Size VerticalSize = new Size(42, 132);

        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase("taskbar placement anchors horizontal widgets before notification area", AnchorsHorizontalWidgets));
            tests.Add(new TestCase("taskbar placement anchors vertical widgets above notification area", AnchorsVerticalWidgets));
            tests.Add(new TestCase("taskbar placement uses taskbar end when notification area is missing", UsesTaskbarEndWithoutNotification));
            tests.Add(new TestCase("taskbar placement supports negative coordinates and clamps size", SupportsNegativeCoordinatesAndClamps));
            tests.Add(new TestCase("taskbar placement resolves every taskbar edge", ResolvesEveryTaskbarEdge));
        }

        private static void AnchorsHorizontalWidgets()
        {
            var bottom = TaskbarPlacement.GetBounds(
                DockEdge.Bottom,
                new Rectangle(0, 1040, 2560, 40),
                new Rectangle(2300, 1040, 260, 40),
                HorizontalSize,
                VerticalSize,
                6);
            AssertEx.Equal(new Rectangle(2136, 1045, 158, 30), bottom);

            var top = TaskbarPlacement.GetBounds(
                DockEdge.Top,
                new Rectangle(0, 0, 2560, 40),
                new Rectangle(2300, 0, 260, 40),
                HorizontalSize,
                VerticalSize,
                6);
            AssertEx.Equal(new Rectangle(2136, 5, 158, 30), top);
        }

        private static void AnchorsVerticalWidgets()
        {
            var right = TaskbarPlacement.GetBounds(
                DockEdge.Right,
                new Rectangle(2520, 0, 40, 1080),
                new Rectangle(2520, 800, 40, 280),
                HorizontalSize,
                VerticalSize,
                6);
            AssertEx.Equal(new Rectangle(2520, 662, 40, 132), right);

            var left = TaskbarPlacement.GetBounds(
                DockEdge.Left,
                new Rectangle(0, 0, 48, 1080),
                new Rectangle(0, 800, 48, 280),
                HorizontalSize,
                VerticalSize,
                6);
            AssertEx.Equal(new Rectangle(3, 662, 42, 132), left);
        }

        private static void UsesTaskbarEndWithoutNotification()
        {
            var bounds = TaskbarPlacement.GetBounds(
                DockEdge.Bottom,
                new Rectangle(0, 1040, 2560, 40),
                Rectangle.Empty,
                HorizontalSize,
                VerticalSize,
                6);

            AssertEx.Equal(new Rectangle(2396, 1045, 158, 30), bounds);
        }

        private static void SupportsNegativeCoordinatesAndClamps()
        {
            var negative = TaskbarPlacement.GetBounds(
                DockEdge.Bottom,
                new Rectangle(-1920, 1040, 1920, 40),
                new Rectangle(-300, 1040, 300, 40),
                HorizontalSize,
                VerticalSize,
                6);
            AssertEx.Equal(new Rectangle(-464, 1045, 158, 30), negative);

            var tiny = TaskbarPlacement.GetBounds(
                DockEdge.Top,
                new Rectangle(0, 0, 100, 24),
                Rectangle.Empty,
                HorizontalSize,
                VerticalSize,
                6);
            AssertEx.Equal(new Rectangle(0, 0, 100, 24), tiny);

            AssertEx.Equal(
                Rectangle.Empty,
                TaskbarPlacement.GetBounds(
                    DockEdge.None,
                    new Rectangle(0, 0, 100, 24),
                    Rectangle.Empty,
                    HorizontalSize,
                    VerticalSize,
                    6));
        }

        private static void ResolvesEveryTaskbarEdge()
        {
            var screen = new Rectangle(-1920, 0, 1920, 1080);
            AssertEx.Equal(
                DockEdge.Top,
                TaskbarPlacement.ResolveEdge(new Rectangle(-1920, 0, 1920, 40), screen));
            AssertEx.Equal(
                DockEdge.Bottom,
                TaskbarPlacement.ResolveEdge(new Rectangle(-1920, 1040, 1920, 40), screen));
            AssertEx.Equal(
                DockEdge.Left,
                TaskbarPlacement.ResolveEdge(new Rectangle(-1920, 0, 40, 1080), screen));
            AssertEx.Equal(
                DockEdge.Right,
                TaskbarPlacement.ResolveEdge(new Rectangle(-40, 0, 40, 1080), screen));
            AssertEx.Equal(DockEdge.None, TaskbarPlacement.ResolveEdge(Rectangle.Empty, screen));
        }
    }
}
