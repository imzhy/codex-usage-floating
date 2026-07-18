using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ChatGPTUsageFloating.UI
{
    internal delegate IntPtr LowLevelMouseHookCallback(
        int code,
        IntPtr message,
        IntPtr data);

    internal interface IMouseHookBackend
    {
        int LastError { get; }

        IntPtr SetHook(LowLevelMouseHookCallback callback);

        bool Unhook(IntPtr hook);

        IntPtr CallNext(IntPtr hook, int code, IntPtr message, IntPtr data);
    }

    internal sealed class NativeMouseHookBackend : IMouseHookBackend
    {
        private const int LowLevelMouseHook = 14;

        public int LastError
        {
            get { return Marshal.GetLastWin32Error(); }
        }

        public IntPtr SetHook(LowLevelMouseHookCallback callback)
        {
            return SetWindowsHookEx(
                LowLevelMouseHook,
                callback,
                GetModuleHandle(null),
                0);
        }

        public bool Unhook(IntPtr hook)
        {
            return UnhookWindowsHookEx(hook);
        }

        public IntPtr CallNext(
            IntPtr hook,
            int code,
            IntPtr message,
            IntPtr data)
        {
            return CallNextHookEx(hook, code, message, data);
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(
            int hookId,
            LowLevelMouseHookCallback callback,
            IntPtr module,
            uint threadId);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnhookWindowsHookEx(IntPtr hook);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(
            IntPtr hook,
            int code,
            IntPtr message,
            IntPtr data);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string moduleName);
    }

    internal sealed class OutsideClickMenuCloser : IDisposable
    {
        private const int LeftButtonDown = 0x0201;
        private const int RightButtonDown = 0x0204;
        private const int MiddleButtonDown = 0x0207;
        private const int ExtraButtonDown = 0x020B;

        private static readonly object FailedTeardownSync = new object();
        private static readonly HashSet<OutsideClickMenuCloser> FailedTeardownRoots =
            new HashSet<OutsideClickMenuCloser>();

        private readonly ContextMenuStrip _menu;
        private readonly IMouseHookBackend _backend;
        private readonly LowLevelMouseHookCallback _callback;
        private IntPtr _hook;
        private bool _closePending;
        private bool _disposed;

        public OutsideClickMenuCloser(ContextMenuStrip menu)
            : this(menu, new NativeMouseHookBackend())
        {
        }

        internal OutsideClickMenuCloser(
            ContextMenuStrip menu,
            IMouseHookBackend backend)
        {
            if (menu == null)
                throw new ArgumentNullException("menu");
            if (backend == null)
                throw new ArgumentNullException("backend");
            _menu = menu;
            _backend = backend;
            _callback = OnMouseHook;
            _menu.Opened += OnMenuOpened;
            _menu.Closed += OnMenuClosed;
        }

        internal bool IsListening
        {
            get { return _hook != IntPtr.Zero; }
        }

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;
            _menu.Opened -= OnMenuOpened;
            _menu.Closed -= OnMenuClosed;
            Stop();
        }

        private void OnMenuOpened(object sender, EventArgs e)
        {
            Start();
        }

        private void OnMenuClosed(object sender, ToolStripDropDownClosedEventArgs e)
        {
            _closePending = false;
            Stop();
        }

        internal void Start()
        {
            if (_disposed || IsListening)
                return;
            _hook = _backend.SetHook(_callback);
            if (_hook == IntPtr.Zero)
            {
                Debug.WriteLine(string.Format(
                    "SetWindowsHookEx(WH_MOUSE_LL) failed: {0}",
                    _backend.LastError));
            }
        }

        internal void Stop()
        {
            if (!IsListening)
            {
                UnrootAfterSuccessfulTeardown(this);
                return;
            }

            var registeredHook = _hook;
            if (_backend.Unhook(registeredHook))
            {
                _hook = IntPtr.Zero;
                UnrootAfterSuccessfulTeardown(this);
                return;
            }

            Debug.WriteLine(string.Format(
                "UnhookWindowsHookEx failed for {0}: {1}",
                registeredHook,
                _backend.LastError));
            RootAfterFailedTeardown(this);
        }

        private IntPtr OnMouseHook(
            int code,
            IntPtr message,
            IntPtr data)
        {
            if (!_disposed &&
                code >= 0 &&
                IsButtonDown(message.ToInt32()) &&
                _menu.Visible)
            {
                var mouse = (LowLevelMouseData)Marshal.PtrToStructure(
                    data,
                    typeof(LowLevelMouseData));
                var point = new Point(mouse.Point.X, mouse.Point.Y);
                var bounds = new List<Rectangle>();
                CollectVisibleBounds(_menu, bounds);
                if (MenuOutsideClickPolicy.ShouldClose(point, bounds))
                    QueueClose();
            }
            return _backend.CallNext(_hook, code, message, data);
        }

        private void QueueClose()
        {
            if (_closePending || _disposed)
                return;
            _closePending = true;
            try
            {
                _menu.BeginInvoke((Action)(() =>
                {
                    _closePending = false;
                    if (!_disposed && _menu.Visible)
                        _menu.Close(ToolStripDropDownCloseReason.AppClicked);
                }));
            }
            catch (InvalidOperationException)
            {
                _closePending = false;
            }
        }

        private static void CollectVisibleBounds(
            ToolStripDropDown dropDown,
            ICollection<Rectangle> bounds)
        {
            if (dropDown == null || !dropDown.Visible)
                return;
            bounds.Add(dropDown.RectangleToScreen(dropDown.ClientRectangle));
            foreach (ToolStripItem item in dropDown.Items)
            {
                var nested = item as ToolStripDropDownItem;
                if (nested != null && nested.DropDown.Visible)
                    CollectVisibleBounds(nested.DropDown, bounds);
            }
        }

        private static bool IsButtonDown(int message)
        {
            return message == LeftButtonDown ||
                   message == RightButtonDown ||
                   message == MiddleButtonDown ||
                   message == ExtraButtonDown;
        }

        private static void RootAfterFailedTeardown(OutsideClickMenuCloser closer)
        {
            lock (FailedTeardownSync)
                FailedTeardownRoots.Add(closer);
        }

        private static void UnrootAfterSuccessfulTeardown(OutsideClickMenuCloser closer)
        {
            lock (FailedTeardownSync)
                FailedTeardownRoots.Remove(closer);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativePoint
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct LowLevelMouseData
        {
            public NativePoint Point;
            public uint MouseData;
            public uint Flags;
            public uint Time;
            public UIntPtr ExtraInfo;
        }
    }
}
