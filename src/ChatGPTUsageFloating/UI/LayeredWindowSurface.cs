using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace ChatGPTUsageFloating.UI
{
    public static class LayeredWindowSurface
    {
        public static Bitmap Render(
            Size pixelSize,
            int dpi,
            float logicalCornerRadius,
            Color background,
            Color border,
            Action<Graphics, float, float> drawContent)
        {
            if (pixelSize.Width <= 0 || pixelSize.Height <= 0)
                throw new ArgumentOutOfRangeException("pixelSize");

            var safeDpi = Math.Max(96, dpi);
            var scale = safeDpi / 96f;
            var logicalWidth = pixelSize.Width / scale;
            var logicalHeight = pixelSize.Height / scale;
            var bitmap = new Bitmap(
                pixelSize.Width,
                pixelSize.Height,
                PixelFormat.Format32bppPArgb);
            bitmap.SetResolution(safeDpi, safeDpi);

            try
            {
                using (var graphics = Graphics.FromImage(bitmap))
                {
                    graphics.Clear(Color.Transparent);
                    graphics.CompositingQuality = CompositingQuality.HighQuality;
                    graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    graphics.ScaleTransform(scale, scale);

                    var backgroundBounds = new RectangleF(0f, 0f, logicalWidth, logicalHeight);
                    using (var backgroundPath = RoundedRectanglePath(
                        backgroundBounds,
                        logicalCornerRadius))
                    using (var backgroundBrush = new SolidBrush(background))
                    {
                        graphics.CompositingMode = CompositingMode.SourceCopy;
                        graphics.FillPath(backgroundBrush, backgroundPath);
                    }

                    graphics.CompositingMode = CompositingMode.SourceOver;
                    var borderBounds = new RectangleF(
                        0.5f,
                        0.5f,
                        Math.Max(1f, logicalWidth - 1f),
                        Math.Max(1f, logicalHeight - 1f));
                    using (var borderPath = RoundedRectanglePath(
                        borderBounds,
                        Math.Max(1f, logicalCornerRadius - 0.5f)))
                    using (var borderPen = new Pen(border, 1f))
                        graphics.DrawPath(borderPen, borderPath);

                    if (drawContent != null)
                        drawContent(graphics, logicalWidth, logicalHeight);
                }

                return bitmap;
            }
            catch
            {
                bitmap.Dispose();
                throw;
            }
        }

        public static byte OpacityToAlpha(int opacityPercent)
        {
            var safePercent = Math.Max(0, Math.Min(100, opacityPercent));
            return (byte)Math.Round(
                safePercent * 255d / 100d,
                MidpointRounding.AwayFromZero);
        }

        private static GraphicsPath RoundedRectanglePath(RectangleF rectangle, float radius)
        {
            var safeRadius = Math.Max(
                0.5f,
                Math.Min(radius, Math.Min(rectangle.Width, rectangle.Height) / 2f));
            var diameter = safeRadius * 2f;
            var path = new GraphicsPath();
            path.AddArc(rectangle.Left, rectangle.Top, diameter, diameter, 180, 90);
            path.AddArc(rectangle.Right - diameter, rectangle.Top, diameter, diameter, 270, 90);
            path.AddArc(rectangle.Right - diameter, rectangle.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(rectangle.Left, rectangle.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
