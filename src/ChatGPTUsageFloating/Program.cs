using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using ChatGPTUsageFloating.Data;
using ChatGPTUsageFloating.Platform;
using ChatGPTUsageFloating.UI;

namespace ChatGPTUsageFloating
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            bool ownsMutex;
            using (var mutex = new Mutex(true, @"Local\ChatGPTUsageFloating.Singleton", out ownsMutex))
            {
                if (!ownsMutex)
                    return;

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                var authenticationHome = Environment.GetEnvironmentVariable("CODEX_HOME");
                if (string.IsNullOrWhiteSpace(authenticationHome))
                {
                    authenticationHome = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                        ".codex");
                }

                var settings = new AppSettings();
                settings.Load();
                using (var accountSource = new AccountUsageSource(
                    new AuthCredentialsReader(Path.Combine(authenticationHome, "auth.json"))))
                using (var monitor = new UsageMonitor(accountSource))
                using (var form = new FloatingForm(monitor, settings))
                {
                    Application.Run(form);
                }

                GC.KeepAlive(mutex);
            }
        }
    }
}
