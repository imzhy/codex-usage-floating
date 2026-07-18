using System.Drawing;
using System.Drawing.Text;

namespace ChatGPTUsageFloating.UI
{
    public static class FloatingVisualStyle
    {
        public const string HeaderTitle = "ChatGPT";

        public static readonly Size FullSize = new Size(236, 96);
        public static readonly Size HorizontalCapsuleSize = new Size(188, 34);
        public static readonly Size VerticalCapsuleSize = new Size(52, 154);
        public static readonly Size TaskbarHorizontalSize = new Size(158, 28);
        public static readonly Size TaskbarVerticalSize = new Size(56, 132);
        public static readonly RectangleF LeftUsageTile = new RectangleF(7f, 28f, 108f, 61f);
        public static readonly RectangleF RightUsageTile = new RectangleF(121f, 28f, 108f, 61f);

        public const StringAlignment UsageLabelAlignment = StringAlignment.Near;
        public const StringAlignment UsageValueAlignment = StringAlignment.Far;
        public const StringAlignment UsageDetailAlignment = StringAlignment.Near;
        public const StringFormatFlags HorizontalCapsuleFormatFlags = StringFormatFlags.NoWrap;

        public const float TitleFontPixels = 13f;
        public const float BadgeFontPixels = 10f;
        public const float LabelFontPixels = 10.5f;
        public const float ValueFontPixels = 20f;
        public const float StatusFontPixels = 14f;
        public const FontStyle StatusFontStyle = FontStyle.Regular;
        public const float DetailFontPixels = 10f;
        public const float CapsuleFontPixels = 10.5f;

        public const TextRenderingHint TextRenderingHint =
            System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        public static RectangleF GetUsageLabelBounds(RectangleF tile)
        {
            return new RectangleF(tile.Left + 8f, tile.Top + 3f, 28f, 25f);
        }

        public static RectangleF GetUsageValueBounds(RectangleF tile)
        {
            return new RectangleF(tile.Left + 36f, tile.Top + 1f, tile.Width - 44f, 28f);
        }

        public static RectangleF GetUsageDetailBounds(RectangleF tile)
        {
            return new RectangleF(tile.Left + 8f, tile.Top + 38f, tile.Width - 16f, 17f);
        }

        public static RectangleF GetUsageProgressBounds(RectangleF tile)
        {
            return new RectangleF(tile.Left + 8f, tile.Top + 30f, tile.Width - 16f, 4f);
        }

        public static RectangleF GetHorizontalCapsuleLabelBounds(RectangleF metric)
        {
            return new RectangleF(metric.Left, metric.Top, 17f, metric.Height);
        }

        public static RectangleF GetHorizontalCapsuleValueBounds(RectangleF metric)
        {
            return new RectangleF(metric.Left + 19f, metric.Top, metric.Width - 19f, metric.Height);
        }
    }
}
