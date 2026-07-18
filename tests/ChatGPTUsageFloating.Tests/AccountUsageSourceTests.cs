using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using ChatGPTUsageFloating.Data;

namespace ChatGPTUsageFloating.Tests
{
    internal static class AccountUsageSourceTests
    {
        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase("account source reports missing login", ReportsMissingLogin));
            tests.Add(new TestCase("account source reports unauthorized login", ReportsUnauthorizedLogin));
            tests.Add(new TestCase("account source reports network failure", ReportsNetworkFailure));
            tests.Add(new TestCase("account source reports invalid usage response", ReportsInvalidResponse));
        }

        private static void ReportsMissingLogin()
        {
            var reader = new AuthCredentialsReader(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "auth.json"));
            using (var source = new AccountUsageSource(reader, new HttpClient(new StaticHandler(HttpStatusCode.OK, "{}"))))
            {
                var result = source.ReadLatestAsync(CancellationToken.None).GetAwaiter().GetResult();
                AssertEx.Equal(UsageReadStatus.NotSignedIn, result.Status);
                AssertEx.Null(result.Snapshot);
            }
        }

        private static void ReportsUnauthorizedLogin()
        {
            WithCredentials(path =>
            {
                using (var source = new AccountUsageSource(
                    new AuthCredentialsReader(path),
                    new HttpClient(new StaticHandler(HttpStatusCode.Unauthorized, "{}"))))
                {
                    var result = source.ReadLatestAsync(CancellationToken.None).GetAwaiter().GetResult();
                    AssertEx.Equal(UsageReadStatus.NotSignedIn, result.Status);
                }
            });
        }

        private static void ReportsNetworkFailure()
        {
            WithCredentials(path =>
            {
                using (var source = new AccountUsageSource(
                    new AuthCredentialsReader(path),
                    new HttpClient(new ThrowingHandler())))
                {
                    var result = source.ReadLatestAsync(CancellationToken.None).GetAwaiter().GetResult();
                    AssertEx.Equal(UsageReadStatus.NetworkError, result.Status);
                }
            });
        }

        private static void ReportsInvalidResponse()
        {
            WithCredentials(path =>
            {
                using (var source = new AccountUsageSource(
                    new AuthCredentialsReader(path),
                    new HttpClient(new StaticHandler(HttpStatusCode.OK, "{\"rate_limit\":{}}"))))
                {
                    var result = source.ReadLatestAsync(CancellationToken.None).GetAwaiter().GetResult();
                    AssertEx.Equal(UsageReadStatus.Unavailable, result.Status);
                }
            });
        }

        private static void WithCredentials(Action<string> body)
        {
            var directory = Path.Combine(Path.GetTempPath(), "ChatGPTUsageSourceTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                var path = Path.Combine(directory, "auth.json");
                File.WriteAllText(path, "{\"tokens\":{\"access_token\":\"token\",\"account_id\":\"account\"}}");
                body(path);
            }
            finally
            {
                try { Directory.Delete(directory, true); }
                catch { }
            }
        }

        private sealed class StaticHandler : HttpMessageHandler
        {
            private readonly HttpStatusCode _statusCode;
            private readonly string _content;

            public StaticHandler(HttpStatusCode statusCode, string content)
            {
                _statusCode = statusCode;
                _content = content;
            }

            protected override Task<HttpResponseMessage> SendAsync(
                HttpRequestMessage request,
                CancellationToken cancellationToken)
            {
                return Task.FromResult(new HttpResponseMessage(_statusCode)
                {
                    Content = new StringContent(_content)
                });
            }
        }

        private sealed class ThrowingHandler : HttpMessageHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(
                HttpRequestMessage request,
                CancellationToken cancellationToken)
            {
                return Task.FromException<HttpResponseMessage>(new HttpRequestException("offline"));
            }
        }
    }
}
