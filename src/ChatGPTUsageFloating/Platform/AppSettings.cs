using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace ChatGPTUsageFloating.Platform
{
    public sealed class AppSettings
    {
        private const int MinimumOpacityPercent = 45;
        private const int MaximumOpacityPercent = 100;
        private const int DefaultOpacityPercent = 95;

        private readonly string _filePath;
        private int _opacityPercent = DefaultOpacityPercent;

        public AppSettings(string filePath = null)
        {
            _filePath = string.IsNullOrWhiteSpace(filePath)
                ? Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "ChatGPTUsageFloating",
                    "settings.ini")
                : filePath;
        }

        public int? WindowX { get; set; }

        public int? WindowY { get; set; }

        public int OpacityPercent
        {
            get { return _opacityPercent; }
            set { _opacityPercent = Math.Max(MinimumOpacityPercent, Math.Min(MaximumOpacityPercent, value)); }
        }

        public DockEdge DockEdge { get; set; }

        public PlanDisplayMode PlanDisplayMode { get; set; }

        public ThemeMode ThemeMode { get; set; }

        public LanguageMode LanguageMode { get; set; }

        public UsageDisplayMode UsageDisplayMode { get; set; }

        public void Load()
        {
            WindowX = null;
            WindowY = null;
            _opacityPercent = DefaultOpacityPercent;
            DockEdge = ChatGPTUsageFloating.Platform.DockEdge.None;
            PlanDisplayMode = ChatGPTUsageFloating.Platform.PlanDisplayMode.Auto;
            ThemeMode = ChatGPTUsageFloating.Platform.ThemeMode.Auto;
            LanguageMode = ChatGPTUsageFloating.Platform.LanguageMode.Chinese;
            UsageDisplayMode = ChatGPTUsageFloating.Platform.UsageDisplayMode.Floating;

            try
            {
                if (!File.Exists(_filePath))
                    return;

                foreach (var rawLine in File.ReadAllLines(_filePath, Encoding.UTF8))
                {
                    var parts = rawLine.Split(new[] { '=' }, 2);
                    if (parts.Length != 2)
                        continue;

                    var key = parts[0].Trim();
                    var valueText = parts[1].Trim();
                    int number;
                    if (string.Equals(key, "X", StringComparison.OrdinalIgnoreCase) &&
                        int.TryParse(valueText, NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
                    {
                        WindowX = number;
                    }
                    else if (string.Equals(key, "Y", StringComparison.OrdinalIgnoreCase) &&
                             int.TryParse(valueText, NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
                    {
                        WindowY = number;
                    }
                    else if (string.Equals(key, "Opacity", StringComparison.OrdinalIgnoreCase) &&
                             int.TryParse(valueText, NumberStyles.Integer, CultureInfo.InvariantCulture, out number) &&
                             number >= MinimumOpacityPercent &&
                             number <= MaximumOpacityPercent)
                    {
                        _opacityPercent = number;
                    }
                    else if (string.Equals(key, "DockEdge", StringComparison.OrdinalIgnoreCase))
                    {
                        DockEdge parsed;
                        if (Enum.TryParse(valueText, true, out parsed) && Enum.IsDefined(typeof(DockEdge), parsed))
                            DockEdge = parsed;
                    }
                    else if (string.Equals(key, "PlanDisplay", StringComparison.OrdinalIgnoreCase))
                    {
                        PlanDisplayMode parsed;
                        if (Enum.TryParse(valueText, true, out parsed) && Enum.IsDefined(typeof(PlanDisplayMode), parsed))
                            PlanDisplayMode = parsed;
                    }
                    else if (string.Equals(key, "Theme", StringComparison.OrdinalIgnoreCase))
                    {
                        ThemeMode parsed;
                        if (Enum.TryParse(valueText, true, out parsed) && Enum.IsDefined(typeof(ThemeMode), parsed))
                            ThemeMode = parsed;
                    }
                    else if (string.Equals(key, "Language", StringComparison.OrdinalIgnoreCase))
                    {
                        if (string.Equals(
                            valueText,
                            ChatGPTUsageFloating.Platform.LanguageMode.Chinese.ToString(),
                            StringComparison.OrdinalIgnoreCase))
                            LanguageMode = ChatGPTUsageFloating.Platform.LanguageMode.Chinese;
                        else if (string.Equals(
                            valueText,
                            ChatGPTUsageFloating.Platform.LanguageMode.English.ToString(),
                            StringComparison.OrdinalIgnoreCase))
                            LanguageMode = ChatGPTUsageFloating.Platform.LanguageMode.English;
                    }
                    else if (string.Equals(key, "DisplayMode", StringComparison.OrdinalIgnoreCase))
                    {
                        UsageDisplayMode parsed;
                        if (Enum.TryParse(valueText, true, out parsed) &&
                            Enum.IsDefined(typeof(UsageDisplayMode), parsed))
                        {
                            UsageDisplayMode = parsed;
                        }
                    }
                }

            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        public void Save()
        {
            var directory = Path.GetDirectoryName(_filePath);
            var temporary = _filePath + ".tmp";

            try
            {
                if (!string.IsNullOrWhiteSpace(directory))
                    Directory.CreateDirectory(directory);

                var builder = new StringBuilder();
                if (WindowX.HasValue)
                    builder.AppendLine("X=" + WindowX.Value.ToString(CultureInfo.InvariantCulture));
                if (WindowY.HasValue)
                    builder.AppendLine("Y=" + WindowY.Value.ToString(CultureInfo.InvariantCulture));
                builder.AppendLine("Opacity=" + OpacityPercent.ToString(CultureInfo.InvariantCulture));
                builder.AppendLine("DockEdge=" + DockEdge);
                builder.AppendLine("PlanDisplay=" + PlanDisplayMode);
                builder.AppendLine("Theme=" + ThemeMode);
                builder.AppendLine("Language=" + LanguageMode);
                builder.AppendLine("DisplayMode=" + UsageDisplayMode);

                File.WriteAllText(temporary, builder.ToString(), new UTF8Encoding(false));
                if (File.Exists(_filePath))
                    File.Replace(temporary, _filePath, null);
                else
                    File.Move(temporary, _filePath);
            }
            catch (IOException)
            {
                TryDelete(temporary);
            }
            catch (UnauthorizedAccessException)
            {
                TryDelete(temporary);
            }
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch
            {
            }
        }

    }
}
