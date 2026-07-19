using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace ChatGPTUsageFloating.UI
{
    internal delegate void TaskbarWinEventCallback(
        IntPtr hook,
        uint eventType,
        IntPtr window,
        int objectId,
        int childId,
        uint eventThread,
        uint eventTime);

    internal interface ITaskbarEventHookBackend
    {
        int LastError { get; }

        IntPtr SetHook(uint eventType, TaskbarWinEventCallback callback);

        bool Unhook(IntPtr hook);
    }

    internal sealed class NativeTaskbarEventHookBackend : ITaskbarEventHookBackend
    {
        private const uint WinEventSkipOwnProcess = 0x0002;

        public int LastError
        {
            get { return Marshal.GetLastWin32Error(); }
        }

        public IntPtr SetHook(uint eventType, TaskbarWinEventCallback callback)
        {
            return SetWinEventHook(
                eventType,
                eventType,
                IntPtr.Zero,
                callback,
                0,
                0,
                WinEventSkipOwnProcess);
        }

        public bool Unhook(IntPtr hook)
        {
            return UnhookWinEvent(hook);
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWinEventHook(
            uint eventMinimum,
            uint eventMaximum,
            IntPtr eventHookModule,
            TaskbarWinEventCallback callback,
            uint processId,
            uint threadId,
            uint flags);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnhookWinEvent(IntPtr hook);
    }

    internal sealed class TaskbarOverlayWatcher : IDisposable
    {
        private static readonly object FailedTeardownSync = new object();
        private static readonly HashSet<TaskbarOverlayWatcher> FailedTeardownRoots =
            new HashSet<TaskbarOverlayWatcher>();

        private readonly Action _refreshRequested;
        private readonly ITaskbarEventHookBackend _backend;
        private readonly Func<IntPtr, bool> _eventTargetsTaskbar;
        private readonly TaskbarWinEventCallback _callback;
        private IntPtr _foregroundHook;
        private IntPtr _showHook;
        private IntPtr _reorderHook;
        private IntPtr _locationChangeHook;
        private bool _disposed;

        public TaskbarOverlayWatcher(Action refreshRequested)
            : this(
                refreshRequested,
                new NativeTaskbarEventHookBackend(),
                WindowsTaskbarLocator.IsTaskbarWindow)
        {
        }

        internal TaskbarOverlayWatcher(
            Action refreshRequested,
            ITaskbarEventHookBackend backend,
            Func<IntPtr, bool> eventTargetsTaskbar)
        {
            if (refreshRequested == null)
                throw new ArgumentNullException("refreshRequested");
            if (backend == null)
                throw new ArgumentNullException("backend");
            if (eventTargetsTaskbar == null)
                throw new ArgumentNullException("eventTargetsTaskbar");
            _refreshRequested = refreshRequested;
            _backend = backend;
            _eventTargetsTaskbar = eventTargetsTaskbar;
            _callback = OnWinEvent;
        }

        public bool IsRunning
        {
            get
            {
                return _foregroundHook != IntPtr.Zero &&
                       _showHook != IntPtr.Zero &&
                       _reorderHook != IntPtr.Zero &&
                       _locationChangeHook != IntPtr.Zero;
            }
        }

        internal bool HasAnyHook
        {
            get
            {
                return _foregroundHook != IntPtr.Zero ||
                       _showHook != IntPtr.Zero ||
                       _reorderHook != IntPtr.Zero ||
                       _locationChangeHook != IntPtr.Zero;
            }
        }

        public void Start()
        {
            if (_disposed || HasAnyHook)
                return;

            _foregroundHook = TryHook(TaskbarOverlayPolicy.EventSystemForeground);
            if (_foregroundHook == IntPtr.Zero)
                return;
            _showHook = TryHook(TaskbarOverlayPolicy.EventObjectShow);
            if (_showHook == IntPtr.Zero)
            {
                Stop();
                return;
            }
            _reorderHook = TryHook(TaskbarOverlayPolicy.EventObjectReorder);
            if (_reorderHook == IntPtr.Zero)
            {
                Stop();
                return;
            }
            _locationChangeHook = TryHook(
                TaskbarOverlayPolicy.EventObjectLocationChange);
            if (_locationChangeHook == IntPtr.Zero)
                Stop();
        }

        public void Stop()
        {
            TryUnhook(ref _foregroundHook);
            TryUnhook(ref _showHook);
            TryUnhook(ref _reorderHook);
            TryUnhook(ref _locationChangeHook);
            if (HasAnyHook)
                RootAfterFailedTeardown(this);
            else
                UnrootAfterSuccessfulTeardown(this);
        }

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;
            Stop();
        }

        private IntPtr TryHook(uint eventType)
        {
            var hook = _backend.SetHook(eventType, _callback);
            if (hook == IntPtr.Zero)
            {
                Debug.WriteLine(string.Format(
                    "SetWinEventHook failed for 0x{0:X}: {1}",
                    eventType,
                    _backend.LastError));
            }
            return hook;
        }

        private void TryUnhook(ref IntPtr hook)
        {
            if (hook == IntPtr.Zero)
                return;
            var registeredHook = hook;
            if (_backend.Unhook(registeredHook))
            {
                hook = IntPtr.Zero;
                return;
            }

            Debug.WriteLine(string.Format(
                "UnhookWinEvent failed for {0}: {1}",
                registeredHook,
                _backend.LastError));
        }

        private void OnWinEvent(
            IntPtr hook,
            uint eventType,
            IntPtr window,
            int objectId,
            int childId,
            uint eventThread,
            uint eventTime)
        {
            if (_disposed)
                return;
            if (TaskbarOverlayPolicy.ShouldRefresh(
                IsRunning,
                eventType,
                objectId,
                childId,
                eventType == TaskbarOverlayPolicy.EventObjectLocationChange &&
                _eventTargetsTaskbar(window)))
            {
                _refreshRequested();
            }
        }

        private static void RootAfterFailedTeardown(TaskbarOverlayWatcher watcher)
        {
            lock (FailedTeardownSync)
                FailedTeardownRoots.Add(watcher);
        }

        private static void UnrootAfterSuccessfulTeardown(TaskbarOverlayWatcher watcher)
        {
            lock (FailedTeardownSync)
                FailedTeardownRoots.Remove(watcher);
        }
    }
}
