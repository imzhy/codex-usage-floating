using System.Collections.Generic;
using ChatGPTUsageFloating.Platform;
using ChatGPTUsageFloating.UI;

namespace ChatGPTUsageFloating.Tests
{
    internal static class ThemeResolverTests
    {
        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase("theme auto resolves light Windows theme", AutoResolvesLightWindowsTheme));
            tests.Add(new TestCase("theme auto resolves dark Windows theme", AutoResolvesDarkWindowsTheme));
            tests.Add(new TestCase("theme dark overrides light Windows theme", DarkOverridesLightWindowsTheme));
            tests.Add(new TestCase("theme light overrides dark Windows theme", LightOverridesDarkWindowsTheme));
            tests.Add(new TestCase("theme undefined value resolves like auto for light Windows theme", UndefinedResolvesLikeAutoForLightWindowsTheme));
            tests.Add(new TestCase("theme undefined value resolves like auto for dark Windows theme", UndefinedResolvesLikeAutoForDarkWindowsTheme));
        }

        private static void AutoResolvesLightWindowsTheme()
        {
            AssertEx.Equal(ResolvedTheme.Light, ThemeResolver.Resolve(ThemeMode.Auto, true));
        }

        private static void AutoResolvesDarkWindowsTheme()
        {
            AssertEx.Equal(ResolvedTheme.Dark, ThemeResolver.Resolve(ThemeMode.Auto, false));
        }

        private static void DarkOverridesLightWindowsTheme()
        {
            AssertEx.Equal(ResolvedTheme.Dark, ThemeResolver.Resolve(ThemeMode.Dark, true));
        }

        private static void LightOverridesDarkWindowsTheme()
        {
            AssertEx.Equal(ResolvedTheme.Light, ThemeResolver.Resolve(ThemeMode.Light, false));
        }

        private static void UndefinedResolvesLikeAutoForLightWindowsTheme()
        {
            AssertEx.Equal(ResolvedTheme.Light, ThemeResolver.Resolve((ThemeMode)999, true));
        }

        private static void UndefinedResolvesLikeAutoForDarkWindowsTheme()
        {
            AssertEx.Equal(ResolvedTheme.Dark, ThemeResolver.Resolve((ThemeMode)(-1), false));
        }
    }
}
