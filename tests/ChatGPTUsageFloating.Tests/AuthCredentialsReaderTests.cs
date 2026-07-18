using System;
using System.Collections.Generic;
using System.IO;
using ChatGPTUsageFloating.Data;

namespace ChatGPTUsageFloating.Tests
{
    internal static class AuthCredentialsReaderTests
    {
        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase("auth reader extracts only access token and account id", ExtractsCredentials));
            tests.Add(new TestCase("auth reader rejects missing or malformed credentials", RejectsInvalidCredentials));
        }

        private static void ExtractsCredentials()
        {
            WithTempFile(path =>
            {
                File.WriteAllText(path, "{\"auth_mode\":\"chatgpt\",\"tokens\":{\"access_token\":\"secret-access\",\"account_id\":\"account-123\",\"refresh_token\":\"must-not-be-used\"}}");

                var credentials = new AuthCredentialsReader(path).Read();

                AssertEx.NotNull(credentials);
                AssertEx.Equal("secret-access", credentials.AccessToken);
                AssertEx.Equal("account-123", credentials.AccountId);
            });
        }

        private static void RejectsInvalidCredentials()
        {
            WithTempFile(path =>
            {
                var reader = new AuthCredentialsReader(path);
                AssertEx.Null(reader.Read());

                File.WriteAllText(path, "{broken");
                AssertEx.Null(reader.Read());

                File.WriteAllText(path, "{\"tokens\":{\"access_token\":\"token-only\"}}");
                AssertEx.Null(reader.Read());
            });
        }

        private static void WithTempFile(Action<string> body)
        {
            var directory = Path.Combine(Path.GetTempPath(), "ChatGPTAuthTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                body(Path.Combine(directory, "auth.json"));
            }
            finally
            {
                try { Directory.Delete(directory, true); }
                catch { }
            }
        }
    }
}
