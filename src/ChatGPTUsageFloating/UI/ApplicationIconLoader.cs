using System;
using System.Drawing;
using System.IO;
using System.Security;

namespace ChatGPTUsageFloating.UI
{
    public static class ApplicationIconLoader
    {
        public static Icon Load(string executablePath, Icon fallback)
        {
            if (string.IsNullOrWhiteSpace(executablePath) || !File.Exists(executablePath))
                return fallback;

            try
            {
                return Icon.ExtractAssociatedIcon(executablePath) ?? fallback;
            }
            catch (ArgumentException)
            {
                return fallback;
            }
            catch (IOException)
            {
                return fallback;
            }
            catch (UnauthorizedAccessException)
            {
                return fallback;
            }
            catch (SecurityException)
            {
                return fallback;
            }
        }
    }
}
