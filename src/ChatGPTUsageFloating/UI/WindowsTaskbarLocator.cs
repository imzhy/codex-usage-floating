using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using ChatGPTUsageFloating.Platform;

namespace ChatGPTUsageFloating.UI
{
    public sealed class WindowsTaskbarInfo
    {
        public WindowsTaskbarInfo(
            IntPtr handle,
            DockEdge edge,
            Rectangle bounds,
            Rectangle notificationBounds,
            Rectangle screenBounds,
            int dpi)
        {
            Handle = handle;
            Edge = edge;
            Bounds = bounds;
            NotificationBounds = notificationBounds;
            ScreenBounds = screenBounds;
            Dpi = dpi;
        }

        public IntPtr Handle { get; private set; }

        public DockEdge Edge { get; private set; }

        public Rectangle Bounds { get; private set; }

        public Rectangle NotificationBounds { get; private set; }

        public Rectangle ScreenBounds { get; private set; }

        public int Dpi { get; private set; }
    }

    public static class WindowsTaskbarLocator
    {
        private const uint GetAncestorRoot = 2;

        internal static bool IsTaskbarWindow(IntPtr window)
        {
            if (window == IntPtr.Zero)
                return false;

            var root = GetAncestor(window, GetAncestorRoot);
            if (root == IntPtr.Zero)
                root = window;
            var className = GetWindowClassName(root);
            return string.Equals(className, "Shell_TrayWnd", StringComparison.Ordinal) ||
                   string.Equals(
                       className,
                       "Shell_SecondaryTrayWnd",
                       StringComparison.Ordinal);
        }

        public static WindowsTaskbarInfo FindForScreen(Rectangle preferredScreen)
        {
            var taskbars = new List<WindowsTaskbarInfo>();
            EnumWindowsProc callback = delegate(IntPtr window, IntPtr parameter)
            {
                if (!IsWindowVisible(window))
                    return true;

                var className = GetWindowClassName(window);
                if (!string.Equals(className, "Shell_TrayWnd", StringComparison.Ordinal) &&
                    !string.Equals(className, "Shell_SecondaryTrayWnd", StringComparison.Ordinal))
                {
                    return true;
                }

                NativeRectangle nativeBounds;
                if (!GetWindowRect(window, out nativeBounds))
                    return true;

                var bounds = nativeBounds.ToRectangle();
                if (bounds.Width <= 0 || bounds.Height <= 0)
                    return true;

                var screenBounds = Screen.FromRectangle(bounds).Bounds;
                var edge = TaskbarPlacement.ResolveEdge(bounds, screenBounds);
                if (edge == DockEdge.None)
                    return true;

                taskbars.Add(new WindowsTaskbarInfo(
                    window,
                    edge,
                    bounds,
                    FindNotificationBounds(window),
                    screenBounds,
                    GetWindowDpi(window)));
                return true;
            };
            EnumWindows(callback, IntPtr.Zero);

            WindowsTaskbarInfo best = null;
            var bestIntersectionArea = -1L;
            foreach (var taskbar in taskbars)
            {
                var intersection = Rectangle.Intersect(
                    preferredScreen,
                    taskbar.ScreenBounds);
                var area = (long)intersection.Width * intersection.Height;
                if (area > bestIntersectionArea)
                {
                    best = taskbar;
                    bestIntersectionArea = area;
                }
            }
            return best;
        }

        private static Rectangle FindNotificationBounds(IntPtr taskbar)
        {
            var result = Rectangle.Empty;
            EnumWindowsProc callback = delegate(IntPtr window, IntPtr parameter)
            {
                if (!string.Equals(
                    GetWindowClassName(window),
                    "TrayNotifyWnd",
                    StringComparison.Ordinal))
                {
                    return true;
                }

                NativeRectangle nativeBounds;
                if (GetWindowRect(window, out nativeBounds))
                    result = nativeBounds.ToRectangle();
                return false;
            };
            EnumChildWindows(taskbar, callback, IntPtr.Zero);
            return result;
        }

        private static string GetWindowClassName(IntPtr window)
        {
            var builder = new StringBuilder(128);
            return GetClassName(window, builder, builder.Capacity) > 0
                ? builder.ToString()
                : string.Empty;
        }

        private static int GetWindowDpi(IntPtr window)
        {
            try
            {
                var dpi = GetDpiForWindow(window);
                return dpi == 0 ? 96 : (int)dpi;
            }
            catch (EntryPointNotFoundException)
            {
                return 96;
            }
        }

        private delegate bool EnumWindowsProc(IntPtr window, IntPtr parameter);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr parameter);

        [DllImport("user32.dll")]
        private static extern bool EnumChildWindows(
            IntPtr parent,
            EnumWindowsProc callback,
            IntPtr parameter);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr window);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(
            IntPtr window,
            out NativeRectangle rectangle);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(
            IntPtr window,
            StringBuilder className,
            int maximumCount);

        [DllImport("user32.dll")]
        private static extern IntPtr GetAncestor(IntPtr window, uint flags);

        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr window);

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRectangle
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;

            public Rectangle ToRectangle()
            {
                return new Rectangle(
                    Left,
                    Top,
                    Right - Left,
                    Bottom - Top);
            }
        }
    }
}
