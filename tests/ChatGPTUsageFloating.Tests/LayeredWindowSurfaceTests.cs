using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using ChatGPTUsageFloating.UI;

namespace ChatGPTUsageFloating.Tests
{
    internal static class LayeredWindowSurfaceTests
    {
        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase("layered surface has antialiased premultiplied alpha corners", HasAntialiasedCorners));
            tests.Add(new TestCase("layered surface maps opacity to constant alpha", MapsOpacity));
        }

        private static void HasAntialiasedCorners()
        {
            var callbackInvoked = false;
            using (var bitmap = LayeredWindowSurface.Render(
                new Size(100, 50),
                96,
                12f,
                Color.FromArgb(28, 31, 38),
                Color.FromArgb(180, 255, 255, 255),
                delegate(Graphics graphics, float width, float height)
                {
                    callbackInvoked = true;
                    AssertEx.NearlyEqual(100d, width);
                    AssertEx.NearlyEqual(50d, height);
                }))
            {
                AssertEx.Equal(PixelFormat.Format32bppPArgb, bitmap.PixelFormat);
                AssertEx.Equal(0, bitmap.GetPixel(0, 0).A);
                AssertEx.Equal(255, bitmap.GetPixel(50, 25).A);
                AssertEx.True(HasTransitionAlpha(bitmap), "Rounded edge must contain partial alpha pixels.");
            }

            AssertEx.True(callbackInvoked);
        }

        private static void MapsOpacity()
        {
            AssertEx.Equal((byte)115, LayeredWindowSurface.OpacityToAlpha(45));
            AssertEx.Equal((byte)255, LayeredWindowSurface.OpacityToAlpha(100));
            AssertEx.Equal((byte)0, LayeredWindowSurface.OpacityToAlpha(0));
        }

        private static bool HasTransitionAlpha(Bitmap bitmap)
        {
            for (var y = 0; y < bitmap.Height; y++)
            {
                for (var x = 0; x < bitmap.Width; x++)
                {
                    var alpha = bitmap.GetPixel(x, y).A;
                    if (alpha > 0 && alpha < 255)
                        return true;
                }
            }

            return false;
        }
    }
}
