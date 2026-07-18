using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ChatGPTUsageFloating.Data;
using ChatGPTUsageFloating.Domain;

namespace ChatGPTUsageFloating.Tests
{
    internal static class UsageMonitorTests
    {
        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase("usage monitor refresh interval is ten seconds", RefreshIntervalIsTenSeconds));
            tests.Add(new TestCase("usage read result enforces success and failure invariants", EnforcesResultInvariants));
            tests.Add(new TestCase("usage monitor publishes account usage", PublishesAccountUsage));
            tests.Add(new TestCase("usage monitor publishes failures without local fallback", PublishesFailure));
            tests.Add(new TestCase("usage monitor clears stale account data on failure", ClearsStaleAccountData));
            tests.Add(new TestCase("usage monitor cancels an in-flight refresh when disposed", CancelsInFlightRefresh));
        }

        private static void RefreshIntervalIsTenSeconds()
        {
            AssertEx.Equal(10000, UsageMonitor.RefreshIntervalMilliseconds);
        }

        private static void EnforcesResultInvariants()
        {
            var threwForMissingSnapshot = false;
            try { UsageReadResult.Success(null); }
            catch (ArgumentNullException) { threwForMissingSnapshot = true; }

            var threwForSuccessFailure = false;
            try { UsageReadResult.Failure(UsageReadStatus.Success); }
            catch (ArgumentException) { threwForSuccessFailure = true; }

            AssertEx.True(threwForMissingSnapshot);
            AssertEx.True(threwForSuccessFailure);
            AssertEx.Equal(UsageReadStatus.Waiting, UsageReadResult.Waiting.Status);
            AssertEx.Null(UsageReadResult.Waiting.Snapshot);
        }

        private static void PublishesAccountUsage()
        {
            var snapshot = Snapshot(2, DateTimeOffset.UtcNow);
            var account = new FakeUsageSource(UsageReadResult.Success(snapshot));

            using (var monitor = new UsageMonitor(account))
            {
                monitor.RefreshAsync().GetAwaiter().GetResult();
                AssertEx.Equal(UsageReadStatus.Success, monitor.CurrentState.Status);
                AssertEx.Equal(snapshot, monitor.CurrentState.Snapshot);
                AssertEx.Equal(snapshot, monitor.Current);
                AssertEx.Equal(1, account.CallCount);
            }
        }

        private static void PublishesFailure()
        {
            var account = new FakeUsageSource(UsageReadResult.Failure(UsageReadStatus.NetworkError));

            using (var monitor = new UsageMonitor(account))
            {
                monitor.RefreshAsync().GetAwaiter().GetResult();
                AssertEx.Equal(UsageReadStatus.NetworkError, monitor.CurrentState.Status);
                AssertEx.Null(monitor.CurrentState.Snapshot);
                AssertEx.Null(monitor.Current);
                AssertEx.Equal(1, account.CallCount);
            }
        }

        private static void ClearsStaleAccountData()
        {
            var online = Snapshot(2, DateTimeOffset.UtcNow);
            var account = new SequenceUsageSource(
                UsageReadResult.Success(online),
                UsageReadResult.Failure(UsageReadStatus.Unavailable));

            using (var monitor = new UsageMonitor(account))
            {
                monitor.RefreshAsync().GetAwaiter().GetResult();
                AssertEx.Equal(online, monitor.Current);

                monitor.RefreshAsync().GetAwaiter().GetResult();
                AssertEx.Equal(UsageReadStatus.Unavailable, monitor.CurrentState.Status);
                AssertEx.Null(monitor.Current);
            }
        }

        private static void CancelsInFlightRefresh()
        {
            var account = new BlockingUsageSource();
            var monitor = new UsageMonitor(account);
            try
            {
                var refresh = monitor.RefreshAsync();
                AssertEx.True(account.Started.Wait(TimeSpan.FromSeconds(2)), "Account source did not start.");

                monitor.Dispose();

                refresh.GetAwaiter().GetResult();
                AssertEx.True(account.CancellationObserved.Wait(TimeSpan.FromSeconds(2)), "Cancellation was not propagated.");
            }
            finally
            {
                monitor.Dispose();
                account.Dispose();
            }
        }

        private static UsageSnapshot Snapshot(double used, DateTimeOffset observedAt)
        {
            return new UsageSnapshot(
                observedAt,
                null,
                new LimitWindow(used, 10080, observedAt.AddDays(1)),
                "ChatGPT",
                "pro");
        }

        private sealed class FakeUsageSource : IUsageSource
        {
            private readonly UsageReadResult _result;

            public FakeUsageSource(UsageReadResult result)
            {
                _result = result;
            }

            public int CallCount { get; private set; }

            public Task<UsageReadResult> ReadLatestAsync(CancellationToken cancellationToken)
            {
                CallCount++;
                return Task.FromResult(_result);
            }
        }

        private sealed class SequenceUsageSource : IUsageSource
        {
            private readonly Queue<UsageReadResult> _results;

            public SequenceUsageSource(params UsageReadResult[] results)
            {
                _results = new Queue<UsageReadResult>(results);
            }

            public Task<UsageReadResult> ReadLatestAsync(CancellationToken cancellationToken)
            {
                return Task.FromResult(
                    _results.Count == 0
                        ? UsageReadResult.Failure(UsageReadStatus.Unavailable)
                        : _results.Dequeue());
            }
        }

        private sealed class BlockingUsageSource : IUsageSource, IDisposable
        {
            private readonly TaskCompletionSource<UsageReadResult> _completion =
                new TaskCompletionSource<UsageReadResult>();

            public BlockingUsageSource()
            {
                Started = new ManualResetEventSlim(false);
                CancellationObserved = new ManualResetEventSlim(false);
            }

            public ManualResetEventSlim Started { get; private set; }

            public ManualResetEventSlim CancellationObserved { get; private set; }

            public Task<UsageReadResult> ReadLatestAsync(CancellationToken cancellationToken)
            {
                Started.Set();
                cancellationToken.Register(delegate
                {
                    CancellationObserved.Set();
                    _completion.TrySetCanceled();
                });
                return _completion.Task;
            }

            public void Dispose()
            {
                Started.Dispose();
                CancellationObserved.Dispose();
            }
        }
    }
}
