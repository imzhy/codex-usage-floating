using System.Drawing;

namespace ChatGPTUsageFloating.UI
{
    public sealed class ThemePalette
    {
        private ThemePalette(
            Color background,
            Color panel,
            Color primaryText,
            Color secondaryText,
            Color tertiaryText,
            Color quaternaryText,
            Color divider,
            Color progressTrack,
            Color accent,
            Color warning,
            Color danger,
            Color badgeBackground,
            Color inputBackground,
            Color windowBorder)
        {
            Background = background;
            Panel = panel;
            PrimaryText = primaryText;
            SecondaryText = secondaryText;
            TertiaryText = tertiaryText;
            QuaternaryText = quaternaryText;
            Divider = divider;
            ProgressTrack = progressTrack;
            Accent = accent;
            Warning = warning;
            Danger = danger;
            BadgeBackground = badgeBackground;
            InputBackground = inputBackground;
            WindowBorder = windowBorder;
        }

        public Color Background { get; private set; }
        public Color Panel { get; private set; }
        public Color PrimaryText { get; private set; }
        public Color SecondaryText { get; private set; }
        public Color TertiaryText { get; private set; }
        public Color QuaternaryText { get; private set; }
        public Color Divider { get; private set; }
        public Color ProgressTrack { get; private set; }
        public Color Accent { get; private set; }
        public Color Warning { get; private set; }
        public Color Danger { get; private set; }
        public Color BadgeBackground { get; private set; }
        public Color InputBackground { get; private set; }
        public Color WindowBorder { get; private set; }

        public static ThemePalette For(ResolvedTheme theme)
        {
            if (theme == ResolvedTheme.Light)
            {
                return new ThemePalette(
                    Color.FromArgb(245, 245, 245),
                    Color.FromArgb(255, 255, 255),
                    Color.FromArgb(217, 0, 0, 0),
                    Color.FromArgb(166, 0, 0, 0),
                    Color.FromArgb(115, 0, 0, 0),
                    Color.FromArgb(64, 0, 0, 0),
                    Color.FromArgb(240, 240, 240),
                    Color.FromArgb(15, 0, 0, 0),
                    UsageColorScale.Healthy,
                    UsageColorScale.Warning,
                    UsageColorScale.Danger,
                    Color.FromArgb(218, 242, 229),
                    Color.FromArgb(250, 250, 250),
                    Color.FromArgb(240, 240, 240));
            }

            return new ThemePalette(
                Color.FromArgb(0, 0, 0),
                Color.FromArgb(20, 20, 20),
                Color.FromArgb(217, 255, 255, 255),
                Color.FromArgb(166, 255, 255, 255),
                Color.FromArgb(115, 255, 255, 255),
                Color.FromArgb(64, 255, 255, 255),
                Color.FromArgb(48, 48, 48),
                Color.FromArgb(31, 255, 255, 255),
                UsageColorScale.Healthy,
                UsageColorScale.Warning,
                UsageColorScale.Danger,
                Color.FromArgb(46, 65, 58),
                Color.FromArgb(38, 38, 38),
                Color.FromArgb(48, 48, 48));
        }

        public static Color CompositeText(Color text, Color surface)
        {
            var alpha = text.A;
            var inverse = 255 - alpha;
            return Color.FromArgb(
                255,
                CompositeChannel(text.R, surface.R, alpha, inverse),
                CompositeChannel(text.G, surface.G, alpha, inverse),
                CompositeChannel(text.B, surface.B, alpha, inverse));
        }

        private static int CompositeChannel(
            int foreground,
            int background,
            int alpha,
            int inverse)
        {
            return ((foreground * alpha) + (background * inverse) + 127) / 255;
        }
    }
}
