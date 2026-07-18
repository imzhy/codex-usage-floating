using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace ChatGPTUsageFloating.UI
{
    internal interface ITaskbarOcclusionBackend
    {
        IntPtr GetWindowAbove(IntPtr window);

        bool IsWindowVisible(IntPtr window);

        bool TryGetBounds(IntPtr window, out Rectangle bounds);
    }

    internal sealed class NativeTaskbarOcclusionBackend : ITaskbarOcclusionBackend
    {
        private const uint WindowAbove = 3;

        public IntPtr GetWindowAbove(IntPtr window)
        {
            return GetWindow(window, WindowAbove);
        }

        public bool IsWindowVisible(IntPtr window)
        {
            return NativeIsWindowVisible(window);
        }

        public bool TryGetBounds(IntPtr window, out Rectangle bounds)
        {
            NativeRectangle native;
            if (!GetWindowRect(window, out native))
            {
                bounds = Rectangle.Empty;
                return false;
            }

            bounds = new Rectangle(
                native.Left,
                native.Top,
                native.Right - native.Left,
                native.Bottom - native.Top);
            return bounds.Width > 0 && bounds.Height > 0;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindow(IntPtr window, uint command);

        [DllImport("user32.dll", EntryPoint = "IsWindowVisible")]
        private static extern bool NativeIsWindowVisible(IntPtr window);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(
            IntPtr window,
            out NativeRectangle rectangle);

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRectangle
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }
    }

    internal static class TaskbarOcclusionGuard
    {
        private const int MaximumZOrderWalk = 512;
        private static readonly ITaskbarOcclusionBackend NativeBackend =
            new NativeTaskbarOcclusionBackend();

        public static bool IsOccluded(IntPtr widget, Rectangle bounds)
        {
            return IsOccluded(widget, bounds, NativeBackend);
        }

        internal static bool IsOccluded(
            IntPtr widget,
            Rectangle bounds,
            ITaskbarOcclusionBackend backend)
        {
            if (widget == IntPtr.Zero || bounds.Width <= 0 || bounds.Height <= 0)
                return false;
            if (backend == null)
                throw new ArgumentNullException("backend");

            var center = new Point(
                bounds.Left + bounds.Width / 2,
                bounds.Top + bounds.Height / 2);
            var candidate = backend.GetWindowAbove(widget);
            for (var index = 0;
                 candidate != IntPtr.Zero && index < MaximumZOrderWalk;
                 index++)
            {
                Rectangle candidateBounds;
                if (backend.IsWindowVisible(candidate) &&
                    backend.TryGetBounds(candidate, out candidateBounds) &&
                    candidateBounds.Contains(center))
                {
                    return true;
                }

                var next = backend.GetWindowAbove(candidate);
                if (next == candidate)
                    break;
                candidate = next;
            }
            return false;
        }
    }
}
