using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using ChatGPTUsageFloating.Data;
using ChatGPTUsageFloating.Domain;
using ChatGPTUsageFloating.Platform;
using ChatGPTUsageFloating.UI;

namespace ChatGPTUsageFloating.Tests
{
    internal static class LocalizationTests
    {
        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase(
                "English catalog translates primary interface text",
                TranslatesPrimaryInterfaceText));
            tests.Add(new TestCase(
                "English formatter translates states and reset countdowns",
                TranslatesUsageDisplay));
            tests.Add(new TestCase(
                "English tray menu translates all actions",
                TranslatesTrayMenu));
            tests.Add(new TestCase(
                "settings language selection applies English immediately",
                AppliesLanguageSelectionImmediately));
            tests.Add(new TestCase(
                "localized compact statuses fit vertical widgets",
                CompactStatusesFitVerticalWidgets));
        }

        private static void TranslatesPrimaryInterfaceText()
        {
            var text = UiText.For(LanguageMode.English);

            AssertEx.Equal("ChatGPT Usage Settings", text.SettingsWindowTitle);
            AssertEx.Equal("Floating Widget Settings", text.SettingsHeading);
            AssertEx.Equal("Language", text.LanguageLabel);
            AssertEx.Equal("∞", text.UnlimitedValue);
            AssertEx.Equal("∞", UiText.For(LanguageMode.Chinese).UnlimitedValue);
            AssertEx.Equal("Exit", text.ExitMenu);
            AssertEx.Equal(
                "ChatGPT reports Pro only; choose 5x or 20x.",
                text.SettingsNote);
            AssertEx.Equal(
                "ChatGPT 仅返回 Pro；请选择 5x/20x。",
                UiText.For(LanguageMode.Chinese).SettingsNote);
        }

        private static void TranslatesUsageDisplay()
        {
            var now = new DateTimeOffset(2026, 7, 18, 10, 0, 0, TimeSpan.Zero);
            var waiting = UsageDisplayFormatter.Create(
                UsageReadResult.Waiting,
                now,
                LanguageMode.English);
            AssertEx.Equal("Waiting", waiting.FiveHour.ValueText);
            AssertEx.Equal("Connecting…", waiting.FiveHour.DetailText);
            AssertEx.Equal("…", waiting.FiveHour.CompactValueText);

            var unavailable = UsageDisplayFormatter.Create(
                UsageReadResult.Failure(UsageReadStatus.Unavailable),
                now,
                LanguageMode.English);
            AssertEx.Equal("Usage unavailable", unavailable.FiveHour.DetailText);

            var snapshot = new UsageSnapshot(
                now,
                new LimitWindow(25, 300, now.AddHours(2).AddMinutes(5)),
                null,
                "ChatGPT");
            var display = UsageDisplayFormatter.Create(snapshot, now, LanguageMode.English);
            AssertEx.Equal("75%", display.FiveHour.ValueText);
            AssertEx.Equal("Resets in 2h 5m", display.FiveHour.DetailText);
            AssertEx.Equal("No data", display.Weekly.ValueText);
            AssertEx.Equal("Awaiting 7D limit", display.Weekly.DetailText);
        }

        private static void TranslatesTrayMenu()
        {
            TrayMenuItems items;
            using (var menu = TrayMenuFactory.Create(
                delegate { },
                delegate { },
                delegate { },
                delegate { },
                delegate { },
                LanguageMode.English,
                out items))
            {
                AssertEx.Equal("Settings…", menu.Items[0].Text);
                AssertEx.Equal("Display position", menu.Items[1].Text);
                AssertEx.Equal("Hide usage display", menu.Items[2].Text);
                AssertEx.Equal("Exit", menu.Items[4].Text);

                TrayMenuFactory.UpdateState(
                    items,
                    UsageDisplayMode.Taskbar,
                    false,
                    LanguageMode.English);
                AssertEx.Equal("Floating window", items.FloatingModeItem.Text);
                AssertEx.Equal("✓ Taskbar", items.TaskbarModeItem.Text);
                AssertEx.Equal("Show usage display", items.VisibilityItem.Text);
            }
        }

        private static void AppliesLanguageSelectionImmediately()
        {
            var directory = Path.Combine(
                Path.GetTempPath(),
                "ChatGPTLocalizationTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                var settings = new AppSettings(Path.Combine(directory, "settings.ini"))
                {
                    LanguageMode = LanguageMode.Chinese
                };
                using (var form = new SettingsForm(settings))
                {
                    var settingsChanged = 0;
                    var languageChanged = 0;
                    form.SettingsChanged += delegate { settingsChanged++; };
                    form.LanguageChanged += delegate { languageChanged++; };
                    var field = typeof(SettingsForm).GetField(
                        "_languageComboBox",
                        BindingFlags.Instance | BindingFlags.NonPublic);
                    AssertEx.NotNull(field);
                    var comboBox = (ComboBox)field.GetValue(form);
                    AssertEx.Equal(2, comboBox.Items.Count);

                    comboBox.SelectedIndex = 1;

                    AssertEx.Equal(LanguageMode.English, settings.LanguageMode);
                    AssertEx.Equal("ChatGPT Usage Settings", form.Text);
                    AssertEx.Equal("English", comboBox.SelectedItem.ToString());
                    AssertEx.Equal(0, settingsChanged);
                    AssertEx.Equal(1, languageChanged);
                }
            }
            finally
            {
                try { Directory.Delete(directory, true); }
                catch { }
            }
        }

        private static void CompactStatusesFitVerticalWidgets()
        {
            var now = new DateTimeOffset(2026, 7, 18, 10, 0, 0, TimeSpan.Zero);
            var unlimited = UsageDisplayFormatter.Create(
                new UsageSnapshot(
                    now,
                    null,
                    new LimitWindow(14, 10080, now.AddDays(2)),
                    "ChatGPT"),
                now,
                LanguageMode.English).FiveHour;
            var network = UsageDisplayFormatter.Create(
                UsageReadResult.Failure(UsageReadStatus.NetworkError),
                now,
                LanguageMode.English).FiveHour;
            var signIn = UsageDisplayFormatter.Create(
                UsageReadResult.Failure(UsageReadStatus.NotSignedIn),
                now,
                LanguageMode.English).FiveHour;
            var unavailable = UsageDisplayFormatter.Create(
                UsageReadResult.Failure(UsageReadStatus.Unavailable),
                now,
                LanguageMode.English).FiveHour;

            AssertVerticalCompactFits(unlimited);
            AssertVerticalCompactFits(network);
            AssertVerticalCompactFits(signIn);
            AssertVerticalCompactFits(unavailable);
            AssertEx.Equal("∞", unlimited.ValueText);
            AssertEx.Equal("∞", unlimited.CompactValueText);
            AssertEx.Equal("∞", unlimited.VerticalCompactValueText);
        }

        private static void AssertVerticalCompactFits(WindowDisplay display)
        {
            using (var font = new Font(
                "Segoe UI Semibold",
                FloatingVisualStyle.CapsuleFontPixels,
                FontStyle.Bold,
                GraphicsUnit.Pixel))
            using (var bitmap = new Bitmap(1, 1))
            using (var graphics = Graphics.FromImage(bitmap))
            using (var format = (StringFormat)StringFormat.GenericTypographic.Clone())
            {
                format.FormatFlags |= StringFormatFlags.NoWrap;
                var label = graphics.MeasureString("5H", font, PointF.Empty, format);
                var value = graphics.MeasureString(
                    display.VerticalCompactValueText,
                    font,
                    PointF.Empty,
                    format);
                var layout = CompactWidgetLayout.CalculateVertical(
                    label,
                    value,
                    label,
                    value,
                    FloatingVisualStyle.VerticalCapsuleSize.Width,
                    FloatingVisualStyle.VerticalCapsuleSize.Height,
                    CompactWidgetLayout.CapsuleHorizontalPadding);

                AssertEx.True(
                    value.Width <= layout.FirstValueBounds.Width + 0.01f,
                    string.Format(
                        "Vertical compact text '{0}' is {1:0.##}px wide but only {2:0.##}px is available.",
                        display.VerticalCompactValueText,
                        value.Width,
                        layout.FirstValueBounds.Width));
            }
        }
    }
}
