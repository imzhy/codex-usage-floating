using System.Collections.Generic;
using System.Drawing;
using ChatGPTUsageFloating.Platform;
using ChatGPTUsageFloating.UI;

namespace ChatGPTUsageFloating.Tests
{
    internal static class DockDragGestureTests
    {
        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase("dock drag maps inward direction for every edge", MapsInwardDirection));
            tests.Add(new TestCase("dock drag reports along-edge displacement", ReportsAlongEdgeDisplacement));
            tests.Add(new TestCase("dock drag does not unlock on slow or constant inward movement", RejectsUnacceleratedMovement));
            tests.Add(new TestCase("dock drag rejects the former small accelerating flick", RejectsFormerSmallFlick));
            tests.Add(new TestCase("dock drag unlocks on a stronger accelerating inward flick", UnlocksAcceleratingInwardFlick));
            tests.Add(new TestCase("dock drag scales unlock thresholds for DPI", ScalesThresholdsForDpi));
            tests.Add(new TestCase("dock drag click detection tracks maximum euclidean movement", TracksMaximumMovementForClicks));
        }

        private static void MapsInwardDirection()
        {
            AssertInward(DockEdge.Left, new Point(30, 0));
            AssertInward(DockEdge.Right, new Point(-30, 0));
            AssertInward(DockEdge.Top, new Point(0, 30));
            AssertInward(DockEdge.Bottom, new Point(0, -30));
        }

        private static void AssertInward(DockEdge edge, Point point)
        {
            var gesture = new DockDragGesture(edge, Point.Empty, 0, 1d);
            var update = gesture.Update(point, 100);
            AssertEx.Equal(30, update.InwardDistance);
        }

        private static void ReportsAlongEdgeDisplacement()
        {
            var side = new DockDragGesture(DockEdge.Left, new Point(100, 100), 0, 1d);
            var top = new DockDragGesture(DockEdge.Top, new Point(100, 100), 0, 1d);

            AssertEx.Equal(35, side.Update(new Point(100, 135), 50).AlongDistance);
            AssertEx.Equal(35, top.Update(new Point(135, 100), 50).AlongDistance);
        }

        private static void RejectsUnacceleratedMovement()
        {
            var gesture = new DockDragGesture(DockEdge.Left, Point.Empty, 0, 1d);
            AssertEx.False(gesture.Update(new Point(20, 0), 50).ShouldUnlock);
            AssertEx.False(gesture.Update(new Point(40, 0), 100).ShouldUnlock);

            var slow = new DockDragGesture(DockEdge.Left, Point.Empty, 0, 1d);
            AssertEx.False(slow.Update(new Point(20, 0), 100).ShouldUnlock);
            AssertEx.False(slow.Update(new Point(40, 0), 200).ShouldUnlock);
        }

        private static void UnlocksAcceleratingInwardFlick()
        {
            foreach (var edge in new[] { DockEdge.Left, DockEdge.Right, DockEdge.Top, DockEdge.Bottom })
            {
                var gesture = new DockDragGesture(edge, Point.Empty, 0, 1d);
                AssertEx.False(gesture.Update(InwardPoint(edge, 2), 50).ShouldUnlock);
                AssertEx.True(gesture.Update(InwardPoint(edge, 48), 100).ShouldUnlock, edge + " should unlock.");
            }
        }

        private static void RejectsFormerSmallFlick()
        {
            var gesture = new DockDragGesture(DockEdge.Left, Point.Empty, 0, 1d);
            AssertEx.False(gesture.Update(new Point(2, 0), 50).ShouldUnlock);
            AssertEx.False(gesture.Update(new Point(32, 0), 100).ShouldUnlock);
        }

        private static void ScalesThresholdsForDpi()
        {
            var gesture = new DockDragGesture(DockEdge.Left, Point.Empty, 0, 2d);
            AssertEx.False(gesture.Update(new Point(4, 0), 50).ShouldUnlock);
            AssertEx.False(gesture.Update(new Point(70, 0), 100).ShouldUnlock);
            AssertEx.True(gesture.Update(new Point(110, 0), 120).ShouldUnlock);
        }

        private static void TracksMaximumMovementForClicks()
        {
            var small = new DockDragGesture(DockEdge.Left, Point.Empty, 0, 1d);
            small.Update(new Point(3, 0), 20);
            AssertEx.True(small.IsClick(new Point(2, 0), 4));

            var exactBoundary = new DockDragGesture(DockEdge.Left, Point.Empty, 0, 1d);
            AssertEx.False(exactBoundary.IsClick(new Point(4, 0), 4));

            var diagonal = new DockDragGesture(DockEdge.Left, Point.Empty, 0, 1d);
            AssertEx.False(diagonal.IsClick(new Point(3, 3), 4));

            var returned = new DockDragGesture(DockEdge.Left, Point.Empty, 0, 1d);
            returned.Update(new Point(8, 0), 20);
            returned.Update(Point.Empty, 40);
            AssertEx.False(returned.IsClick(Point.Empty, 4));
        }

        private static Point InwardPoint(DockEdge edge, int distance)
        {
            switch (edge)
            {
                case DockEdge.Left:
                    return new Point(distance, 0);
                case DockEdge.Right:
                    return new Point(-distance, 0);
                case DockEdge.Top:
                    return new Point(0, distance);
                default:
                    return new Point(0, -distance);
            }
        }
    }
}
