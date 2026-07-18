using System.Collections.Generic;
using System.Drawing;
using ChatGPTUsageFloating.Platform;
using ChatGPTUsageFloating.UI;

namespace ChatGPTUsageFloating.Tests
{
    internal static class EdgeDockingTests
    {
        private static readonly Rectangle WorkingArea = new Rectangle(0, 0, 1920, 1040);

        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase("edge docking requires pointer and window near the same edge", RequiresPointerAndWindow));
            tests.Add(new TestCase("edge docking accepts windows that cross the pointer edge", AcceptsCrossedEdges));
            tests.Add(new TestCase("edge docking supports all four pointer edges", SupportsAllFourEdges));
            tests.Add(new TestCase("edge docking chooses the pointer-nearest edge at corners", ChoosesPointerNearestAtCorner));
            tests.Add(new TestCase("edge docking anchors capsules to the source window center", AnchorsCapsulesToSourceCenter));
            tests.Add(new TestCase("edge docking clamps anchored capsules inside the working area", ClampsCapsulesInsideWorkingArea));
            tests.Add(new TestCase("edge docking supports negative-coordinate working areas", SupportsNegativeCoordinates));
        }

        private static void RequiresPointerAndWindow()
        {
            AssertEx.Equal(
                DockEdge.Left,
                EdgeDocking.FindEdge(new Rectangle(12, 300, 236, 96), WorkingArea, new Point(8, 360), 20, 18));
            AssertEx.Equal(
                DockEdge.None,
                EdgeDocking.FindEdge(new Rectangle(100, 300, 236, 96), WorkingArea, new Point(8, 360), 20, 18));
            AssertEx.Equal(
                DockEdge.None,
                EdgeDocking.FindEdge(new Rectangle(0, 300, 236, 96), WorkingArea, new Point(200, 360), 20, 18));
            AssertEx.Equal(
                DockEdge.None,
                EdgeDocking.FindEdge(new Rectangle(0, 300, 236, 96), WorkingArea, new Point(1915, 360), 20, 18));
        }

        private static void AcceptsCrossedEdges()
        {
            AssertEx.Equal(
                DockEdge.Left,
                EdgeDocking.FindEdge(new Rectangle(-120, 300, 236, 96), WorkingArea, new Point(4, 360), 20, 18));
            AssertEx.Equal(
                DockEdge.Right,
                EdgeDocking.FindEdge(new Rectangle(1850, 300, 236, 96), WorkingArea, new Point(1918, 360), 20, 18));
            AssertEx.Equal(
                DockEdge.Top,
                EdgeDocking.FindEdge(new Rectangle(600, -80, 236, 96), WorkingArea, new Point(700, 3), 20, 18));
            AssertEx.Equal(
                DockEdge.Bottom,
                EdgeDocking.FindEdge(new Rectangle(600, 1010, 236, 96), WorkingArea, new Point(700, 1039), 20, 18));
        }

        private static void SupportsAllFourEdges()
        {
            AssertEx.Equal(DockEdge.Left, Find(new Rectangle(10, 350, 236, 96), new Point(5, 400)));
            AssertEx.Equal(DockEdge.Right, Find(new Rectangle(1670, 350, 236, 96), new Point(1917, 400)));
            AssertEx.Equal(DockEdge.Top, Find(new Rectangle(600, 10, 236, 96), new Point(700, 5)));
            AssertEx.Equal(DockEdge.Bottom, Find(new Rectangle(600, 930, 236, 96), new Point(700, 1037)));
        }

        private static void ChoosesPointerNearestAtCorner()
        {
            var bounds = new Rectangle(0, 0, 236, 96);
            AssertEx.Equal(DockEdge.Left, Find(bounds, new Point(3, 11)));
            AssertEx.Equal(DockEdge.Top, Find(bounds, new Point(12, 2)));
        }

        private static DockEdge Find(Rectangle bounds, Point pointer)
        {
            return EdgeDocking.FindEdge(bounds, WorkingArea, pointer, 20, 18);
        }

        private static void AnchorsCapsulesToSourceCenter()
        {
            var source = new Rectangle(600, 120, 236, 96);
            var horizontal = new Size(188, 38);
            var vertical = new Size(42, 154);

            AssertEx.Equal(new Rectangle(624, 0, 188, 38), EdgeDocking.GetDockedBounds(DockEdge.Top, WorkingArea, source, horizontal, vertical));
            AssertEx.Equal(new Rectangle(624, 1002, 188, 38), EdgeDocking.GetDockedBounds(DockEdge.Bottom, WorkingArea, source, horizontal, vertical));
            AssertEx.Equal(new Rectangle(0, 91, 42, 154), EdgeDocking.GetDockedBounds(DockEdge.Left, WorkingArea, source, horizontal, vertical));
            AssertEx.Equal(new Rectangle(1878, 91, 42, 154), EdgeDocking.GetDockedBounds(DockEdge.Right, WorkingArea, source, horizontal, vertical));
        }

        private static void ClampsCapsulesInsideWorkingArea()
        {
            var horizontal = new Size(188, 38);
            var vertical = new Size(42, 154);
            var aboveAndLeft = new Rectangle(-400, -300, 236, 96);
            var belowAndRight = new Rectangle(2200, 1300, 236, 96);

            AssertEx.Equal(new Rectangle(0, 0, 42, 154), EdgeDocking.GetDockedBounds(DockEdge.Left, WorkingArea, aboveAndLeft, horizontal, vertical));
            AssertEx.Equal(new Rectangle(0, 0, 188, 38), EdgeDocking.GetDockedBounds(DockEdge.Top, WorkingArea, aboveAndLeft, horizontal, vertical));
            AssertEx.Equal(new Rectangle(1878, 886, 42, 154), EdgeDocking.GetDockedBounds(DockEdge.Right, WorkingArea, belowAndRight, horizontal, vertical));
            AssertEx.Equal(new Rectangle(1732, 1002, 188, 38), EdgeDocking.GetDockedBounds(DockEdge.Bottom, WorkingArea, belowAndRight, horizontal, vertical));
        }

        private static void SupportsNegativeCoordinates()
        {
            var area = new Rectangle(-1920, -120, 1920, 1080);
            var source = new Rectangle(-1500, 120, 236, 96);
            var horizontal = new Size(188, 38);
            var vertical = new Size(42, 154);

            AssertEx.Equal(
                DockEdge.Left,
                EdgeDocking.FindEdge(new Rectangle(-1910, 120, 236, 96), area, new Point(-1916, 160), 20, 18));
            AssertEx.Equal(new Rectangle(-1920, 91, 42, 154), EdgeDocking.GetDockedBounds(DockEdge.Left, area, source, horizontal, vertical));
            AssertEx.Equal(new Rectangle(-1476, -120, 188, 38), EdgeDocking.GetDockedBounds(DockEdge.Top, area, source, horizontal, vertical));
        }
    }
}
