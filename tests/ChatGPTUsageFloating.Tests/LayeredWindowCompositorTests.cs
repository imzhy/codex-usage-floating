using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using ChatGPTUsageFloating.UI;

namespace ChatGPTUsageFloating.Tests
{
    internal static class LayeredWindowCompositorTests
    {
        private const int WsExLayered = 0x00080000;
        private const int WsPopup = unchecked((int)0x80000000);

        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase(
                "layered compositor uploads a real premultiplied alpha window",
                UploadsRealLayeredWindow));
            tests.Add(new TestCase(
                "layered compositor retains the previous frame on native failure",
                ReturnsFalseOnNativeFailure));
        }

        private static void UploadsRealLayeredWindow()
        {
            var window = new NativeWindow();
            try
            {
                window.CreateHandle(new CreateParams
                {
                    X = 0,
                    Y = 0,
                    Width = 100,
                    Height = 50,
                    Style = WsPopup,
                    ExStyle = WsExLayered
                });

                using (var surface = CreateSurface())
                {
                    AssertEx.True(LayeredWindowCompositor.TryUpdate(
                        window.Handle,
                        surface,
                        Point.Empty,
                        255));
                }
            }
            finally
            {
                window.DestroyHandle();
            }
        }

        private static void ReturnsFalseOnNativeFailure()
        {
            using (var surface = CreateSurface())
            {
                AssertEx.False(LayeredWindowCompositor.TryUpdate(
                    new IntPtr(-1),
                    surface,
                    Point.Empty,
                    255));
            }
        }

        private static Bitmap CreateSurface()
        {
            return LayeredWindowSurface.Render(
                new Size(100, 50),
                96,
                12f,
                Color.FromArgb(28, 31, 38),
                Color.FromArgb(180, 255, 255, 255),
                null);
        }
    }
}
