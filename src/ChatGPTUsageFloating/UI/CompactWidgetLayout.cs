using System;
using System.Drawing;

namespace ChatGPTUsageFloating.UI
{
    public sealed class CompactWidgetLayoutResult
    {
        internal CompactWidgetLayoutResult(
            Size size,
            RectangleF firstLabelBounds,
            RectangleF firstValueBounds,
            RectangleF secondLabelBounds,
            RectangleF secondValueBounds,
            float dividerX,
            float dividerY)
        {
            Size = size;
            FirstLabelBounds = firstLabelBounds;
            FirstValueBounds = firstValueBounds;
            SecondLabelBounds = secondLabelBounds;
            SecondValueBounds = secondValueBounds;
            DividerX = dividerX;
            DividerY = dividerY;
        }

        public Size Size { get; private set; }

        public RectangleF FirstLabelBounds { get; private set; }

        public RectangleF FirstValueBounds { get; private set; }

        public RectangleF SecondLabelBounds { get; private set; }

        public RectangleF SecondValueBounds { get; private set; }

        public float DividerX { get; private set; }

        public float DividerY { get; private set; }
    }

    public static class CompactWidgetLayout
    {
        public const float HorizontalOuterPadding = 10f;
        public const float CapsuleHorizontalPadding = 10f;
        public const float VerticalOuterPadding = 3f;
        public const float LabelValueGap = 8f;
        public const float DividerGap = 4f;
        public const float DividerThickness = 1f;
        public const float VerticalMetricPadding = 3f;
        public const int HorizontalMinimumWidth = 84;
        public const int VerticalMinimumWidth = 34;
        public const int VerticalMinimumHeight = 84;

        public static CompactWidgetLayoutResult CalculateHorizontal(
            SizeF firstLabel,
            SizeF firstValue,
            SizeF secondLabel,
            SizeF secondValue,
            int maximumWidth,
            int height,
            float horizontalOuterPadding = HorizontalOuterPadding)
        {
            var safeMaximumWidth = Math.Max(1, maximumWidth);
            var safeHeight = Math.Max(1, height);
            var safeHorizontalOuterPadding = Safe(horizontalOuterPadding);
            var firstLabelWidth = Safe(firstLabel.Width);
            var firstValueWidth = Safe(firstValue.Width);
            var secondLabelWidth = Safe(secondLabel.Width);
            var secondValueWidth = Safe(secondValue.Width);
            var firstRequested = firstLabelWidth + LabelValueGap + firstValueWidth;
            var secondRequested = secondLabelWidth + LabelValueGap + secondValueWidth;
            var fixedWidth = safeHorizontalOuterPadding * 2f +
                             DividerGap * 2f + DividerThickness;
            var desiredWidth = Ceiling(fixedWidth + firstRequested + secondRequested);
            var minimum = Math.Min(HorizontalMinimumWidth, safeMaximumWidth);
            var width = Math.Min(safeMaximumWidth, Math.Max(minimum, desiredWidth));
            var available = Math.Max(2f, width - fixedWidth);
            float firstMetricWidth;
            float secondMetricWidth;
            AllocatePair(
                firstRequested,
                secondRequested,
                firstLabelWidth + LabelValueGap + 1f,
                secondLabelWidth + LabelValueGap + 1f,
                available,
                out firstMetricWidth,
                out secondMetricWidth);

            var contentTop = 1f;
            var contentHeight = Math.Max(1f, safeHeight - 2f);
            var firstMetricLeft = safeHorizontalOuterPadding;
            var dividerX = firstMetricLeft + firstMetricWidth + DividerGap;
            var secondMetricLeft = dividerX + DividerThickness + DividerGap;

            RectangleF firstLabelBounds;
            RectangleF firstValueBounds;
            CreateHorizontalMetricBounds(
                firstMetricLeft,
                contentTop,
                firstMetricWidth,
                contentHeight,
                firstLabelWidth,
                out firstLabelBounds,
                out firstValueBounds);
            RectangleF secondLabelBounds;
            RectangleF secondValueBounds;
            CreateHorizontalMetricBounds(
                secondMetricLeft,
                contentTop,
                secondMetricWidth,
                contentHeight,
                secondLabelWidth,
                out secondLabelBounds,
                out secondValueBounds);

            return new CompactWidgetLayoutResult(
                new Size(width, safeHeight),
                firstLabelBounds,
                firstValueBounds,
                secondLabelBounds,
                secondValueBounds,
                dividerX,
                0f);
        }

        public static CompactWidgetLayoutResult CalculateVertical(
            SizeF firstLabel,
            SizeF firstValue,
            SizeF secondLabel,
            SizeF secondValue,
            int maximumWidth,
            int maximumHeight,
            float horizontalOuterPadding = HorizontalOuterPadding)
        {
            var safeMaximumWidth = Math.Max(1, maximumWidth);
            var safeMaximumHeight = Math.Max(1, maximumHeight);
            var safeHorizontalOuterPadding = Safe(horizontalOuterPadding);
            var maximumTextWidth = Math.Max(
                Math.Max(Safe(firstLabel.Width), Safe(firstValue.Width)),
                Math.Max(Safe(secondLabel.Width), Safe(secondValue.Width)));
            var desiredWidth = Ceiling(maximumTextWidth + safeHorizontalOuterPadding * 2f);
            var minimumWidth = Math.Min(VerticalMinimumWidth, safeMaximumWidth);
            var width = Math.Min(safeMaximumWidth, Math.Max(minimumWidth, desiredWidth));

            var firstRequested = VerticalMetricPadding * 2f +
                                 Safe(firstLabel.Height) + LabelValueGap + Safe(firstValue.Height);
            var secondRequested = VerticalMetricPadding * 2f +
                                  Safe(secondLabel.Height) + LabelValueGap + Safe(secondValue.Height);
            var fixedHeight = VerticalOuterPadding * 2f +
                              DividerGap * 2f + DividerThickness;
            var desiredHeight = Ceiling(fixedHeight + firstRequested + secondRequested);
            var minimumHeight = Math.Min(VerticalMinimumHeight, safeMaximumHeight);
            var height = Math.Min(safeMaximumHeight, Math.Max(minimumHeight, desiredHeight));
            var available = Math.Max(2f, height - fixedHeight);
            float firstMetricHeight;
            float secondMetricHeight;
            AllocatePair(
                firstRequested,
                secondRequested,
                VerticalMetricPadding * 2f + LabelValueGap + 2f,
                VerticalMetricPadding * 2f + LabelValueGap + 2f,
                available,
                out firstMetricHeight,
                out secondMetricHeight);

            var firstMetricTop = VerticalOuterPadding;
            var dividerY = firstMetricTop + firstMetricHeight + DividerGap;
            var secondMetricTop = dividerY + DividerThickness + DividerGap;
            RectangleF firstLabelBounds;
            RectangleF firstValueBounds;
            CreateVerticalMetricBounds(
                width,
                firstMetricTop,
                firstMetricHeight,
                Safe(firstLabel.Height),
                safeHorizontalOuterPadding,
                out firstLabelBounds,
                out firstValueBounds);
            RectangleF secondLabelBounds;
            RectangleF secondValueBounds;
            CreateVerticalMetricBounds(
                width,
                secondMetricTop,
                secondMetricHeight,
                Safe(secondLabel.Height),
                safeHorizontalOuterPadding,
                out secondLabelBounds,
                out secondValueBounds);

            return new CompactWidgetLayoutResult(
                new Size(width, height),
                firstLabelBounds,
                firstValueBounds,
                secondLabelBounds,
                secondValueBounds,
                0f,
                dividerY);
        }

        private static void CreateHorizontalMetricBounds(
            float left,
            float top,
            float width,
            float height,
            float labelWidth,
            out RectangleF label,
            out RectangleF value)
        {
            var safeLabelWidth = Math.Min(Math.Max(0f, labelWidth), Math.Max(0f, width));
            label = new RectangleF(left, top, safeLabelWidth, height);
            var valueLeft = Math.Min(left + width, label.Right + LabelValueGap);
            value = new RectangleF(
                valueLeft,
                top,
                Math.Max(0f, left + width - valueLeft),
                height);
        }

        private static void CreateVerticalMetricBounds(
            float width,
            float top,
            float height,
            float requestedLabelHeight,
            float horizontalOuterPadding,
            out RectangleF label,
            out RectangleF value)
        {
            var contentLeft = horizontalOuterPadding;
            var contentWidth = Math.Max(1f, width - horizontalOuterPadding * 2f);
            var contentTop = top + VerticalMetricPadding;
            var availableHeight = Math.Max(1f, height - VerticalMetricPadding * 2f);
            var labelHeight = Math.Min(requestedLabelHeight, availableHeight);
            label = new RectangleF(contentLeft, contentTop, contentWidth, labelHeight);
            var valueTop = Math.Min(top + height - VerticalMetricPadding, label.Bottom + LabelValueGap);
            value = new RectangleF(
                contentLeft,
                valueTop,
                contentWidth,
                Math.Max(0f, top + height - VerticalMetricPadding - valueTop));
        }

        private static void AllocatePair(
            float firstRequested,
            float secondRequested,
            float firstMinimum,
            float secondMinimum,
            float available,
            out float first,
            out float second)
        {
            var requested = Math.Max(0.001f, firstRequested + secondRequested);
            if (requested <= available)
            {
                var extra = available - requested;
                first = firstRequested + extra / 2f;
                second = available - first;
                return;
            }

            if (firstMinimum + secondMinimum <= available)
            {
                first = available * firstRequested / requested;
                first = Math.Max(firstMinimum, Math.Min(first, available - secondMinimum));
                second = available - first;
                return;
            }

            first = available / 2f;
            second = available - first;
        }

        private static int Ceiling(float value)
        {
            return Math.Max(1, (int)Math.Ceiling(value));
        }

        private static float Safe(float value)
        {
            return float.IsNaN(value) || float.IsInfinity(value)
                ? 0f
                : Math.Max(0f, value);
        }
    }
}
