using Microsoft.Win32;

namespace ChatGPTUsageFloating.Platform
{
    public static class WindowsThemeProvider
    {
        private const string PersonalizeKeyPath =
            @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

        public static bool UsesLightTheme()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(PersonalizeKeyPath))
                {
                    if (key == null)
                        return true;

                    var value = key.GetValue("AppsUseLightTheme", 1);
                    return value is int ? (int)value != 0 : true;
                }
            }
            catch
            {
                return true;
            }
        }
    }
}
