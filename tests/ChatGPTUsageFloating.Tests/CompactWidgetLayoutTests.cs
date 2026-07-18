using System.Collections.Generic;
using System.Drawing;
using ChatGPTUsageFloating.UI;

namespace ChatGPTUsageFloating.Tests
{
    internal static class CompactWidgetLayoutTests
    {
        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase("compact horizontal layout grows with content", HorizontalLayoutGrowsWithContent));
            tests.Add(new TestCase("compact horizontal layout respects maximum width", HorizontalLayoutRespectsMaximumWidth));
            tests.Add(new TestCase("compact horizontal layout uses tight gaps and padding", HorizontalLayoutUsesTightSpacing));
            tests.Add(new TestCase("compact vertical layout is content sized and capped", VerticalLayoutIsContentSizedAndCapped));
            tests.Add(new TestCase("capsule horizontal layout adds only side padding", CapsuleHorizontalLayoutAddsOnlySidePadding));
            tests.Add(new TestCase("capsule vertical layout adds only side padding", CapsuleVerticalLayoutAddsOnlySidePadding));
        }

        private static void HorizontalLayoutGrowsWithContent()
        {
            var shortLayout = CompactWidgetLayout.CalculateHorizontal(
                new SizeF(14f, 14f),
                new SizeF(24f, 14f),
                new SizeF(14f, 14f),
                new SizeF(24f, 14f),
                158,
                28);
            var unlimitedLayout = CompactWidgetLayout.CalculateHorizontal(
                new SizeF(14f, 14f),
                new SizeF(44f, 14f),
                new SizeF(14f, 14f),
                new SizeF(24f, 14f),
                158,
                28);

            AssertEx.True(unlimitedLayout.Size.Width > shortLayout.Size.Width);
            AssertEx.Equal(28, shortLayout.Size.Height);
            AssertEx.True(shortLayout.Size.Width < 158);
        }

        private static void HorizontalLayoutRespectsMaximumWidth()
        {
            var layout = CompactWidgetLayout.CalculateHorizontal(
                new SizeF(30f, 14f),
                new SizeF(100f, 14f),
                new SizeF(30f, 14f),
                new SizeF(100f, 14f),
                120,
                28);

            AssertEx.Equal(new Size(120, 28), layout.Size);
            AssertEx.True(layout.FirstValueBounds.Right <= layout.DividerX - CompactWidgetLayout.DividerGap);
            AssertEx.True(layout.SecondValueBounds.Right <= layout.Size.Width - CompactWidgetLayout.HorizontalOuterPadding);
        }

        private static void HorizontalLayoutUsesTightSpacing()
        {
            var layout = CompactWidgetLayout.CalculateHorizontal(
                new SizeF(14f, 14f),
                new SizeF(32f, 14f),
                new SizeF(14f, 14f),
                new SizeF(32f, 14f),
                158,
                28);

            AssertEx.Equal(10f, CompactWidgetLayout.HorizontalOuterPadding);
            AssertEx.Equal(8f, CompactWidgetLayout.LabelValueGap);
            AssertEx.Equal(4f, CompactWidgetLayout.DividerGap);
            AssertEx.NearlyEqual(
                CompactWidgetLayout.LabelValueGap,
                layout.FirstValueBounds.Left - layout.FirstLabelBounds.Right);
        }

        private static void VerticalLayoutIsContentSizedAndCapped()
        {
            var compact = CompactWidgetLayout.CalculateVertical(
                new SizeF(14f, 14f),
                new SizeF(30f, 14f),
                new SizeF(14f, 14f),
                new SizeF(30f, 14f),
                56,
                154);
            var wide = CompactWidgetLayout.CalculateVertical(
                new SizeF(14f, 14f),
                new SizeF(80f, 14f),
                new SizeF(14f, 14f),
                new SizeF(80f, 14f),
                56,
                154);

            AssertEx.True(compact.Size.Height < 154);
            AssertEx.True(compact.Size.Width < 56);
            AssertEx.Equal(56, wide.Size.Width);
            AssertEx.True(compact.FirstValueBounds.Bottom < compact.DividerY);
            AssertEx.True(compact.SecondValueBounds.Bottom <= compact.Size.Height - CompactWidgetLayout.VerticalOuterPadding);
        }

        private static void CapsuleHorizontalLayoutAddsOnlySidePadding()
        {
            var taskbar = CompactWidgetLayout.CalculateHorizontal(
                new SizeF(14f, 14f),
                new SizeF(32f, 14f),
                new SizeF(14f, 14f),
                new SizeF(32f, 14f),
                188,
                34);
            var capsule = CompactWidgetLayout.CalculateHorizontal(
                new SizeF(14f, 14f),
                new SizeF(32f, 14f),
                new SizeF(14f, 14f),
                new SizeF(32f, 14f),
                188,
                34,
                CompactWidgetLayout.CapsuleHorizontalPadding);

            AssertEx.Equal(10f, CompactWidgetLayout.HorizontalOuterPadding);
            AssertEx.Equal(10f, CompactWidgetLayout.CapsuleHorizontalPadding);
            AssertEx.Equal(10f, taskbar.FirstLabelBounds.Left);
            AssertEx.Equal(10f, capsule.FirstLabelBounds.Left);
            AssertEx.True(
                capsule.SecondValueBounds.Right <=
                capsule.Size.Width - CompactWidgetLayout.CapsuleHorizontalPadding);
            AssertEx.Equal(taskbar.Size.Height, capsule.Size.Height);
            AssertEx.Equal(taskbar.FirstLabelBounds.Top, capsule.FirstLabelBounds.Top);
            AssertEx.Equal(taskbar.FirstLabelBounds.Height, capsule.FirstLabelBounds.Height);
        }

        private static void CapsuleVerticalLayoutAddsOnlySidePadding()
        {
            var taskbar = CompactWidgetLayout.CalculateVertical(
                new SizeF(14f, 14f),
                new SizeF(30f, 14f),
                new SizeF(14f, 14f),
                new SizeF(30f, 14f),
                56,
                154);
            var capsule = CompactWidgetLayout.CalculateVertical(
                new SizeF(14f, 14f),
                new SizeF(30f, 14f),
                new SizeF(14f, 14f),
                new SizeF(30f, 14f),
                56,
                154,
                CompactWidgetLayout.CapsuleHorizontalPadding);

            AssertEx.Equal(10f, taskbar.FirstLabelBounds.Left);
            AssertEx.Equal(10f, capsule.FirstLabelBounds.Left);
            AssertEx.True(
                capsule.FirstLabelBounds.Right <=
                capsule.Size.Width - CompactWidgetLayout.CapsuleHorizontalPadding);
            AssertEx.Equal(taskbar.Size.Height, capsule.Size.Height);
            AssertEx.Equal(taskbar.FirstLabelBounds.Top, capsule.FirstLabelBounds.Top);
            AssertEx.Equal(taskbar.SecondValueBounds.Bottom, capsule.SecondValueBounds.Bottom);
        }
    }
}
