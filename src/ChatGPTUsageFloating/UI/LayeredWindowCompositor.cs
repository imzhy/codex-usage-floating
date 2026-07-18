using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;

namespace ChatGPTUsageFloating.UI
{
    public static class LayeredWindowCompositor
    {
        private const int UlwAlpha = 0x00000002;
        private const byte AcSrcOver = 0x00;
        private const byte AcSrcAlpha = 0x01;

        public static bool TryUpdate(
            IntPtr windowHandle,
            Bitmap surface,
            Point screenLocation,
            byte opacity)
        {
            if (windowHandle == IntPtr.Zero)
                throw new ArgumentException("A live window handle is required.", "windowHandle");
            if (surface == null)
                throw new ArgumentNullException("surface");

            try
            {
                UpdateCore(windowHandle, surface, screenLocation, opacity);
                return true;
            }
            catch (ExternalException)
            {
                return false;
            }
        }

        private static void UpdateCore(
            IntPtr windowHandle,
            Bitmap surface,
            Point screenLocation,
            byte opacity)
        {

            var screenDc = GetDC(IntPtr.Zero);
            if (screenDc == IntPtr.Zero)
                throw new Win32Exception(Marshal.GetLastWin32Error());

            var memoryDc = IntPtr.Zero;
            var bitmapHandle = IntPtr.Zero;
            var previousObject = IntPtr.Zero;
            try
            {
                memoryDc = CreateCompatibleDC(screenDc);
                if (memoryDc == IntPtr.Zero)
                    throw new Win32Exception(Marshal.GetLastWin32Error());

                bitmapHandle = surface.GetHbitmap(Color.FromArgb(0));
                if (bitmapHandle == IntPtr.Zero)
                    throw new Win32Exception(Marshal.GetLastWin32Error());

                previousObject = SelectObject(memoryDc, bitmapHandle);
                if (previousObject == IntPtr.Zero || previousObject == new IntPtr(-1))
                    throw new Win32Exception(Marshal.GetLastWin32Error());

                var destination = new NativePoint(screenLocation.X, screenLocation.Y);
                var size = new NativeSize(surface.Width, surface.Height);
                var source = new NativePoint(0, 0);
                var blend = new BlendFunction
                {
                    BlendOp = AcSrcOver,
                    BlendFlags = 0,
                    SourceConstantAlpha = opacity,
                    AlphaFormat = AcSrcAlpha
                };

                if (!UpdateLayeredWindow(
                    windowHandle,
                    screenDc,
                    ref destination,
                    ref size,
                    memoryDc,
                    ref source,
                    0,
                    ref blend,
                    UlwAlpha))
                {
                    throw new Win32Exception(Marshal.GetLastWin32Error());
                }
            }
            finally
            {
                if (previousObject != IntPtr.Zero &&
                    previousObject != new IntPtr(-1) &&
                    memoryDc != IntPtr.Zero)
                {
                    SelectObject(memoryDc, previousObject);
                }
                if (bitmapHandle != IntPtr.Zero)
                    DeleteObject(bitmapHandle);
                if (memoryDc != IntPtr.Zero)
                    DeleteDC(memoryDc);
                ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr GetDC(IntPtr windowHandle);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern int ReleaseDC(IntPtr windowHandle, IntPtr deviceContext);

        [DllImport("gdi32.dll", SetLastError = true)]
        private static extern IntPtr CreateCompatibleDC(IntPtr deviceContext);

        [DllImport("gdi32.dll", SetLastError = true)]
        private static extern bool DeleteDC(IntPtr deviceContext);

        [DllImport("gdi32.dll", SetLastError = true)]
        private static extern IntPtr SelectObject(IntPtr deviceContext, IntPtr graphicObject);

        [DllImport("gdi32.dll", SetLastError = true)]
        private static extern bool DeleteObject(IntPtr graphicObject);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UpdateLayeredWindow(
            IntPtr windowHandle,
            IntPtr destinationDeviceContext,
            ref NativePoint destination,
            ref NativeSize size,
            IntPtr sourceDeviceContext,
            ref NativePoint source,
            int colorKey,
            ref BlendFunction blend,
            int flags);

        [StructLayout(LayoutKind.Sequential)]
        private struct NativePoint
        {
            public NativePoint(int x, int y)
            {
                X = x;
                Y = y;
            }

            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeSize
        {
            public NativeSize(int width, int height)
            {
                Width = width;
                Height = height;
            }

            public int Width;
            public int Height;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct BlendFunction
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }
    }
}
