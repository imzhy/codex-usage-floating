using System;
using System.Drawing;

namespace ChatGPTUsageFloating.UI
{
    public static class DpiLayout
    {
        public static Size ScaleClientSize(int logicalWidth, int logicalHeight, int dpi)
        {
            var safeDpi = Math.Max(96, dpi);
            var scale = safeDpi / 96d;
            return new Size(
                (int)Math.Round(logicalWidth * scale, MidpointRounding.AwayFromZero),
                (int)Math.Round(logicalHeight * scale, MidpointRounding.AwayFromZero));
        }

        public static Point ScalePoint(Point point, int fromDpi, int toDpi)
        {
            var safeFromDpi = Math.Max(96, fromDpi);
            var safeToDpi = Math.Max(96, toDpi);
            var scale = safeToDpi / (double)safeFromDpi;
            return new Point(
                (int)Math.Round(point.X * scale, MidpointRounding.AwayFromZero),
                (int)Math.Round(point.Y * scale, MidpointRounding.AwayFromZero));
        }
    }
}
