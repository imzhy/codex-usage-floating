using System;
using System.Threading;
using System.Threading.Tasks;
using ChatGPTUsageFloating.Domain;

namespace ChatGPTUsageFloating.Data
{
    public sealed class UsageStateEventArgs : EventArgs
    {
        public UsageStateEventArgs(UsageReadResult state)
        {
            if (state == null)
                throw new ArgumentNullException("state");
            State = state;
        }

        public UsageReadResult State { get; private set; }
    }

    public sealed class UsageMonitor : IDisposable
    {
        public const int RefreshIntervalMilliseconds = 10000;

        private readonly IUsageSource _accountSource;
        private readonly object _gate = new object();
        private readonly CancellationTokenSource _cancellation = new CancellationTokenSource();
        private readonly ManualResetEventSlim _refreshIdle = new ManualResetEventSlim(true);
        private Timer _pollTimer;
        private UsageReadResult _currentState = UsageReadResult.Waiting;
        private bool _started;
        private bool _disposed;
        private int _refreshing;

        public UsageMonitor(IUsageSource accountSource)
        {
            if (accountSource == null)
                throw new ArgumentNullException("accountSource");
            _accountSource = accountSource;
        }

        public event EventHandler<UsageStateEventArgs> StateChanged;

        public UsageReadResult CurrentState
        {
            get
            {
                lock (_gate)
                    return _currentState;
            }
        }

        public UsageSnapshot Current
        {
            get
            {
                lock (_gate)
                    return _currentState.Snapshot;
            }
        }

        public void Start()
        {
            lock (_gate)
            {
                ThrowIfDisposed();
                if (_started)
                    return;

                _started = true;
                _pollTimer = new Timer(
                    delegate { Refresh(); },
                    null,
                    0,
                    RefreshIntervalMilliseconds);
            }
        }

        public void Refresh()
        {
            var ignored = RefreshAsync();
        }

        public async Task RefreshAsync()
        {
            if (Interlocked.CompareExchange(ref _refreshing, 1, 0) != 0)
                return;

            var tracksInFlight = false;
            CancellationToken cancellationToken = default(CancellationToken);
            try
            {
                lock (_gate)
                {
                    if (_disposed)
                        return;

                    _refreshIdle.Reset();
                    tracksInFlight = true;
                    cancellationToken = _cancellation.Token;
                }

                UsageReadResult state;
                try
                {
                    state = await _accountSource
                        .ReadLatestAsync(cancellationToken)
                        .ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (Exception)
                {
                    state = UsageReadResult.Failure(UsageReadStatus.Unavailable);
                }

                if (cancellationToken.IsCancellationRequested)
                    return;

                Publish(state ?? UsageReadResult.Failure(UsageReadStatus.Unavailable));
            }
            finally
            {
                if (tracksInFlight)
                    _refreshIdle.Set();
                Interlocked.Exchange(ref _refreshing, 0);
            }
        }

        private void Publish(UsageReadResult state)
        {
            EventHandler<UsageStateEventArgs> handler;
            lock (_gate)
            {
                if (_disposed)
                    return;

                if (state.Status == UsageReadStatus.Success &&
                    _currentState.Status == UsageReadStatus.Success &&
                    state.Snapshot.ObservedAt <= _currentState.Snapshot.ObservedAt)
                {
                    return;
                }

                _currentState = state;
                handler = StateChanged;
            }

            if (handler != null)
                handler(this, new UsageStateEventArgs(state));
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
                throw new ObjectDisposedException(GetType().FullName);
        }

        public void Dispose()
        {
            lock (_gate)
            {
                if (_disposed)
                    return;

                _disposed = true;
                StateChanged = null;
                if (_pollTimer != null)
                {
                    _pollTimer.Dispose();
                    _pollTimer = null;
                }
            }

            _cancellation.Cancel();
            if (_refreshIdle.Wait(TimeSpan.FromSeconds(2)))
            {
                _cancellation.Dispose();
                _refreshIdle.Dispose();
            }
        }
    }
}
