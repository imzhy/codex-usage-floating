using System.Collections.Generic;
using System.Drawing;
using ChatGPTUsageFloating.UI;

namespace ChatGPTUsageFloating.Tests
{
    internal static class ThemePaletteTests
    {
        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase("theme palettes use different backgrounds", PalettesUseDifferentBackgrounds));
            tests.Add(new TestCase("dark palette primary text is brighter than background", DarkPrimaryTextIsBrighterThanBackground));
            tests.Add(new TestCase("light palette primary text is darker than background", LightPrimaryTextIsDarkerThanBackground));
            tests.Add(new TestCase("theme palettes expose visible status and surface colors", PalettesExposeVisibleStatusAndSurfaceColors));
            tests.Add(new TestCase("theme palettes expose exact usage status colors", PalettesExposeExactUsageStatusColors));
            tests.Add(new TestCase("theme palettes expose exact dark and light design tokens", PalettesExposeExactDesignTokens));
            tests.Add(new TestCase("theme text alpha composites exactly over opaque surfaces", TextAlphaCompositesExactly));
        }

        private static void PalettesUseDifferentBackgrounds()
        {
            var dark = ThemePalette.For(ResolvedTheme.Dark);
            var light = ThemePalette.For(ResolvedTheme.Light);

            AssertEx.False(dark.Background.IsEmpty);
            AssertEx.False(light.Background.IsEmpty);
            AssertEx.False(dark.Background.ToArgb() == light.Background.ToArgb());
        }

        private static void DarkPrimaryTextIsBrighterThanBackground()
        {
            var palette = ThemePalette.For(ResolvedTheme.Dark);

            AssertEx.True(
                Luminance(palette.PrimaryText) > Luminance(palette.Background),
                "Dark theme primary text must be brighter than its background.");
        }

        private static void LightPrimaryTextIsDarkerThanBackground()
        {
            var palette = ThemePalette.For(ResolvedTheme.Light);

            AssertEx.True(
                Luminance(palette.PrimaryText) < Luminance(palette.Background),
                "Light theme primary text must be darker than its background.");
        }

        private static void PalettesExposeVisibleStatusAndSurfaceColors()
        {
            AssertVisibleColors(ThemePalette.For(ResolvedTheme.Dark));
            AssertVisibleColors(ThemePalette.For(ResolvedTheme.Light));
        }

        private static void PalettesExposeExactUsageStatusColors()
        {
            AssertExactUsageStatusColors(ThemePalette.For(ResolvedTheme.Dark));
            AssertExactUsageStatusColors(ThemePalette.For(ResolvedTheme.Light));
        }

        private static void PalettesExposeExactDesignTokens()
        {
            var dark = ThemePalette.For(ResolvedTheme.Dark);
            AssertEx.Equal(ColorTranslator.FromHtml("#000000").ToArgb(), dark.Background.ToArgb());
            AssertEx.Equal(ColorTranslator.FromHtml("#141414").ToArgb(), dark.Panel.ToArgb());
            AssertEx.Equal(Color.FromArgb(31, 255, 255, 255).ToArgb(), dark.ProgressTrack.ToArgb());
            AssertEx.Equal(ColorTranslator.FromHtml("#303030").ToArgb(), dark.WindowBorder.ToArgb());
            AssertEx.Equal(dark.WindowBorder.ToArgb(), dark.Divider.ToArgb());
            AssertEx.Equal(Color.FromArgb(217, 255, 255, 255).ToArgb(), dark.PrimaryText.ToArgb());
            AssertEx.Equal(Color.FromArgb(166, 255, 255, 255).ToArgb(), dark.SecondaryText.ToArgb());
            AssertEx.Equal(Color.FromArgb(115, 255, 255, 255).ToArgb(), dark.TertiaryText.ToArgb());
            AssertEx.Equal(Color.FromArgb(64, 255, 255, 255).ToArgb(), dark.QuaternaryText.ToArgb());

            var light = ThemePalette.For(ResolvedTheme.Light);
            AssertEx.Equal(ColorTranslator.FromHtml("#F5F5F5").ToArgb(), light.Background.ToArgb());
            AssertEx.Equal(ColorTranslator.FromHtml("#FFFFFF").ToArgb(), light.Panel.ToArgb());
            AssertEx.Equal(Color.FromArgb(15, 0, 0, 0).ToArgb(), light.ProgressTrack.ToArgb());
            AssertEx.Equal(ColorTranslator.FromHtml("#F0F0F0").ToArgb(), light.WindowBorder.ToArgb());
            AssertEx.Equal(light.WindowBorder.ToArgb(), light.Divider.ToArgb());
            AssertEx.Equal(Color.FromArgb(217, 0, 0, 0).ToArgb(), light.PrimaryText.ToArgb());
            AssertEx.Equal(Color.FromArgb(166, 0, 0, 0).ToArgb(), light.SecondaryText.ToArgb());
            AssertEx.Equal(Color.FromArgb(115, 0, 0, 0).ToArgb(), light.TertiaryText.ToArgb());
            AssertEx.Equal(Color.FromArgb(64, 0, 0, 0).ToArgb(), light.QuaternaryText.ToArgb());
        }

        private static void TextAlphaCompositesExactly()
        {
            var dark = ThemePalette.For(ResolvedTheme.Dark);
            AssertEx.Equal(
                ColorTranslator.FromHtml("#D9D9D9").ToArgb(),
                ThemePalette.CompositeText(dark.PrimaryText, dark.Background).ToArgb());
            AssertEx.Equal(
                ColorTranslator.FromHtml("#737373").ToArgb(),
                ThemePalette.CompositeText(dark.TertiaryText, dark.Background).ToArgb());

            var light = ThemePalette.For(ResolvedTheme.Light);
            AssertEx.Equal(
                ColorTranslator.FromHtml("#252525").ToArgb(),
                ThemePalette.CompositeText(light.PrimaryText, light.Background).ToArgb());
            AssertEx.Equal(
                ColorTranslator.FromHtml("#878787").ToArgb(),
                ThemePalette.CompositeText(light.TertiaryText, light.Background).ToArgb());
        }

        private static void AssertExactUsageStatusColors(ThemePalette palette)
        {
            AssertEx.Equal(ColorTranslator.FromHtml("#52C41A").ToArgb(), palette.Accent.ToArgb());
            AssertEx.Equal(ColorTranslator.FromHtml("#FAAD14").ToArgb(), palette.Warning.ToArgb());
            AssertEx.Equal(ColorTranslator.FromHtml("#FF4D4F").ToArgb(), palette.Danger.ToArgb());
        }

        private static void AssertVisibleColors(ThemePalette palette)
        {
            var colors = new[]
            {
                palette.Accent,
                palette.Warning,
                palette.Danger,
                palette.BadgeBackground,
                palette.InputBackground
            };

            foreach (var color in colors)
            {
                AssertEx.False(color.IsEmpty, "Palette colors must not be empty.");
                AssertEx.True(color.A > 0, "Palette colors must be visible.");
                AssertEx.True(
                    ColorDistance(color, palette.Background) >= 12,
                    "Palette colors must be visibly distinct from the background.");
            }
        }

        private static double Luminance(Color color)
        {
            return (0.2126 * color.R) + (0.7152 * color.G) + (0.0722 * color.B);
        }

        private static int ColorDistance(Color left, Color right)
        {
            return System.Math.Abs(left.R - right.R)
                + System.Math.Abs(left.G - right.G)
                + System.Math.Abs(left.B - right.B);
        }
    }
}
