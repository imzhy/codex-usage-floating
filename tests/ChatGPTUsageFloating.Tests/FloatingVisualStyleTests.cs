using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.Reflection;
using ChatGPTUsageFloating.UI;

namespace ChatGPTUsageFloating.Tests
{
    internal static class FloatingVisualStyleTests
    {
        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase("floating visual style uses the smaller compact sizes", UsesCompactSizes));
            tests.Add(new TestCase("floating visual style reserves readable usage text bounds", ReservesReadableUsageTextBounds));
            tests.Add(new TestCase("floating visual style keeps supporting text readable", KeepsSupportingTextReadable));
            tests.Add(new TestCase("floating visual style uses a smaller unavailable value font", UsesSmallerStatusFont));
            tests.Add(new TestCase("floating visual style uses ClearType text rendering", UsesClearType));
            tests.Add(new TestCase("settings visual style uses explicit readable fonts", UsesExplicitSettingsFonts));
            tests.Add(new TestCase("floating header uses ChatGPT label", UsesChatGptHeaderLabel));
            tests.Add(new TestCase("settings layout increases vertical spacing", SettingsLayoutIncreasesVerticalSpacing));
            tests.Add(new TestCase("taskbar widget uses compact horizontal and vertical sizes", TaskbarWidgetUsesCompactSizes));
            tests.Add(new TestCase("horizontal taskbar metric reserves unlimited value text", HorizontalTaskbarMetricReservesUnlimitedValueText));
        }

        private static void UsesCompactSizes()
        {
            AssertEx.Equal(new Size(236, 96), FloatingVisualStyle.FullSize);
            AssertEx.Equal(new Size(188, 34), FloatingVisualStyle.HorizontalCapsuleSize);
            AssertEx.Equal(new Size(52, 154), FloatingVisualStyle.VerticalCapsuleSize);
            AssertEx.Equal(new RectangleF(7f, 28f, 108f, 61f), FloatingVisualStyle.LeftUsageTile);
            AssertEx.Equal(new RectangleF(121f, 28f, 108f, 61f), FloatingVisualStyle.RightUsageTile);
            AssertEx.Equal(StringAlignment.Near, FloatingVisualStyle.UsageLabelAlignment);
            AssertEx.Equal(StringAlignment.Far, FloatingVisualStyle.UsageValueAlignment);
            AssertEx.Equal(StringAlignment.Near, FloatingVisualStyle.UsageDetailAlignment);
        }

        private static void KeepsSupportingTextReadable()
        {
            AssertEx.NearlyEqual(13d, FloatingVisualStyle.TitleFontPixels);
            AssertEx.NearlyEqual(10d, FloatingVisualStyle.BadgeFontPixels);
            AssertEx.NearlyEqual(12d, FloatingVisualStyle.LabelFontPixels);
            AssertEx.NearlyEqual(15d, FloatingVisualStyle.ValueFontPixels);
            AssertEx.True(FloatingVisualStyle.ValueFontPixels > FloatingVisualStyle.LabelFontPixels);
            AssertEx.True(
                FloatingVisualStyle.ValueFontPixels - FloatingVisualStyle.LabelFontPixels <= 3f,
                "The percentage should be only slightly larger than the period label.");
            AssertEx.NearlyEqual(10d, FloatingVisualStyle.DetailFontPixels);
            AssertEx.NearlyEqual(10.5d, FloatingVisualStyle.CapsuleFontPixels);
        }

        private static void ReservesReadableUsageTextBounds()
        {
            var tile = FloatingVisualStyle.LeftUsageTile;

            var label = FloatingVisualStyle.GetUsageLabelBounds(tile);
            var value = FloatingVisualStyle.GetUsageValueBounds(tile);
            var progress = FloatingVisualStyle.GetUsageProgressBounds(tile);
            var detail = FloatingVisualStyle.GetUsageDetailBounds(tile);

            AssertEx.Equal(new RectangleF(15f, 31f, 28f, 25f), label);
            AssertEx.Equal(new RectangleF(43f, 29f, 64f, 28f), value);
            AssertEx.Equal(new RectangleF(15f, 58f, 92f, 4f), progress);
            AssertEx.Equal(new RectangleF(15f, 66f, 92f, 17f), detail);
            AssertEx.True(tile.Contains(label));
            AssertEx.True(tile.Contains(value));
            AssertEx.True(tile.Contains(progress));
            AssertEx.True(tile.Contains(detail));
            AssertEx.True(label.Right <= value.Left);
            AssertEx.True(Math.Max(label.Bottom, value.Bottom) <= progress.Top);
            AssertEx.True(progress.Bottom <= detail.Top);
        }

        private static void UsesSmallerStatusFont()
        {
            AssertEx.NearlyEqual(15d, FloatingVisualStyle.ValueFontPixels);
            AssertEx.NearlyEqual(14d, FloatingVisualStyle.StatusFontPixels);
            AssertEx.True(FloatingVisualStyle.StatusFontPixels < FloatingVisualStyle.ValueFontPixels);
            AssertEx.Equal(FontStyle.Regular, FloatingVisualStyle.StatusFontStyle);
        }

        private static void UsesClearType()
        {
            AssertEx.Equal(TextRenderingHint.ClearTypeGridFit, FloatingVisualStyle.TextRenderingHint);
        }

        private static void UsesExplicitSettingsFonts()
        {
            AssertEx.NearlyEqual(17d, SettingsVisualStyle.TitleFontPixels);
            AssertEx.NearlyEqual(11d, SettingsVisualStyle.SubtitleFontPixels);
            AssertEx.NearlyEqual(12d, SettingsVisualStyle.FieldFontPixels);
            AssertEx.NearlyEqual(10d, SettingsVisualStyle.NoteFontPixels);
        }

        private static void UsesChatGptHeaderLabel()
        {
            AssertEx.Equal("ChatGPT", FloatingVisualStyle.HeaderTitle);
        }

        private static void SettingsLayoutIncreasesVerticalSpacing()
        {
            AssertEx.Equal(new Size(360, 333), SettingsVisualStyle.ClientSize);
            AssertEx.Equal(new Size(332, 213), SettingsVisualStyle.PanelSize);
            AssertEx.Equal(9, SettingsVisualStyle.OpacityControlTop);
            AssertEx.Equal(53, SettingsVisualStyle.StartupControlTop);
            AssertEx.Equal(92, SettingsVisualStyle.PlanControlTop);
            AssertEx.Equal(133, SettingsVisualStyle.ThemeControlTop);
            AssertEx.Equal(174, SettingsVisualStyle.LanguageControlTop);
            AssertEx.Equal(291, SettingsVisualStyle.FooterNoteTop);
            AssertEx.Equal(294, SettingsVisualStyle.FooterButtonTop);
            AssertEx.True(
                SettingsVisualStyle.PlanControlTop - SettingsVisualStyle.StartupControlTop >= 39,
                "Settings rows should have a visibly larger vertical gap.");
            AssertEx.True(
                SettingsVisualStyle.ThemeControlTop - SettingsVisualStyle.PlanControlTop >= 39,
                "Settings rows should have a visibly larger vertical gap.");
            AssertEx.True(
                SettingsVisualStyle.LanguageControlTop - SettingsVisualStyle.ThemeControlTop >= 39,
                "Settings rows should have a visibly larger vertical gap.");
        }

        private static void TaskbarWidgetUsesCompactSizes()
        {
            AssertEx.Equal(new Size(158, 28), FloatingVisualStyle.TaskbarHorizontalSize);
            AssertEx.Equal(new Size(56, 132), FloatingVisualStyle.TaskbarVerticalSize);
        }

        private static void HorizontalTaskbarMetricReservesUnlimitedValueText()
        {
            var metric = new RectangleF(2f, 1f, 76f, 28f);
            var style = typeof(FloatingVisualStyle);
            var labelBoundsMethod = style.GetMethod("GetHorizontalCapsuleLabelBounds", BindingFlags.Public | BindingFlags.Static);
            var valueBoundsMethod = style.GetMethod("GetHorizontalCapsuleValueBounds", BindingFlags.Public | BindingFlags.Static);
            var formatFlagsField = style.GetField("HorizontalCapsuleFormatFlags", BindingFlags.Public | BindingFlags.Static);

            AssertEx.NotNull(labelBoundsMethod, "Horizontal taskbar label bounds API is required.");
            AssertEx.NotNull(valueBoundsMethod, "Horizontal taskbar value bounds API is required.");
            AssertEx.NotNull(formatFlagsField, "Horizontal taskbar format flags API is required.");

            var labelBounds = (RectangleF)labelBoundsMethod.Invoke(null, new object[] { metric });
            var valueBounds = (RectangleF)valueBoundsMethod.Invoke(null, new object[] { metric });

            AssertEx.Equal(new RectangleF(2f, 1f, 17f, 28f), labelBounds);
            AssertEx.Equal(new RectangleF(21f, 1f, 57f, 28f), valueBounds);
            AssertEx.Equal(StringFormatFlags.NoWrap, (StringFormatFlags)formatFlagsField.GetValue(null));
            AssertEx.Equal(new Size(158, 28), FloatingVisualStyle.TaskbarHorizontalSize);
        }
    }
}
