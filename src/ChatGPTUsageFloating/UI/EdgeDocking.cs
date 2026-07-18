using System;
using System.Drawing;
using ChatGPTUsageFloating.Platform;

namespace ChatGPTUsageFloating.UI
{
    public static class EdgeDocking
    {
        public static DockEdge FindEdge(
            Rectangle bounds,
            Rectangle workingArea,
            Point pointer,
            int pointerThreshold,
            int windowThreshold)
        {
            if (workingArea.Width <= 0 || workingArea.Height <= 0)
                return DockEdge.None;

            var safePointerThreshold = Math.Max(0, pointerThreshold);
            var safeWindowThreshold = Math.Max(0, windowThreshold);
            var bestEdge = DockEdge.None;
            var bestPointerDistance = int.MaxValue;

            var withinVerticalSpan = pointer.Y >= workingArea.Top - safePointerThreshold &&
                                     pointer.Y <= workingArea.Bottom + safePointerThreshold;
            var withinHorizontalSpan = pointer.X >= workingArea.Left - safePointerThreshold &&
                                       pointer.X <= workingArea.Right + safePointerThreshold;

            if (withinVerticalSpan && bounds.Left <= workingArea.Left + safeWindowThreshold)
            {
                Consider(
                    DockEdge.Left,
                    Math.Abs(pointer.X - workingArea.Left),
                    safePointerThreshold,
                    ref bestEdge,
                    ref bestPointerDistance);
            }

            if (withinVerticalSpan && bounds.Right >= workingArea.Right - safeWindowThreshold)
            {
                Consider(
                    DockEdge.Right,
                    Math.Abs(pointer.X - workingArea.Right),
                    safePointerThreshold,
                    ref bestEdge,
                    ref bestPointerDistance);
            }

            if (withinHorizontalSpan && bounds.Top <= workingArea.Top + safeWindowThreshold)
            {
                Consider(
                    DockEdge.Top,
                    Math.Abs(pointer.Y - workingArea.Top),
                    safePointerThreshold,
                    ref bestEdge,
                    ref bestPointerDistance);
            }

            if (withinHorizontalSpan && bounds.Bottom >= workingArea.Bottom - safeWindowThreshold)
            {
                Consider(
                    DockEdge.Bottom,
                    Math.Abs(pointer.Y - workingArea.Bottom),
                    safePointerThreshold,
                    ref bestEdge,
                    ref bestPointerDistance);
            }

            return bestEdge;
        }

        public static Rectangle GetDockedBounds(
            DockEdge edge,
            Rectangle workingArea,
            Rectangle sourceBounds,
            Size horizontalSize,
            Size verticalSize)
        {
            if (edge == DockEdge.None || workingArea.Width <= 0 || workingArea.Height <= 0)
                return Rectangle.Empty;

            var horizontal = new Size(
                Math.Min(Math.Max(1, horizontalSize.Width), workingArea.Width),
                Math.Min(Math.Max(1, horizontalSize.Height), workingArea.Height));
            var vertical = new Size(
                Math.Min(Math.Max(1, verticalSize.Width), workingArea.Width),
                Math.Min(Math.Max(1, verticalSize.Height), workingArea.Height));

            if (edge == DockEdge.Left || edge == DockEdge.Right)
            {
                var x = edge == DockEdge.Left
                    ? workingArea.Left
                    : workingArea.Right - vertical.Width;
                var desiredY = sourceBounds.Top + (sourceBounds.Height - vertical.Height) / 2;
                var y = Clamp(desiredY, workingArea.Top, workingArea.Bottom - vertical.Height);
                return new Rectangle(x, y, vertical.Width, vertical.Height);
            }

            var desiredX = sourceBounds.Left + (sourceBounds.Width - horizontal.Width) / 2;
            var horizontalX = Clamp(desiredX, workingArea.Left, workingArea.Right - horizontal.Width);
            var horizontalY = edge == DockEdge.Top
                ? workingArea.Top
                : workingArea.Bottom - horizontal.Height;
            return new Rectangle(horizontalX, horizontalY, horizontal.Width, horizontal.Height);
        }

        private static int Clamp(int value, int minimum, int maximum)
        {
            return Math.Min(Math.Max(value, minimum), maximum);
        }

        private static void Consider(
            DockEdge edge,
            int pointerDistance,
            int threshold,
            ref DockEdge bestEdge,
            ref int bestPointerDistance)
        {
            if (pointerDistance <= threshold && pointerDistance < bestPointerDistance)
            {
                bestEdge = edge;
                bestPointerDistance = pointerDistance;
            }
        }
    }
}
