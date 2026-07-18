using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace ChatGPTUsageFloating.Data
{
    public sealed class AuthCredentials
    {
        public AuthCredentials(string accessToken, string accountId)
        {
            AccessToken = accessToken;
            AccountId = accountId;
        }

        public string AccessToken { get; private set; }

        public string AccountId { get; private set; }
    }

    public sealed class AuthCredentialsReader
    {
        private readonly string _authFilePath;

        public AuthCredentialsReader(string authFilePath)
        {
            _authFilePath = authFilePath;
        }

        public AuthCredentials Read()
        {
            if (string.IsNullOrWhiteSpace(_authFilePath) || !File.Exists(_authFilePath))
                return null;

            try
            {
                string json;
                using (var stream = new FileStream(
                    _authFilePath,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.ReadWrite | FileShare.Delete))
                using (var reader = new StreamReader(stream, new UTF8Encoding(false, false), true))
                {
                    json = reader.ReadToEnd();
                }

                var serializer = new JavaScriptSerializer();
                var root = serializer.DeserializeObject(json) as IDictionary<string, object>;
                var tokens = GetDictionary(root, "tokens");
                var accessToken = GetString(tokens, "access_token", "accessToken");
                var accountId = GetString(tokens, "account_id", "accountId");
                if (string.IsNullOrWhiteSpace(accessToken) || string.IsNullOrWhiteSpace(accountId))
                    return null;

                return new AuthCredentials(accessToken.Trim(), accountId.Trim());
            }
            catch (IOException)
            {
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                return null;
            }
            catch (ArgumentException)
            {
                return null;
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }

        private static IDictionary<string, object> GetDictionary(
            IDictionary<string, object> data,
            params string[] names)
        {
            object value;
            return TryGet(data, out value, names) ? value as IDictionary<string, object> : null;
        }

        private static string GetString(IDictionary<string, object> data, params string[] names)
        {
            object value;
            return TryGet(data, out value, names) && value != null
                ? Convert.ToString(value, CultureInfo.InvariantCulture)
                : null;
        }

        private static bool TryGet(
            IDictionary<string, object> data,
            out object value,
            params string[] names)
        {
            value = null;
            if (data == null)
                return false;

            foreach (var name in names)
            {
                if (data.TryGetValue(name, out value))
                    return true;
            }

            return false;
        }
    }
}
