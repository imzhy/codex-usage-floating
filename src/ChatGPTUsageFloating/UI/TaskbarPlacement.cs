using System;
using System.Drawing;
using ChatGPTUsageFloating.Platform;

namespace ChatGPTUsageFloating.UI
{
    public static class TaskbarPlacement
    {
        public static DockEdge ResolveEdge(
            Rectangle taskbarBounds,
            Rectangle screenBounds)
        {
            if (taskbarBounds.Width <= 0 || taskbarBounds.Height <= 0 ||
                screenBounds.Width <= 0 || screenBounds.Height <= 0)
            {
                return DockEdge.None;
            }

            if (taskbarBounds.Width >= taskbarBounds.Height)
            {
                var topDistance = Math.Abs(taskbarBounds.Top - screenBounds.Top);
                var bottomDistance = Math.Abs(screenBounds.Bottom - taskbarBounds.Bottom);
                return topDistance <= bottomDistance ? DockEdge.Top : DockEdge.Bottom;
            }

            var leftDistance = Math.Abs(taskbarBounds.Left - screenBounds.Left);
            var rightDistance = Math.Abs(screenBounds.Right - taskbarBounds.Right);
            return leftDistance <= rightDistance ? DockEdge.Left : DockEdge.Right;
        }

        public static Rectangle GetBounds(
            DockEdge edge,
            Rectangle taskbarBounds,
            Rectangle notificationBounds,
            Size horizontalSize,
            Size verticalSize,
            int gap)
        {
            if (edge == DockEdge.None ||
                taskbarBounds.Width <= 0 ||
                taskbarBounds.Height <= 0)
            {
                return Rectangle.Empty;
            }

            var horizontal = edge == DockEdge.Top || edge == DockEdge.Bottom;
            var requested = horizontal ? horizontalSize : verticalSize;
            var width = Math.Max(1, Math.Min(requested.Width, taskbarBounds.Width));
            var height = Math.Max(1, Math.Min(requested.Height, taskbarBounds.Height));
            var safeGap = Math.Max(0, gap);

            int x;
            int y;
            if (horizontal)
            {
                var anchorRight = HasUsableNotificationBounds(
                    taskbarBounds,
                    notificationBounds)
                        ? notificationBounds.Left
                        : taskbarBounds.Right;
                x = Clamp(
                    anchorRight - width - safeGap,
                    taskbarBounds.Left,
                    taskbarBounds.Right - width);
                y = taskbarBounds.Top + (taskbarBounds.Height - height) / 2;
            }
            else
            {
                var anchorBottom = HasUsableNotificationBounds(
                    taskbarBounds,
                    notificationBounds)
                        ? notificationBounds.Top
                        : taskbarBounds.Bottom;
                x = taskbarBounds.Left + (taskbarBounds.Width - width) / 2;
                y = Clamp(
                    anchorBottom - height - safeGap,
                    taskbarBounds.Top,
                    taskbarBounds.Bottom - height);
            }

            return new Rectangle(x, y, width, height);
        }

        private static bool HasUsableNotificationBounds(
            Rectangle taskbarBounds,
            Rectangle notificationBounds)
        {
            return notificationBounds.Width > 0 &&
                   notificationBounds.Height > 0 &&
                   Rectangle.Intersect(taskbarBounds, notificationBounds).Width > 0 &&
                   Rectangle.Intersect(taskbarBounds, notificationBounds).Height > 0;
        }

        private static int Clamp(int value, int minimum, int maximum)
        {
            if (maximum < minimum)
                return minimum;
            return Math.Min(Math.Max(value, minimum), maximum);
        }
    }
}
