using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using ChatGPTUsageFloating.Platform;

namespace ChatGPTUsageFloating.Tests
{
    internal static class AppSettingsTests
    {
        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase("settings round-trip window and display preferences", RoundTripsPreferences));
            tests.Add(new TestCase("settings ignore malformed values and restore safe defaults", IgnoresMalformedValues));
            tests.Add(new TestCase("settings default theme to auto when theme is missing", DefaultsThemeToAutoWhenMissing));
            tests.Add(new TestCase("settings default display mode to floating when missing", DefaultsDisplayModeToFloatingWhenMissing));
            tests.Add(new TestCase("settings default language to Chinese when language is missing", DefaultsLanguageToChineseWhenMissing));
            tests.Add(new TestCase("settings reject numeric language values", RejectsNumericLanguageValues));
            tests.Add(new TestCase("settings use the ChatGPT application data directory", UsesChatGptApplicationDataDirectory));
            tests.Add(new TestCase("settings ignore legacy application data", IgnoresLegacyApplicationData));
        }

        private static void RoundTripsPreferences()
        {
            WithTempFile(path =>
            {
                var written = new AppSettings(path)
                {
                    WindowX = 123,
                    WindowY = -45,
                    OpacityPercent = 72,
                    DockEdge = DockEdge.Left,
                    PlanDisplayMode = PlanDisplayMode.Pro20x,
                    ThemeMode = ThemeMode.Light,
                    LanguageMode = LanguageMode.English,
                    UsageDisplayMode = UsageDisplayMode.Taskbar
                };
                written.Save();

                var read = new AppSettings(path);
                read.Load();
                AssertEx.Equal((int?)123, read.WindowX);
                AssertEx.Equal((int?)-45, read.WindowY);
                AssertEx.Equal(72, read.OpacityPercent);
                AssertEx.Equal(DockEdge.Left, read.DockEdge);
                AssertEx.Equal(PlanDisplayMode.Pro20x, read.PlanDisplayMode);
                AssertEx.Equal(ThemeMode.Light, read.ThemeMode);
                AssertEx.Equal(LanguageMode.English, read.LanguageMode);
                AssertEx.Equal(UsageDisplayMode.Taskbar, read.UsageDisplayMode);
            });
        }

        private static void IgnoresMalformedValues()
        {
            WithTempFile(path =>
            {
                File.WriteAllText(path, "X=abc\nY=22\nOpacity=999\nDockEdge=Diagonal\nPlanDisplay=Unlimited\nTheme=Neon\nLanguage=Klingon\nDisplayMode=Overlay\nUnknown=7");
                var settings = new AppSettings(path);
                settings.Load();
                AssertEx.Null(settings.WindowX);
                AssertEx.Equal((int?)22, settings.WindowY);
                AssertEx.Equal(95, settings.OpacityPercent);
                AssertEx.Equal(DockEdge.None, settings.DockEdge);
                AssertEx.Equal(PlanDisplayMode.Auto, settings.PlanDisplayMode);
                AssertEx.Equal(ThemeMode.Auto, settings.ThemeMode);
                AssertEx.Equal(LanguageMode.Chinese, settings.LanguageMode);
                AssertEx.Equal(UsageDisplayMode.Floating, settings.UsageDisplayMode);

                settings.OpacityPercent = 1;
                AssertEx.Equal(45, settings.OpacityPercent);
                settings.OpacityPercent = 999;
                AssertEx.Equal(100, settings.OpacityPercent);
            });
        }

        private static void DefaultsThemeToAutoWhenMissing()
        {
            WithTempFile(path =>
            {
                File.WriteAllText(path, "Opacity=80");
                var settings = new AppSettings(path)
                {
                    ThemeMode = ThemeMode.Dark
                };

                settings.Load();

                AssertEx.Equal(ThemeMode.Auto, settings.ThemeMode);
            });
        }

        private static void DefaultsDisplayModeToFloatingWhenMissing()
        {
            WithTempFile(path =>
            {
                File.WriteAllText(path, "Opacity=80");
                var settings = new AppSettings(path)
                {
                    UsageDisplayMode = UsageDisplayMode.Taskbar
                };

                settings.Load();

                AssertEx.Equal(UsageDisplayMode.Floating, settings.UsageDisplayMode);
            });
        }

        private static void DefaultsLanguageToChineseWhenMissing()
        {
            WithTempFile(path =>
            {
                File.WriteAllText(path, "Opacity=80");
                var settings = new AppSettings(path)
                {
                    LanguageMode = LanguageMode.English
                };

                settings.Load();

                AssertEx.Equal(LanguageMode.Chinese, settings.LanguageMode);
            });
        }

        private static void RejectsNumericLanguageValues()
        {
            WithTempFile(path =>
            {
                File.WriteAllText(path, "Language=1");
                var settings = new AppSettings(path);

                settings.Load();

                AssertEx.Equal(LanguageMode.Chinese, settings.LanguageMode);
            });
        }

        private static void UsesChatGptApplicationDataDirectory()
        {
            var settings = new AppSettings();
            var field = typeof(AppSettings).GetField("_filePath", BindingFlags.Instance | BindingFlags.NonPublic);
            var filePath = (string)field.GetValue(settings);
            AssertEx.Equal("ChatGPTUsageFloating", Path.GetFileName(Path.GetDirectoryName(filePath)));
        }

        private static void IgnoresLegacyApplicationData()
        {
            var root = Path.Combine(Path.GetTempPath(), "ChatGPTSettingsMigrationTests-" + Guid.NewGuid().ToString("N"));
            var currentPath = Path.Combine(root, "ChatGPTUsageFloating", "settings.ini");
            var legacyPath = Path.Combine(root, "Cod" + "exUsageFloating", "settings.ini");
            Directory.CreateDirectory(Path.GetDirectoryName(legacyPath));
            File.WriteAllText(legacyPath, "Opacity=73\nTheme=Dark\nDisplayMode=Taskbar");
            try
            {
                var settings = new AppSettings(currentPath);
                settings.Load();

                AssertEx.Equal(95, settings.OpacityPercent);
                AssertEx.Equal(ThemeMode.Auto, settings.ThemeMode);
                AssertEx.Equal(UsageDisplayMode.Floating, settings.UsageDisplayMode);
                AssertEx.False(File.Exists(currentPath), "Development builds must not create settings from legacy data.");
                AssertEx.True(File.Exists(legacyPath), "Development builds must not modify legacy data.");
            }
            finally
            {
                try { Directory.Delete(root, true); }
                catch { }
            }
        }

        private static void WithTempFile(Action<string> body)
        {
            var directory = Path.Combine(Path.GetTempPath(), "ChatGPTSettingsTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, "settings.ini");
            try
            {
                body(path);
            }
            finally
            {
                try { Directory.Delete(directory, true); }
                catch { }
            }
        }
    }
}
