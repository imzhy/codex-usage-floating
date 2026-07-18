using System;
using System.IO;
using System.Reflection;
using System.Security;
using Microsoft.Win32;

namespace ChatGPTUsageFloating.Platform
{
    public static class StartupRegistration
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "ChatGPTUsageFloating";

        public static string BuildCommandLine(string executablePath)
        {
            return "\"" + (executablePath ?? string.Empty).Replace("\"", string.Empty) + "\"";
        }

        public static bool IsEnabled()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    var value = key == null ? null : key.GetValue(ValueName) as string;
                    return string.Equals(value, BuildCommandLine(GetExecutablePath()), StringComparison.OrdinalIgnoreCase);
                }
            }
            catch (SecurityException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
            catch (IOException)
            {
                return false;
            }
        }

        public static bool SetEnabled(bool enabled)
        {
            try
            {
                using (var key = Registry.CurrentUser.CreateSubKey(RunKeyPath))
                {
                    if (key == null)
                        return false;

                    if (enabled)
                        key.SetValue(ValueName, BuildCommandLine(GetExecutablePath()), RegistryValueKind.String);
                    else
                        key.DeleteValue(ValueName, false);
                }
                return true;
            }
            catch (SecurityException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
            catch (IOException)
            {
                return false;
            }
        }

        private static string GetExecutablePath()
        {
            var entry = Assembly.GetEntryAssembly();
            return entry == null ? string.Empty : entry.Location;
        }
    }
}
