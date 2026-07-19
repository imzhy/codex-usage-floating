using System;
using System.Collections.Generic;
using System.Windows.Forms;
using ChatGPTUsageFloating.UI;

namespace ChatGPTUsageFloating.Tests
{
    internal static class NativeHookLifecycleTests
    {
        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase("taskbar hooks register atomically and retry", TaskbarHooksRegisterAtomicallyAndRetry));
            tests.Add(new TestCase("taskbar hooks retain failed unhook for retry", TaskbarHooksRetainFailedUnhookForRetry));
            tests.Add(new TestCase("taskbar location changes request an immediate refresh", TaskbarLocationChangeRequestsRefresh));
            tests.Add(new TestCase("taskbar callback is inert after disposal", TaskbarCallbackIsInertAfterDisposal));
            tests.Add(new TestCase("menu mouse hook supports idempotent reopen", MenuMouseHookSupportsIdempotentReopen));
            tests.Add(new TestCase("menu mouse hook retains failed unhook for retry", MenuMouseHookRetainsFailedUnhookForRetry));
        }

        private static void TaskbarHooksRegisterAtomicallyAndRetry()
        {
            var backend = new FakeTaskbarHookBackend();
            backend.SetResults.Enqueue(new IntPtr(11));
            backend.SetResults.Enqueue(new IntPtr(12));
            backend.SetResults.Enqueue(new IntPtr(13));
            backend.SetResults.Enqueue(IntPtr.Zero);
            var watcher = new TaskbarOverlayWatcher(
                delegate { },
                backend,
                delegate { return true; });

            watcher.Start();

            AssertEx.False(watcher.IsRunning);
            AssertEx.False(watcher.HasAnyHook);
            AssertEx.Equal(3, backend.Unhooked.Count);
            backend.SetResults.Enqueue(new IntPtr(21));
            backend.SetResults.Enqueue(new IntPtr(22));
            backend.SetResults.Enqueue(new IntPtr(23));
            backend.SetResults.Enqueue(new IntPtr(24));
            watcher.Start();
            AssertEx.True(watcher.IsRunning);
            AssertEx.Equal(
                TaskbarOverlayPolicy.EventObjectLocationChange,
                backend.EventTypes[backend.EventTypes.Count - 1]);
            watcher.Dispose();
        }

        private static void TaskbarHooksRetainFailedUnhookForRetry()
        {
            var backend = FakeTaskbarHookBackend.Succeeding();
            var watcher = new TaskbarOverlayWatcher(
                delegate { },
                backend,
                delegate { return true; });
            watcher.Start();
            backend.UnhookResults.Enqueue(false);
            backend.UnhookResults.Enqueue(true);
            backend.UnhookResults.Enqueue(true);

            watcher.Stop();

            AssertEx.False(watcher.IsRunning);
            AssertEx.True(watcher.HasAnyHook);
            backend.UnhookResults.Enqueue(true);
            watcher.Stop();
            AssertEx.False(watcher.HasAnyHook);
            watcher.Dispose();
        }

        private static void TaskbarLocationChangeRequestsRefresh()
        {
            var refreshCount = 0;
            var taskbarTarget = false;
            var backend = FakeTaskbarHookBackend.Succeeding();
            var watcher = new TaskbarOverlayWatcher(
                delegate { refreshCount++; },
                backend,
                delegate { return taskbarTarget; });
            watcher.Start();

            backend.Raise(
                TaskbarOverlayPolicy.EventObjectLocationChange,
                new IntPtr(55),
                TaskbarOverlayPolicy.ObjectIdWindow,
                TaskbarOverlayPolicy.ChildIdSelf);
            AssertEx.Equal(0, refreshCount);

            taskbarTarget = true;
            backend.Raise(
                TaskbarOverlayPolicy.EventObjectLocationChange,
                new IntPtr(55),
                TaskbarOverlayPolicy.ObjectIdWindow,
                TaskbarOverlayPolicy.ChildIdSelf);
            AssertEx.Equal(1, refreshCount);
            watcher.Dispose();
        }

        private static void TaskbarCallbackIsInertAfterDisposal()
        {
            var callbackCount = 0;
            var backend = FakeTaskbarHookBackend.Succeeding();
            var watcher = new TaskbarOverlayWatcher(
                delegate { callbackCount++; },
                backend,
                delegate { return true; });
            watcher.Start();
            backend.UnhookResults.Enqueue(false);
            backend.UnhookResults.Enqueue(true);
            backend.UnhookResults.Enqueue(true);
            watcher.Dispose();

            backend.Raise(
                TaskbarOverlayPolicy.EventSystemForeground,
                IntPtr.Zero,
                0,
                0);

            AssertEx.Equal(0, callbackCount);
            backend.UnhookResults.Enqueue(true);
            watcher.Stop();
        }

        private static void MenuMouseHookSupportsIdempotentReopen()
        {
            using (var menu = new ContextMenuStrip())
            {
                var backend = new FakeMouseHookBackend();
                backend.SetResults.Enqueue(new IntPtr(31));
                backend.SetResults.Enqueue(new IntPtr(32));
                using (var closer = new OutsideClickMenuCloser(menu, backend))
                {
                    closer.Start();
                    closer.Start();
                    AssertEx.Equal(1, backend.SetCalls);
                    closer.Stop();
                    closer.Stop();
                    AssertEx.Equal(1, backend.UnhookCalls);
                    closer.Start();
                    AssertEx.True(closer.IsListening);
                    AssertEx.Equal(2, backend.SetCalls);
                }
            }
        }

        private static void MenuMouseHookRetainsFailedUnhookForRetry()
        {
            using (var menu = new ContextMenuStrip())
            {
                var backend = new FakeMouseHookBackend();
                backend.SetResults.Enqueue(new IntPtr(41));
                backend.UnhookResults.Enqueue(false);
                backend.UnhookResults.Enqueue(true);
                using (var closer = new OutsideClickMenuCloser(menu, backend))
                {
                    closer.Start();
                    closer.Stop();
                    AssertEx.True(closer.IsListening);
                    closer.Stop();
                    AssertEx.False(closer.IsListening);
                }
            }
        }

        private sealed class FakeTaskbarHookBackend : ITaskbarEventHookBackend
        {
            public readonly Queue<IntPtr> SetResults = new Queue<IntPtr>();
            public readonly Queue<bool> UnhookResults = new Queue<bool>();
            public readonly List<IntPtr> Unhooked = new List<IntPtr>();
            public readonly List<uint> EventTypes = new List<uint>();
            private TaskbarWinEventCallback _callback;

            public int LastError { get { return 5; } }

            public static FakeTaskbarHookBackend Succeeding()
            {
                var backend = new FakeTaskbarHookBackend();
                backend.SetResults.Enqueue(new IntPtr(1));
                backend.SetResults.Enqueue(new IntPtr(2));
                backend.SetResults.Enqueue(new IntPtr(3));
                backend.SetResults.Enqueue(new IntPtr(4));
                return backend;
            }

            public IntPtr SetHook(uint eventType, TaskbarWinEventCallback callback)
            {
                EventTypes.Add(eventType);
                _callback = callback;
                return SetResults.Count == 0 ? IntPtr.Zero : SetResults.Dequeue();
            }

            public bool Unhook(IntPtr hook)
            {
                Unhooked.Add(hook);
                return UnhookResults.Count == 0 || UnhookResults.Dequeue();
            }

            public void Raise(uint eventType, IntPtr window, int objectId, int childId)
            {
                _callback(IntPtr.Zero, eventType, window, objectId, childId, 0, 0);
            }
        }

        private sealed class FakeMouseHookBackend : IMouseHookBackend
        {
            public readonly Queue<IntPtr> SetResults = new Queue<IntPtr>();
            public readonly Queue<bool> UnhookResults = new Queue<bool>();
            public int SetCalls;
            public int UnhookCalls;

            public int LastError { get { return 5; } }

            public IntPtr SetHook(LowLevelMouseHookCallback callback)
            {
                SetCalls++;
                return SetResults.Count == 0 ? IntPtr.Zero : SetResults.Dequeue();
            }

            public bool Unhook(IntPtr hook)
            {
                UnhookCalls++;
                return UnhookResults.Count == 0 || UnhookResults.Dequeue();
            }

            public IntPtr CallNext(IntPtr hook, int code, IntPtr message, IntPtr data)
            {
                return IntPtr.Zero;
            }
        }
    }
}
