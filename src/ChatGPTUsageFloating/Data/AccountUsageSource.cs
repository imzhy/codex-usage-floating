using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using ChatGPTUsageFloating.Domain;

namespace ChatGPTUsageFloating.Data
{
    public sealed class AccountUsageSource : IUsageSource, IDisposable
    {
        private static readonly Uri UsageEndpoint = new Uri("https://chatgpt.com/backend-api/wham/usage");

        private readonly AuthCredentialsReader _credentialsReader;
        private readonly HttpClient _client;
        private bool _disposed;

        public AccountUsageSource(AuthCredentialsReader credentialsReader)
            : this(credentialsReader, new HttpClient())
        {
        }

        internal AccountUsageSource(AuthCredentialsReader credentialsReader, HttpClient client)
        {
            if (credentialsReader == null)
                throw new ArgumentNullException("credentialsReader");
            if (client == null)
                throw new ArgumentNullException("client");

            _credentialsReader = credentialsReader;
            _client = client;
            _client.Timeout = TimeSpan.FromSeconds(10);
        }

        public async Task<UsageReadResult> ReadLatestAsync(CancellationToken cancellationToken)
        {
            if (_disposed)
                return UsageReadResult.Failure(UsageReadStatus.Unavailable);
            cancellationToken.ThrowIfCancellationRequested();

            var credentials = _credentialsReader.Read();
            if (credentials == null)
                return UsageReadResult.Failure(UsageReadStatus.NotSignedIn);

            try
            {
                using (var request = new HttpRequestMessage(HttpMethod.Get, UsageEndpoint))
                {
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", credentials.AccessToken);
                    request.Headers.TryAddWithoutValidation("ChatGPT-Account-Id", credentials.AccountId);
                    request.Headers.TryAddWithoutValidation("User-Agent", "ChatGPTUsageFloating/2.0");

                    using (var response = await _client
                        .SendAsync(request, cancellationToken)
                        .ConfigureAwait(false))
                    {
                        if (response.StatusCode == HttpStatusCode.Unauthorized ||
                            response.StatusCode == HttpStatusCode.Forbidden)
                        {
                            return UsageReadResult.Failure(UsageReadStatus.NotSignedIn);
                        }
                        if (response.StatusCode == HttpStatusCode.RequestTimeout)
                            return UsageReadResult.Failure(UsageReadStatus.NetworkError);
                        if (!response.IsSuccessStatusCode)
                            return UsageReadResult.Failure(UsageReadStatus.Unavailable);

                        var json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                        UsageSnapshot snapshot;
                        return AccountUsageParser.TryParse(json, DateTimeOffset.UtcNow, out snapshot)
                            ? UsageReadResult.Success(snapshot)
                            : UsageReadResult.Failure(UsageReadStatus.Unavailable);
                    }
                }
            }
            catch (HttpRequestException)
            {
                return UsageReadResult.Failure(UsageReadStatus.NetworkError);
            }
            catch (TaskCanceledException)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return UsageReadResult.Failure(UsageReadStatus.NetworkError);
            }
            catch (ObjectDisposedException)
            {
                return UsageReadResult.Failure(UsageReadStatus.Unavailable);
            }
            catch (InvalidOperationException)
            {
                return UsageReadResult.Failure(UsageReadStatus.Unavailable);
            }
            catch (FormatException)
            {
                return UsageReadResult.Failure(UsageReadStatus.Unavailable);
            }
            catch (IOException)
            {
                return UsageReadResult.Failure(UsageReadStatus.NetworkError);
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            _client.Dispose();
        }
    }
}
