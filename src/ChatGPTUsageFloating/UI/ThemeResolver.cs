using ChatGPTUsageFloating.Platform;

namespace ChatGPTUsageFloating.UI
{
    public enum ResolvedTheme
    {
        Dark = 0,
        Light = 1
    }

    public static class ThemeResolver
    {
        public static ResolvedTheme Resolve(ThemeMode selectedMode, bool windowsUsesLightTheme)
        {
            switch (selectedMode)
            {
                case ThemeMode.Dark:
                    return ResolvedTheme.Dark;
                case ThemeMode.Light:
                    return ResolvedTheme.Light;
                default:
                    return windowsUsesLightTheme ? ResolvedTheme.Light : ResolvedTheme.Dark;
            }
        }
    }
}
