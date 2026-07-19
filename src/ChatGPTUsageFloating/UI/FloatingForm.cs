using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using ChatGPTUsageFloating.Data;
using ChatGPTUsageFloating.Domain;
using ChatGPTUsageFloating.Platform;
using Microsoft.Win32;

namespace ChatGPTUsageFloating.UI
{
    public sealed class FloatingForm : Form
    {
        private const int PointerDockThresholdLogical = 20;
        private const int WindowDockThresholdLogical = 18;
        private const int ClickThresholdLogical = 4;
        private const int WmNcLButtonDown = 0x00A1;
        private const int WmMouseActivate = 0x0021;
        private const int MaNoActivate = 3;
        private const int HtCaption = 0x0002;
        private const int WmDpiChanged = 0x02E0;
        private const int WsExLayered = 0x00080000;
        private const int TaskbarGapLogical = 4;
        private const uint SwpNoSize = 0x0001;
        private const uint SwpNoMove = 0x0002;
        private const uint SwpNoActivate = 0x0010;
        private static readonly IntPtr HwndTopMost = new IntPtr(-1);
        private static readonly int WmTaskbarCreated = RegisterWindowMessage("TaskbarCreated");

        private readonly UsageMonitor _monitor;
        private readonly AppSettings _settings;
        private readonly Timer _clockTimer;
        private readonly Timer _taskbarGuardTimer;
        private readonly NotifyIcon _notifyIcon;
        private readonly Icon _applicationIcon;
        private readonly ContextMenuStrip _menu;
        private readonly OutsideClickMenuCloser _outsideClickMenuCloser;
        private readonly TaskbarOverlayWatcher _taskbarOverlayWatcher;
        private readonly TrayMenuItems _menuItems;
        private readonly Font _titleFont;
        private readonly Font _badgeFont;
        private readonly Font _labelFont;
        private readonly Font _valueFont;
        private readonly Font _statusFont;
        private readonly Font _detailFont;
        private readonly Font _capsuleFont;

        private ThemePalette _palette;
        private UsageReadResult _usageState = UsageReadResult.Waiting;
        private SettingsForm _settingsForm;
        private UsageDisplayMode _displayMode;
        private DockEdge _dockEdge;
        private DockEdge _taskbarEdge = DockEdge.Bottom;
        private DockPresentation _dockPresentation = DockPresentation.Capsule;
        private DockDragGesture _dockDragGesture;
        private Rectangle _dockDragStartBounds;
        private Point _dockDragStartScreenPoint;
        private Point _dockDragStartClientPoint;
        private Point _floatingDragGrabOffset;
        private bool _dockDragStartedAsCapsule;
        private bool _dockDragging;
        private bool _manualFloatingDrag;
        private FloatingDragPhase _floatingDragPhase = FloatingDragPhase.Idle;
        private bool _monitorStarted;
        private bool _exiting;
        private bool _systemEventsSubscribed;
        private bool _taskbarRefreshPending;
        private int _appliedDpi;

        public FloatingForm(UsageMonitor monitor, AppSettings settings)
        {
            if (monitor == null)
                throw new ArgumentNullException("monitor");
            if (settings == null)
                throw new ArgumentNullException("settings");

            _monitor = monitor;
            _settings = settings;
            _displayMode = settings.UsageDisplayMode;
            _dockEdge = settings.DockEdge;
            _palette = ResolvePalette();

            AutoScaleMode = AutoScaleMode.None;
            BackColor = _palette.Background;
            ClientSize = FloatingVisualStyle.FullSize;
            DoubleBuffered = true;
            FormBorderStyle = FormBorderStyle.None;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Text = UiText.For(_settings.LanguageMode).UsageWindowTitle;
            TopMost = true;

            _titleFont = PixelFont("Segoe UI Semibold", FloatingVisualStyle.TitleFontPixels, FontStyle.Bold);
            _badgeFont = PixelFont("Segoe UI Semibold", FloatingVisualStyle.BadgeFontPixels, FontStyle.Bold);
            _labelFont = PixelFont("Segoe UI Semibold", FloatingVisualStyle.LabelFontPixels, FontStyle.Bold);
            _valueFont = PixelFont("Segoe UI Semibold", FloatingVisualStyle.ValueFontPixels, FontStyle.Bold);
            _statusFont = PixelFont(
                "Microsoft YaHei UI",
                FloatingVisualStyle.StatusFontPixels,
                FloatingVisualStyle.StatusFontStyle);
            _detailFont = PixelFont("Microsoft YaHei UI", FloatingVisualStyle.DetailFontPixels, FontStyle.Regular);
            _capsuleFont = PixelFont("Segoe UI Semibold", FloatingVisualStyle.CapsuleFontPixels, FontStyle.Bold);

            TrayMenuItems menuItems;
            _menu = TrayMenuFactory.Create(
                ShowSettings,
                delegate { SwitchDisplayMode(UsageDisplayMode.Floating); },
                delegate { SwitchDisplayMode(UsageDisplayMode.Taskbar); },
                ToggleVisibility,
                ExitApplication,
                _settings.LanguageMode,
                out menuItems);
            _menuItems = menuItems;
            _outsideClickMenuCloser = new OutsideClickMenuCloser(_menu);
            _taskbarOverlayWatcher = new TaskbarOverlayWatcher(QueueTaskbarRefresh);
            UpdateMenuState();
            ContextMenuStrip = _menu;
            ApplyMenuTheme();

            var fallbackIcon = SystemIcons.Application;
            var notificationIcon = ApplicationIconLoader.Load(Application.ExecutablePath, fallbackIcon);
            if (!object.ReferenceEquals(notificationIcon, fallbackIcon))
                _applicationIcon = notificationIcon;

            _notifyIcon = new NotifyIcon
            {
                ContextMenuStrip = _menu,
                Icon = notificationIcon,
                Text = UiText.For(_settings.LanguageMode).UsageWindowTitle,
                Visible = true
            };
            _notifyIcon.DoubleClick += delegate { ShowUsageDisplay(); };

            _clockTimer = new Timer { Interval = UsageMonitor.RefreshIntervalMilliseconds };
            _clockTimer.Tick += delegate
            {
                if (_displayMode == UsageDisplayMode.Taskbar)
                    UpdateTaskbarOverlayWatcher();
                RenderLayeredSurface();
            };
            _taskbarGuardTimer = new Timer { Interval = 50 };
            _taskbarGuardTimer.Tick += delegate { RestoreTaskbarZOrderIfOccluded(); };

            _monitor.StateChanged += OnStateChanged;
            SubscribeSystemEvents();
            RestoreNormalPosition();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            UpdateMenuState();
            ApplyDpiLayout(GetCurrentWindowDpi());
            RestoreWindowMode();
            if (!_monitorStarted)
            {
                _monitorStarted = true;
                _monitor.Start();
                _usageState = _monitor.CurrentState;
                UpdateTrayText();
            }
            _clockTimer.Start();
            UpdateTaskbarOverlayWatcher();
            RenderLayeredSurface();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var parameters = base.CreateParams;
                parameters.ExStyle |= WsExLayered;
                return parameters;
            }
        }

        protected override bool ShowWithoutActivation
        {
            get
            {
                return UsageDisplayModePolicy.ShouldShowWithoutActivation(
                    _displayMode);
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyDpiLayout(GetCurrentWindowDpi());
            RestoreWindowMode();
            UpdateTaskbarOverlayWatcher();
            RenderLayeredSurface();
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            _taskbarGuardTimer.Stop();
            _taskbarOverlayWatcher.Stop();
            base.OnHandleDestroyed(e);
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == WmMouseActivate &&
                _displayMode == UsageDisplayMode.Taskbar)
            {
                message.Result = new IntPtr(MaNoActivate);
                return;
            }

            if (message.Msg == WmTaskbarCreated && _displayMode == UsageDisplayMode.Taskbar)
            {
                ApplyTaskbarBounds();
                UpdateTaskbarOverlayWatcher();
                RenderLayeredSurface();
                message.Result = IntPtr.Zero;
                return;
            }

            if (message.Msg == WmDpiChanged)
            {
                var packedDpi = message.WParam.ToInt64();
                var newDpi = (int)((packedDpi >> 16) & 0xffff);
                if (_displayMode == UsageDisplayMode.Taskbar)
                {
                    _appliedDpi = newDpi;
                    ApplyTaskbarBounds();
                    RenderLayeredSurface();
                    message.Result = IntPtr.Zero;
                    return;
                }

                var suggested = (NativeRectangle)Marshal.PtrToStructure(
                    message.LParam,
                    typeof(NativeRectangle));
                var suggestedBounds = new Rectangle(
                    suggested.Left,
                    suggested.Top,
                    suggested.Right - suggested.Left,
                    suggested.Bottom - suggested.Top);

                var previousDpi = _appliedDpi > 0 ? _appliedDpi : GetCurrentWindowDpi();
                if (_manualFloatingDrag)
                    _floatingDragGrabOffset = DpiLayout.ScalePoint(
                        _floatingDragGrabOffset,
                        previousDpi,
                        newDpi);
                _appliedDpi = newDpi;
                if (_dockEdge == DockEdge.None)
                {
                    var size = GetModeSize(newDpi);
                    SetBounds(suggested.Left, suggested.Top, size.Width, size.Height);
                }
                else
                {
                    ApplyDockedBounds(Screen.FromRectangle(suggestedBounds), newDpi);
                }

                RenderLayeredSurface();
                message.Result = IntPtr.Zero;
                return;
            }

            base.WndProc(ref message);
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (IsHandleCreated)
                RenderLayeredSurface();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left)
                return;

            if (_displayMode == UsageDisplayMode.Taskbar)
                return;

            if (_dockEdge != DockEdge.None)
            {
                BeginDockDrag(e.Location);
                return;
            }

            _floatingDragPhase = FloatingDragPhase.Native;
            try
            {
                ReleaseCapture();
                SendMessage(Handle, WmNcLButtonDown, HtCaption, 0);
                ApplyEdgeDockingAfterMove(
                    true,
                    FloatingDragCheckpoint.Release);
            }
            finally
            {
                if (_floatingDragPhase == FloatingDragPhase.Native)
                    _floatingDragPhase = FloatingDragPhase.Idle;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_manualFloatingDrag)
            {
                var pointer = Cursor.Position;
                Location = new Point(
                    pointer.X - _floatingDragGrabOffset.X,
                    pointer.Y - _floatingDragGrabOffset.Y);
                return;
            }

            if (!_dockDragging || _dockDragGesture == null)
                return;

            var screenPoint = Cursor.Position;
            var update = _dockDragGesture.Update(screenPoint, GestureTimestampMilliseconds());
            ApplyParallelDockDrag(update.AlongDistance);
            if (update.ShouldUnlock)
                UnlockDockDrag(screenPoint);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left)
                return;

            if (_displayMode == UsageDisplayMode.Taskbar)
                return;

            if (_manualFloatingDrag)
            {
                ApplyEdgeDockingAfterMove(
                    true,
                    FloatingDragCheckpoint.Release);
                _manualFloatingDrag = false;
                _floatingDragPhase = FloatingDragPhase.Idle;
                Capture = false;
                return;
            }

            if (_dockDragging)
            {
                var wasClick = IsDockClick(Cursor.Position);
                _dockDragging = false;
                _dockDragGesture = null;
                Capture = false;
                UpdateDockAnchorFromBounds();
                if (wasClick && _dockDragStartedAsCapsule)
                    ShowDockPreview();
                else
                    SaveWindowState();
                return;
            }

            if (_dockEdge == DockEdge.None)
                SaveWindowState();
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (_dockEdge != DockEdge.None && _dockPresentation == DockPresentation.Preview)
            {
                _dockDragging = false;
                _dockDragGesture = null;
                Capture = false;
                CollapseDockPreview();
            }
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (Capture || IsDisposed || Disposing)
                return;

            if (_manualFloatingDrag)
            {
                _manualFloatingDrag = false;
                SaveWindowState();
                _floatingDragPhase = FloatingDragPhase.Idle;
            }

            if (_dockDragging)
            {
                _dockDragging = false;
                _dockDragGesture = null;
                UpdateDockAnchorFromBounds();
                SaveWindowState();
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_exiting && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                HideUsageDisplay();
                return;
            }

            SaveWindowState();
            _taskbarGuardTimer.Stop();
            _taskbarOverlayWatcher.Stop();
            _notifyIcon.Visible = false;
            UnsubscribeSystemEvents();
            base.OnFormClosing(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            RenderLayeredSurface();
        }

        private void RenderLayeredSurface()
        {
            if (!IsHandleCreated || !Visible || IsDisposed || Disposing ||
                ClientSize.Width <= 0 || ClientSize.Height <= 0)
            {
                return;
            }

            var dpi = GetCurrentWindowDpi();
            var logicalCornerRadius =
                _displayMode == UsageDisplayMode.Taskbar
                    ? 10f
                    : _dockEdge == DockEdge.None || _dockPresentation == DockPresentation.Preview
                    ? 12f
                    : 19f;
            var background = _displayMode == UsageDisplayMode.Taskbar
                ? _palette.Panel
                : _palette.Background;
            using (var surface = LayeredWindowSurface.Render(
                ClientSize,
                dpi,
                logicalCornerRadius,
                background,
                _palette.WindowBorder,
                DrawLayeredContent))
            {
                LayeredWindowCompositor.TryUpdate(
                    Handle,
                    surface,
                    Location,
                    LayeredWindowSurface.OpacityToAlpha(_settings.OpacityPercent));
            }
        }

        private void DrawLayeredContent(Graphics graphics, float width, float height)
        {
            graphics.TextRenderingHint = FloatingVisualStyle.TextRenderingHint;
            var display = UsageDisplayFormatter.Create(
                _usageState,
                DateTimeOffset.Now,
                _settings.LanguageMode);
            if (_displayMode == UsageDisplayMode.Taskbar)
                DrawTaskbarWidget(graphics, width, height, display);
            else if (_dockEdge == DockEdge.None || _dockPresentation == DockPresentation.Preview)
                DrawFull(graphics, width, display);
            else
                DrawCapsule(graphics, width, height, display);
        }

        private void DrawFull(Graphics graphics, float width, UsageDisplayState display)
        {
            DrawHeader(graphics, width);
            DrawUsageTile(graphics, FloatingVisualStyle.LeftUsageTile, "5H", display.FiveHour);
            DrawUsageTile(graphics, FloatingVisualStyle.RightUsageTile, "7D", display.Weekly);
        }

        private void DrawHeader(Graphics graphics, float width)
        {
            var snapshot = _usageState.Snapshot;
            var online = _usageState.Status == UsageReadStatus.Success && snapshot != null;
            using (var dot = new SolidBrush(online ? _palette.Accent : _palette.TertiaryText))
                graphics.FillEllipse(dot, 9f, 11f, 6f, 6f);
            using (var text = new SolidBrush(_palette.PrimaryText))
                graphics.DrawString(FloatingVisualStyle.HeaderTitle, _titleFont, text, 20f, 5f);

            var badge = PlanBadgeFormatter.Format(
                snapshot == null ? null : snapshot.PlanType,
                _settings.PlanDisplayMode);
            var measured = graphics.MeasureString(badge, _badgeFont);
            var badgeWidth = Math.Max(42f, measured.Width + 12f);
            var rectangle = new RectangleF(width - badgeWidth - 7f, 5f, badgeWidth, 18f);
            using (var badgeBackground = new SolidBrush(_palette.BadgeBackground))
                FillRoundedRectangle(graphics, badgeBackground, rectangle, 8f);
            using (var badgeText = new SolidBrush(_palette.Accent))
            using (var centered = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            })
                graphics.DrawString(badge, _badgeFont, badgeText, rectangle, centered);
        }

        private void DrawUsageTile(
            Graphics graphics,
            RectangleF rectangle,
            string label,
            WindowDisplay display)
        {
            using (var panel = new SolidBrush(_palette.Panel))
                FillRoundedRectangle(graphics, panel, rectangle, 8f);

            using (var labelFormat = new StringFormat
            {
                Alignment = FloatingVisualStyle.UsageLabelAlignment,
                LineAlignment = StringAlignment.Center,
                FormatFlags = StringFormatFlags.NoWrap
            })
            using (var labelBrush = new SolidBrush(_palette.SecondaryText))
                graphics.DrawString(
                    label,
                    _labelFont,
                    labelBrush,
                    FloatingVisualStyle.GetUsageLabelBounds(rectangle),
                    labelFormat);

            var valueColor = display.RemainingPercent.HasValue
                ? GetUsageColor(display.RemainingPercent.Value)
                : _palette.SecondaryText;
            var valueFont = display.RemainingPercent.HasValue ? _valueFont : _statusFont;
            using (var valueBrush = new SolidBrush(valueColor))
            using (var valueFormat = new StringFormat
            {
                Alignment = FloatingVisualStyle.UsageValueAlignment,
                LineAlignment = StringAlignment.Center,
                FormatFlags = StringFormatFlags.NoWrap
            })
                graphics.DrawString(
                    display.ValueText,
                    valueFont,
                    valueBrush,
                    FloatingVisualStyle.GetUsageValueBounds(rectangle),
                    valueFormat);

            using (var detailBrush = new SolidBrush(_palette.TertiaryText))
            using (var ellipsis = new StringFormat
            {
                Alignment = FloatingVisualStyle.UsageDetailAlignment,
                LineAlignment = StringAlignment.Center,
                FormatFlags = StringFormatFlags.NoWrap,
                Trimming = StringTrimming.EllipsisCharacter
            })
                graphics.DrawString(
                    display.DetailText,
                    _detailFont,
                    detailBrush,
                    FloatingVisualStyle.GetUsageDetailBounds(rectangle),
                    ellipsis);

            var bar = FloatingVisualStyle.GetUsageProgressBounds(rectangle);
            using (var track = new SolidBrush(_palette.ProgressTrack))
                FillRoundedRectangle(graphics, track, bar, 2f);

            if (display.RemainingPercent.HasValue && display.RemainingPercent.Value > 0d)
            {
                var fill = new RectangleF(
                    bar.Left,
                    bar.Top,
                    (float)(bar.Width * display.RemainingPercent.Value / 100d),
                    bar.Height);
                using (var fillBrush = new SolidBrush(valueColor))
                    FillRoundedRectangle(graphics, fillBrush, fill, 2f);
            }
        }

        private void DrawCapsule(
            Graphics graphics,
            float width,
            float height,
            UsageDisplayState display)
        {
            if (CapsuleLayout.GetContentFlow(_dockEdge) == CapsuleContentFlow.Vertical)
                DrawVerticalCapsule(
                    graphics,
                    width,
                    height,
                    display,
                    CompactWidgetLayout.CapsuleHorizontalPadding);
            else
                DrawHorizontalCapsule(
                    graphics,
                    width,
                    height,
                    display,
                    CompactWidgetLayout.CapsuleHorizontalPadding);
        }

        private void DrawTaskbarWidget(
            Graphics graphics,
            float width,
            float height,
            UsageDisplayState display)
        {
            if (_taskbarEdge == DockEdge.Left || _taskbarEdge == DockEdge.Right)
                DrawVerticalCapsule(graphics, width, height, display);
            else
                DrawHorizontalCapsule(graphics, width, height, display);
        }

        private void DrawHorizontalCapsule(
            Graphics graphics,
            float width,
            float height,
            UsageDisplayState display,
            float horizontalOuterPadding = CompactWidgetLayout.HorizontalOuterPadding)
        {
            var layout = CreateCompactLayout(
                display,
                true,
                Math.Max(1, (int)Math.Floor(width)),
                Math.Max(1, (int)Math.Floor(height)),
                horizontalOuterPadding);
            DrawCapsuleMetric(
                graphics,
                layout.FirstLabelBounds,
                layout.FirstValueBounds,
                "5H",
                display.FiveHour);
            using (var divider = new Pen(_palette.Divider))
                graphics.DrawLine(divider, layout.DividerX, 7f, layout.DividerX, height - 7f);
            DrawCapsuleMetric(
                graphics,
                layout.SecondLabelBounds,
                layout.SecondValueBounds,
                "7D",
                display.Weekly);
        }

        private void DrawVerticalCapsule(
            Graphics graphics,
            float width,
            float height,
            UsageDisplayState display,
            float horizontalOuterPadding = CompactWidgetLayout.HorizontalOuterPadding)
        {
            var layout = CreateCompactLayout(
                display,
                false,
                Math.Max(1, (int)Math.Floor(width)),
                Math.Max(1, (int)Math.Floor(height)),
                horizontalOuterPadding);
            DrawVerticalCapsuleMetric(
                graphics,
                layout.FirstLabelBounds,
                layout.FirstValueBounds,
                "5H",
                display.FiveHour);
            DrawCapsuleDivider(graphics, width, layout.DividerY);
            DrawVerticalCapsuleMetric(
                graphics,
                layout.SecondLabelBounds,
                layout.SecondValueBounds,
                "7D",
                display.Weekly);
        }

        private void DrawVerticalCapsuleMetric(
            Graphics graphics,
            RectangleF labelBounds,
            RectangleF valueBounds,
            string label,
            WindowDisplay display)
        {
            var color = display.RemainingPercent.HasValue
                ? GetUsageColor(display.RemainingPercent.Value)
                : _palette.SecondaryText;
            using (var labelBrush = new SolidBrush(_palette.SecondaryText))
            using (var valueBrush = new SolidBrush(color))
            using (var centered = (StringFormat)StringFormat.GenericTypographic.Clone())
            {
                centered.Alignment = StringAlignment.Center;
                centered.LineAlignment = StringAlignment.Center;
                centered.FormatFlags |= StringFormatFlags.NoWrap;
                graphics.DrawString(
                    label,
                    _labelFont,
                    labelBrush,
                    labelBounds,
                    centered);
                graphics.DrawString(
                    display.VerticalCompactValueText,
                    _capsuleFont,
                    valueBrush,
                    valueBounds,
                    centered);
            }
        }

        private void DrawCapsuleDivider(Graphics graphics, float width, float y)
        {
            using (var divider = new Pen(_palette.Divider))
                graphics.DrawLine(divider, 10f, y, width - 10f, y);
        }

        private void DrawCapsuleMetric(
            Graphics graphics,
            RectangleF labelBounds,
            RectangleF valueBounds,
            string label,
            WindowDisplay display)
        {
            var color = display.RemainingPercent.HasValue
                ? GetUsageColor(display.RemainingPercent.Value)
                : _palette.SecondaryText;
            using (var labelBrush = new SolidBrush(_palette.SecondaryText))
            using (var valueBrush = new SolidBrush(color))
            using (var labelFormat = (StringFormat)StringFormat.GenericTypographic.Clone())
            using (var valueFormat = (StringFormat)StringFormat.GenericTypographic.Clone())
            {
                labelFormat.Alignment = StringAlignment.Far;
                labelFormat.LineAlignment = StringAlignment.Center;
                labelFormat.FormatFlags |= FloatingVisualStyle.HorizontalCapsuleFormatFlags;
                valueFormat.Alignment = StringAlignment.Near;
                valueFormat.LineAlignment = StringAlignment.Center;
                valueFormat.FormatFlags |= FloatingVisualStyle.HorizontalCapsuleFormatFlags;
                graphics.DrawString(
                    label,
                    _capsuleFont,
                    labelBrush,
                    labelBounds,
                    labelFormat);
                graphics.DrawString(
                    display.CompactValueText,
                    _capsuleFont,
                    valueBrush,
                    valueBounds,
                    valueFormat);
            }
        }

        private void OnStateChanged(object sender, UsageStateEventArgs e)
        {
            if (!UiDispatchGuard.CanQueue(IsDisposed, Disposing, IsHandleCreated))
                return;

            try
            {
                BeginInvoke((Action)(() =>
                {
                    if (!UiDispatchGuard.CanQueue(IsDisposed, Disposing, IsHandleCreated))
                        return;
                    ApplyUsageState(e.State);
                }));
            }
            catch (InvalidOperationException)
            {
            }
        }

        private void ApplyUsageState(UsageReadResult state)
        {
            _usageState = state ?? UsageReadResult.Failure(UsageReadStatus.Unavailable);
            UpdateTrayText();
            if (_displayMode == UsageDisplayMode.Taskbar)
                ApplyTaskbarBounds();
            else if (_dockEdge != DockEdge.None &&
                     _dockPresentation == DockPresentation.Capsule &&
                     !_dockDragging)
                ApplyDockedBounds(Screen.FromRectangle(Bounds), GetCurrentWindowDpi());
            RenderLayeredSurface();
        }

        private void UpdateTrayText()
        {
            var display = UsageDisplayFormatter.Create(
                _usageState,
                DateTimeOffset.Now,
                _settings.LanguageMode);
            var text = string.Format(
                CultureInfo.InvariantCulture,
                "ChatGPT · 5H {0} · 7D {1}",
                display.FiveHour.ValueText,
                display.Weekly.ValueText);
            _notifyIcon.Text = text.Length > 63 ? text.Substring(0, 63) : text;
        }

        private void ToggleVisibility()
        {
            if (Visible)
                HideUsageDisplay();
            else
                ShowUsageDisplay();
        }

        private void ShowUsageDisplay()
        {
            if (_displayMode == UsageDisplayMode.Taskbar)
                ApplyTaskbarBounds();
            Show();
            UpdateTaskbarOverlayWatcher();
            RenderLayeredSurface();
            TopMost = true;
            if (_displayMode == UsageDisplayMode.Floating)
                Activate();
            UpdateMenuState();
        }

        private void HideUsageDisplay()
        {
            if (_displayMode == UsageDisplayMode.Floating &&
                _dockPresentation == DockPresentation.Preview)
            {
                CollapseDockPreview();
            }
            SaveWindowState();
            _taskbarGuardTimer.Stop();
            _taskbarOverlayWatcher.Stop();
            Hide();
            UpdateMenuState();
        }

        private void SwitchDisplayMode(UsageDisplayMode displayMode)
        {
            if (_displayMode == displayMode)
            {
                UpdateMenuState();
                return;
            }

            if (_displayMode == UsageDisplayMode.Floating)
            {
                if (_dockPresentation == DockPresentation.Preview)
                    CollapseDockPreview();
                SaveWindowState();
            }

            CancelActiveDrag();
            var placementAvailable = displayMode != UsageDisplayMode.Taskbar ||
                                     ApplyTaskbarBounds();
            var resolvedMode = UsageDisplayModePolicy.ResolveRequestedMode(
                _displayMode,
                displayMode,
                placementAvailable);
            if (resolvedMode == _displayMode)
            {
                UpdateMenuState();
                RenderLayeredSurface();
                return;
            }

            _displayMode = resolvedMode;
            _settings.UsageDisplayMode = resolvedMode;
            BackColor = resolvedMode == UsageDisplayMode.Taskbar
                ? _palette.Panel
                : _palette.Background;

            if (resolvedMode == UsageDisplayMode.Floating)
            {
                RestoreNormalPosition();
                ApplyDpiLayout(GetCurrentWindowDpi());
                RestoreWindowMode();
            }
            else
            {
                ApplyTaskbarBounds();
            }

            UpdateMenuState();
            UpdateTaskbarOverlayWatcher();
            _settings.Save();
            RenderLayeredSurface();
        }

        private void UpdateMenuState()
        {
            TrayMenuFactory.UpdateState(
                _menuItems,
                _displayMode,
                Visible,
                _settings.LanguageMode);
        }

        private void CancelActiveDrag()
        {
            _manualFloatingDrag = false;
            _floatingDragGrabOffset = Point.Empty;
            _floatingDragPhase = FloatingDragPhase.Idle;
            _dockDragging = false;
            _dockDragGesture = null;
            Capture = false;
        }

        private void ShowSettings()
        {
            if (_settingsForm != null && !_settingsForm.IsDisposed)
            {
                _settingsForm.Show();
                _settingsForm.Activate();
                return;
            }

            _settingsForm = new SettingsForm(_settings);
            _settingsForm.SettingsChanged += OnSettingsChanged;
            _settingsForm.LanguageChanged += OnLanguageChanged;
            _settingsForm.FormClosed += delegate
            {
                if (_settingsForm != null)
                {
                    _settingsForm.SettingsChanged -= OnSettingsChanged;
                    _settingsForm.LanguageChanged -= OnLanguageChanged;
                    _settingsForm = null;
                }
            };
            _settingsForm.Show();
            _settingsForm.Activate();
        }

        private void OnSettingsChanged(object sender, EventArgs e)
        {
            ApplyTheme();
            UpdateTrayText();
        }

        private void OnLanguageChanged(object sender, EventArgs e)
        {
            ApplyLanguage();
        }

        private void ApplyLanguage()
        {
            Text = UiText.For(_settings.LanguageMode).UsageWindowTitle;
            UpdateMenuState();
            UpdateTrayText();
            if (_displayMode == UsageDisplayMode.Taskbar)
                ApplyTaskbarBounds();
            else if (_dockEdge != DockEdge.None &&
                     _dockPresentation == DockPresentation.Capsule &&
                     !_dockDragging)
                ApplyDockedBounds(Screen.FromRectangle(Bounds), GetCurrentWindowDpi());
            RenderLayeredSurface();
        }

        private void ApplyTheme()
        {
            _palette = ResolvePalette();
            BackColor = _displayMode == UsageDisplayMode.Taskbar
                ? _palette.Panel
                : _palette.Background;
            ApplyMenuTheme();
            RenderLayeredSurface();
        }

        private ThemePalette ResolvePalette()
        {
            var resolved = ThemeResolver.Resolve(
                _settings.ThemeMode,
                WindowsThemeProvider.UsesLightTheme());
            return ThemePalette.For(resolved);
        }

        private void ApplyMenuTheme()
        {
            TrayMenuFactory.ApplyTheme(_menu, _palette);
        }

        private void SubscribeSystemEvents()
        {
            if (_systemEventsSubscribed)
                return;

            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
            _systemEventsSubscribed = true;
        }

        private void UnsubscribeSystemEvents()
        {
            if (!_systemEventsSubscribed)
                return;

            SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            _systemEventsSubscribed = false;
        }

        private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            var refreshTheme = _settings.ThemeMode == ThemeMode.Auto;
            var refreshDock = e.Category == UserPreferenceCategory.Desktop ||
                              e.Category == UserPreferenceCategory.General ||
                              e.Category == UserPreferenceCategory.Window;
            QueueSystemRefresh(refreshTheme, refreshDock);
        }

        private void OnDisplaySettingsChanged(object sender, EventArgs e)
        {
            QueueSystemRefresh(false, true);
        }

        private void QueueSystemRefresh(bool refreshTheme, bool refreshDock)
        {
            if ((!refreshTheme && !refreshDock) ||
                !UiDispatchGuard.CanQueue(IsDisposed, Disposing, IsHandleCreated))
            {
                return;
            }

            try
            {
                BeginInvoke((Action)(() =>
                {
                    if (!UiDispatchGuard.CanQueue(IsDisposed, Disposing, IsHandleCreated))
                        return;

                    if (refreshDock)
                        ReattachDockedWindow();
                    if (refreshTheme && _settings.ThemeMode == ThemeMode.Auto)
                    {
                        ApplyTheme();
                        if (_settingsForm != null && !_settingsForm.IsDisposed)
                            _settingsForm.RefreshTheme();
                    }
                }));
            }
            catch (InvalidOperationException)
            {
            }
        }

        private void ReattachDockedWindow()
        {
            if (_displayMode == UsageDisplayMode.Taskbar)
            {
                ApplyTaskbarBounds();
                return;
            }

            if (_manualFloatingDrag)
            {
                _manualFloatingDrag = false;
                _floatingDragGrabOffset = Point.Empty;
                Capture = false;
                SaveWindowState();
                _floatingDragPhase = FloatingDragPhase.Idle;
            }

            if (_dockEdge == DockEdge.None)
                return;

            if (_dockDragging)
            {
                _dockDragging = false;
                _dockDragGesture = null;
            }
            Capture = false;

            UpdateDockAnchorFromBounds();
            _dockPresentation = DockPresentation.Capsule;
            var target = GetStoredNormalLocation();
            ApplyDockedBounds(Screen.FromPoint(target), GetCurrentWindowDpi());
            _settings.Save();
            RenderLayeredSurface();
        }

        private void ExitApplication()
        {
            _exiting = true;
            if (_settingsForm != null && !_settingsForm.IsDisposed)
                _settingsForm.Close();
            Close();
        }

        private bool ApplyEdgeDockingAfterMove(
            bool saveIfUndocked,
            FloatingDragCheckpoint checkpoint)
        {
            if (!FloatingDragPolicy.ShouldEvaluateDocking(
                _floatingDragPhase,
                checkpoint))
            {
                if (saveIfUndocked)
                    SaveWindowState();
                return false;
            }

            var pointer = Cursor.Position;
            var screen = Screen.FromPoint(pointer);
            var dpi = GetCurrentWindowDpi();
            var pointerThreshold = ScaleLogical(PointerDockThresholdLogical, dpi);
            var windowThreshold = ScaleLogical(WindowDockThresholdLogical, dpi);
            var edge = EdgeDocking.FindEdge(
                Bounds,
                screen.WorkingArea,
                pointer,
                pointerThreshold,
                windowThreshold);
            if (edge == DockEdge.None)
            {
                if (saveIfUndocked)
                    SaveWindowState();
                return false;
            }

            _settings.WindowX = Clamp(
                Left,
                screen.WorkingArea.Left,
                screen.WorkingArea.Right - Width);
            _settings.WindowY = Clamp(
                Top,
                screen.WorkingArea.Top,
                screen.WorkingArea.Bottom - Height);
            _dockEdge = edge;
            _dockPresentation = DockPresentation.Capsule;
            _settings.DockEdge = edge;
            ApplyDockedBounds(screen, dpi);
            _settings.Save();
            RenderLayeredSurface();
            return true;
        }

        private void BeginDockDrag(Point clientPoint)
        {
            _dockDragging = true;
            _dockDragStartedAsCapsule = _dockPresentation == DockPresentation.Capsule;
            _dockDragStartBounds = Bounds;
            _dockDragStartScreenPoint = Cursor.Position;
            _dockDragStartClientPoint = clientPoint;
            _dockDragGesture = new DockDragGesture(
                _dockEdge,
                _dockDragStartScreenPoint,
                GestureTimestampMilliseconds(),
                Math.Max(1d, GetCurrentWindowDpi() / 96d));
            Capture = true;
        }

        private void ApplyParallelDockDrag(int alongDistance)
        {
            var screen = Screen.FromRectangle(_dockDragStartBounds);
            var area = screen.WorkingArea;
            if (_dockEdge == DockEdge.Left || _dockEdge == DockEdge.Right)
            {
                var x = _dockEdge == DockEdge.Left ? area.Left : area.Right - Width;
                var y = Clamp(
                    _dockDragStartBounds.Top + alongDistance,
                    area.Top,
                    area.Bottom - Height);
                SetBounds(x, y, Width, Height);
            }
            else
            {
                var x = Clamp(
                    _dockDragStartBounds.Left + alongDistance,
                    area.Left,
                    area.Right - Width);
                var y = _dockEdge == DockEdge.Top ? area.Top : area.Bottom - Height;
                SetBounds(x, y, Width, Height);
            }

            UpdateDockAnchorFromBounds();
        }

        private void UnlockDockDrag(Point pointer)
        {
            var edge = _dockEdge;
            var startingSize = _dockDragStartBounds.Size;
            var fullSize = DpiLayout.ScaleClientSize(
                FloatingVisualStyle.FullSize.Width,
                FloatingVisualStyle.FullSize.Height,
                GetCurrentWindowDpi());
            var grabOffset = GetFloatingGrabOffset(
                edge,
                startingSize,
                fullSize,
                _dockDragStartClientPoint);

            _dockDragging = false;
            _dockDragGesture = null;
            _dockEdge = DockEdge.None;
            _dockPresentation = DockPresentation.Capsule;
            _settings.DockEdge = DockEdge.None;
            ClientSize = fullSize;
            _floatingDragGrabOffset = grabOffset;
            Location = new Point(pointer.X - grabOffset.X, pointer.Y - grabOffset.Y);
            _manualFloatingDrag = true;
            _floatingDragPhase = FloatingDragPhase.ManualUnlocked;
            Capture = true;
            _settings.WindowX = Left;
            _settings.WindowY = Top;
            _settings.Save();
            RenderLayeredSurface();
        }

        private void ShowDockPreview()
        {
            if (_dockEdge == DockEdge.None || _dockPresentation == DockPresentation.Preview)
                return;

            _dockPresentation = DockPresentation.Preview;
            ApplyDockedBounds(Screen.FromRectangle(Bounds), GetCurrentWindowDpi());
            RenderLayeredSurface();
        }

        private void CollapseDockPreview()
        {
            if (_dockEdge == DockEdge.None || _dockPresentation != DockPresentation.Preview)
                return;

            UpdateDockAnchorFromBounds();
            _dockPresentation = DockPresentation.Capsule;
            ApplyDockedBounds(Screen.FromRectangle(Bounds), GetCurrentWindowDpi());
            _settings.Save();
            RenderLayeredSurface();
        }

        private bool IsDockClick(Point currentScreenPoint)
        {
            var threshold = ScaleLogical(ClickThresholdLogical, GetCurrentWindowDpi());
            return _dockDragGesture != null &&
                   _dockDragGesture.IsClick(currentScreenPoint, threshold);
        }

        private void UpdateDockAnchorFromBounds()
        {
            if (_dockEdge == DockEdge.None)
                return;

            var full = DpiLayout.ScaleClientSize(
                FloatingVisualStyle.FullSize.Width,
                FloatingVisualStyle.FullSize.Height,
                GetCurrentWindowDpi());
            if (_dockEdge == DockEdge.Left || _dockEdge == DockEdge.Right)
                _settings.WindowY = Top + (Height - full.Height) / 2;
            else
                _settings.WindowX = Left + (Width - full.Width) / 2;
        }

        private static Point GetFloatingGrabOffset(
            DockEdge edge,
            Size startingSize,
            Size fullSize,
            Point startingOffset)
        {
            var x = startingOffset.X;
            var y = startingOffset.Y;
            if (edge == DockEdge.Right)
                x = fullSize.Width - (startingSize.Width - startingOffset.X);
            if (edge == DockEdge.Bottom)
                y = fullSize.Height - (startingSize.Height - startingOffset.Y);

            return new Point(
                Clamp(x, 0, Math.Max(0, fullSize.Width - 1)),
                Clamp(y, 0, Math.Max(0, fullSize.Height - 1)));
        }

        private void RestoreNormalPosition()
        {
            var target = GetStoredNormalLocation();
            Location = IsVisibleOnAnyScreen(new Rectangle(target, Size))
                ? target
                : DefaultLocation();
        }

        private bool ApplyTaskbarBounds()
        {
            var target = GetStoredNormalLocation();
            var preferredScreen = Screen.FromPoint(target).Bounds;
            var taskbar = WindowsTaskbarLocator.FindForScreen(preferredScreen);
            if (taskbar == null)
                return false;

            _taskbarEdge = taskbar.Edge;
            _appliedDpi = taskbar.Dpi;
            var display = UsageDisplayFormatter.Create(
                _usageState,
                DateTimeOffset.Now,
                _settings.LanguageMode);
            var horizontalLayout = CreateCompactLayout(
                display,
                true,
                FloatingVisualStyle.TaskbarHorizontalSize.Width,
                FloatingVisualStyle.TaskbarHorizontalSize.Height);
            var verticalLayout = CreateCompactLayout(
                display,
                false,
                FloatingVisualStyle.TaskbarVerticalSize.Width,
                FloatingVisualStyle.TaskbarVerticalSize.Height);
            var horizontal = DpiLayout.ScaleClientSize(
                horizontalLayout.Size.Width,
                horizontalLayout.Size.Height,
                taskbar.Dpi);
            var vertical = DpiLayout.ScaleClientSize(
                verticalLayout.Size.Width,
                verticalLayout.Size.Height,
                taskbar.Dpi);
            var bounds = TaskbarPlacement.GetBounds(
                taskbar.Edge,
                taskbar.Bounds,
                taskbar.NotificationBounds,
                horizontal,
                vertical,
                ScaleLogical(TaskbarGapLogical, taskbar.Dpi));
            if (bounds.IsEmpty)
                return false;

            SetBounds(bounds.X, bounds.Y, bounds.Width, bounds.Height);
            if (IsHandleCreated)
            {
                SetWindowPos(
                    Handle,
                    HwndTopMost,
                    bounds.X,
                    bounds.Y,
                    bounds.Width,
                    bounds.Height,
                    SwpNoActivate);
            }
            return true;
        }

        private void QueueTaskbarRefresh()
        {
            if (_taskbarRefreshPending ||
                _displayMode != UsageDisplayMode.Taskbar ||
                !Visible ||
                !UiDispatchGuard.CanQueue(IsDisposed, Disposing, IsHandleCreated))
            {
                return;
            }

            _taskbarRefreshPending = true;
            try
            {
                BeginInvoke((Action)(() =>
                {
                    _taskbarRefreshPending = false;
                    if (_displayMode != UsageDisplayMode.Taskbar ||
                        !Visible ||
                        !UiDispatchGuard.CanQueue(IsDisposed, Disposing, IsHandleCreated))
                    {
                        return;
                    }

                    if (ApplyTaskbarBounds())
                        RenderLayeredSurface();

                    SetWindowPos(
                        Handle,
                        HwndTopMost,
                        0,
                        0,
                        0,
                        0,
                        SwpNoMove | SwpNoSize | SwpNoActivate);
                }));
            }
            catch (InvalidOperationException)
            {
                _taskbarRefreshPending = false;
            }
        }

        private void UpdateTaskbarOverlayWatcher()
        {
            if (_displayMode == UsageDisplayMode.Taskbar &&
                Visible &&
                IsHandleCreated &&
                !IsDisposed &&
                !Disposing)
            {
                _taskbarOverlayWatcher.Start();
                if (!_taskbarGuardTimer.Enabled)
                    _taskbarGuardTimer.Start();
            }
            else
            {
                _taskbarGuardTimer.Stop();
                _taskbarOverlayWatcher.Stop();
            }
        }

        private void RestoreTaskbarZOrderIfOccluded()
        {
            if (_displayMode != UsageDisplayMode.Taskbar ||
                !Visible ||
                !IsHandleCreated ||
                IsDisposed ||
                Disposing ||
                !TaskbarOcclusionGuard.IsOccluded(Handle, Bounds))
            {
                return;
            }

            SetWindowPos(
                Handle,
                HwndTopMost,
                0,
                0,
                0,
                0,
                SwpNoMove | SwpNoSize | SwpNoActivate);
        }

        private void RestoreWindowMode()
        {
            if (_displayMode == UsageDisplayMode.Taskbar)
            {
                if (ApplyTaskbarBounds())
                    return;

                _displayMode = UsageDisplayModePolicy.ResolveRequestedMode(
                    UsageDisplayMode.Floating,
                    UsageDisplayMode.Taskbar,
                    false);
                _settings.UsageDisplayMode = _displayMode;
                BackColor = _palette.Background;
                RestoreNormalPosition();
                ApplyDpiLayout(GetCurrentWindowDpi());
                _settings.Save();
                return;
            }

            if (_dockEdge == DockEdge.None)
                return;

            _dockPresentation = DockPresentation.Capsule;
            var target = GetStoredNormalLocation();
            ApplyDockedBounds(Screen.FromPoint(target), GetCurrentWindowDpi());
        }

        private Point GetStoredNormalLocation()
        {
            return _settings.WindowX.HasValue && _settings.WindowY.HasValue
                ? new Point(_settings.WindowX.Value, _settings.WindowY.Value)
                : DefaultLocation();
        }

        private Point DefaultLocation()
        {
            var area = Screen.PrimaryScreen.WorkingArea;
            var full = DpiLayout.ScaleClientSize(
                FloatingVisualStyle.FullSize.Width,
                FloatingVisualStyle.FullSize.Height,
                GetCurrentWindowDpi());
            return new Point(area.Right - full.Width - 20, area.Top + 20);
        }

        private static bool IsVisibleOnAnyScreen(Rectangle rectangle)
        {
            foreach (var screen in Screen.AllScreens)
            {
                var intersection = Rectangle.Intersect(screen.WorkingArea, rectangle);
                if (intersection.Width >= 50 && intersection.Height >= 30)
                    return true;
            }
            return false;
        }

        private void SaveWindowState()
        {
            if (WindowState != FormWindowState.Normal)
                return;

            if (_displayMode == UsageDisplayMode.Floating &&
                _dockEdge == DockEdge.None)
            {
                _settings.WindowX = Left;
                _settings.WindowY = Top;
            }
            _settings.UsageDisplayMode = _displayMode;
            _settings.DockEdge = _dockEdge;
            _settings.Save();
        }

        private void ApplyDockedBounds(Screen screen, int dpi)
        {
            var full = DpiLayout.ScaleClientSize(
                FloatingVisualStyle.FullSize.Width,
                FloatingVisualStyle.FullSize.Height,
                dpi);
            var display = UsageDisplayFormatter.Create(
                _usageState,
                DateTimeOffset.Now,
                _settings.LanguageMode);
            var horizontalLayout = CreateCompactLayout(
                display,
                true,
                FloatingVisualStyle.HorizontalCapsuleSize.Width,
                FloatingVisualStyle.HorizontalCapsuleSize.Height,
                CompactWidgetLayout.CapsuleHorizontalPadding);
            var verticalLayout = CreateCompactLayout(
                display,
                false,
                FloatingVisualStyle.VerticalCapsuleSize.Width,
                FloatingVisualStyle.VerticalCapsuleSize.Height,
                CompactWidgetLayout.CapsuleHorizontalPadding);
            var horizontal = _dockPresentation == DockPresentation.Preview
                ? full
                : DpiLayout.ScaleClientSize(
                    horizontalLayout.Size.Width,
                    horizontalLayout.Size.Height,
                    dpi);
            var vertical = _dockPresentation == DockPresentation.Preview
                ? full
                : DpiLayout.ScaleClientSize(
                    verticalLayout.Size.Width,
                    verticalLayout.Size.Height,
                    dpi);
            var sourceLocation = _settings.WindowX.HasValue && _settings.WindowY.HasValue
                ? new Point(_settings.WindowX.Value, _settings.WindowY.Value)
                : new Point(
                    Bounds.Left + (Bounds.Width - full.Width) / 2,
                    Bounds.Top + (Bounds.Height - full.Height) / 2);
            var sourceBounds = new Rectangle(sourceLocation, full);
            var bounds = EdgeDocking.GetDockedBounds(
                _dockEdge,
                screen.WorkingArea,
                sourceBounds,
                horizontal,
                vertical);
            if (!bounds.IsEmpty)
                SetBounds(bounds.X, bounds.Y, bounds.Width, bounds.Height);
        }

        private void ApplyDpiLayout(int dpi)
        {
            if (_displayMode == UsageDisplayMode.Taskbar)
            {
                ApplyTaskbarBounds();
                return;
            }

            var size = GetModeSize(dpi);
            if (_appliedDpi != dpi || ClientSize != size)
            {
                _appliedDpi = dpi;
                ClientSize = size;
            }

            if (_dockEdge == DockEdge.None && !IsVisibleOnAnyScreen(Bounds))
                Location = DefaultLocation();
        }

        private Size GetModeSize(int dpi)
        {
            if (_displayMode == UsageDisplayMode.Taskbar)
            {
                var display = UsageDisplayFormatter.Create(
                    _usageState,
                    DateTimeOffset.Now,
                    _settings.LanguageMode);
                var logical = _taskbarEdge == DockEdge.Left || _taskbarEdge == DockEdge.Right
                    ? CreateCompactLayout(
                        display,
                        false,
                        FloatingVisualStyle.TaskbarVerticalSize.Width,
                        FloatingVisualStyle.TaskbarVerticalSize.Height).Size
                    : CreateCompactLayout(
                        display,
                        true,
                        FloatingVisualStyle.TaskbarHorizontalSize.Width,
                        FloatingVisualStyle.TaskbarHorizontalSize.Height).Size;
                return DpiLayout.ScaleClientSize(logical.Width, logical.Height, dpi);
            }

            if (_dockEdge == DockEdge.None || _dockPresentation == DockPresentation.Preview)
            {
                return DpiLayout.ScaleClientSize(
                    FloatingVisualStyle.FullSize.Width,
                    FloatingVisualStyle.FullSize.Height,
                    dpi);
            }
            if (_dockEdge == DockEdge.Left || _dockEdge == DockEdge.Right)
            {
                var display = UsageDisplayFormatter.Create(
                    _usageState,
                    DateTimeOffset.Now,
                    _settings.LanguageMode);
                var logical = CreateCompactLayout(
                    display,
                    false,
                    FloatingVisualStyle.VerticalCapsuleSize.Width,
                    FloatingVisualStyle.VerticalCapsuleSize.Height,
                    CompactWidgetLayout.CapsuleHorizontalPadding).Size;
                return DpiLayout.ScaleClientSize(
                    logical.Width,
                    logical.Height,
                    dpi);
            }
            if (_dockEdge == DockEdge.Top || _dockEdge == DockEdge.Bottom)
            {
                var display = UsageDisplayFormatter.Create(
                    _usageState,
                    DateTimeOffset.Now,
                    _settings.LanguageMode);
                var logical = CreateCompactLayout(
                    display,
                    true,
                    FloatingVisualStyle.HorizontalCapsuleSize.Width,
                    FloatingVisualStyle.HorizontalCapsuleSize.Height,
                    CompactWidgetLayout.CapsuleHorizontalPadding).Size;
                return DpiLayout.ScaleClientSize(
                    logical.Width,
                    logical.Height,
                    dpi);
            }
            return DpiLayout.ScaleClientSize(
                FloatingVisualStyle.HorizontalCapsuleSize.Width,
                FloatingVisualStyle.HorizontalCapsuleSize.Height,
                dpi);
        }

        private CompactWidgetLayoutResult CreateCompactLayout(
            UsageDisplayState display,
            bool horizontal,
            int maximumWidth,
            int maximumHeight,
            float horizontalOuterPadding = CompactWidgetLayout.HorizontalOuterPadding)
        {
            using (var bitmap = new Bitmap(1, 1))
            {
                bitmap.SetResolution(96f, 96f);
                using (var graphics = Graphics.FromImage(bitmap))
                using (var format = (StringFormat)StringFormat.GenericTypographic.Clone())
                {
                    format.FormatFlags |= StringFormatFlags.NoWrap;
                    var firstLabel = graphics.MeasureString("5H", _capsuleFont, PointF.Empty, format);
                    var firstValue = graphics.MeasureString(
                        horizontal
                            ? display.FiveHour.CompactValueText
                            : display.FiveHour.VerticalCompactValueText,
                        _capsuleFont,
                        PointF.Empty,
                        format);
                    var secondLabel = graphics.MeasureString("7D", _capsuleFont, PointF.Empty, format);
                    var secondValue = graphics.MeasureString(
                        horizontal
                            ? display.Weekly.CompactValueText
                            : display.Weekly.VerticalCompactValueText,
                        _capsuleFont,
                        PointF.Empty,
                        format);
                    return horizontal
                        ? CompactWidgetLayout.CalculateHorizontal(
                            firstLabel,
                            firstValue,
                            secondLabel,
                            secondValue,
                            maximumWidth,
                            maximumHeight,
                            horizontalOuterPadding)
                        : CompactWidgetLayout.CalculateVertical(
                            firstLabel,
                            firstValue,
                            secondLabel,
                            secondValue,
                            maximumWidth,
                            maximumHeight,
                            horizontalOuterPadding);
                }
            }
        }

        private int GetCurrentWindowDpi()
        {
            if (!IsHandleCreated)
                return 96;

            var dpi = GetDpiForWindow(Handle);
            return dpi == 0 ? 96 : (int)dpi;
        }

        private Color GetUsageColor(double remaining)
        {
            return UsageColorScale.ForRemaining(remaining);
        }

        private static Font PixelFont(string family, float size, FontStyle style)
        {
            return new Font(family, size, style, GraphicsUnit.Pixel);
        }

        private static int ScaleLogical(int logicalPixels, int dpi)
        {
            return Math.Max(1, (int)Math.Round(logicalPixels * dpi / 96d));
        }

        private static int Clamp(int value, int minimum, int maximum)
        {
            if (maximum < minimum)
                return minimum;
            return Math.Min(Math.Max(value, minimum), maximum);
        }

        private static long GestureTimestampMilliseconds()
        {
            return (long)(Stopwatch.GetTimestamp() * 1000d / Stopwatch.Frequency);
        }

        private static void FillRoundedRectangle(
            Graphics graphics,
            Brush brush,
            RectangleF rectangle,
            float radius)
        {
            using (var path = RoundedRectanglePath(rectangle, radius))
                graphics.FillPath(brush, path);
        }

        private static GraphicsPath RoundedRectanglePath(RectangleF rectangle, float radius)
        {
            var diameter = Math.Max(1f, Math.Min(radius * 2f, Math.Min(rectangle.Width, rectangle.Height)));
            var path = new GraphicsPath();
            path.AddArc(rectangle.Left, rectangle.Top, diameter, diameter, 180, 90);
            path.AddArc(rectangle.Right - diameter, rectangle.Top, diameter, diameter, 270, 90);
            path.AddArc(rectangle.Right - diameter, rectangle.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(rectangle.Left, rectangle.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                UnsubscribeSystemEvents();
                _monitor.StateChanged -= OnStateChanged;
                if (_settingsForm != null && !_settingsForm.IsDisposed)
                {
                    _settingsForm.SettingsChanged -= OnSettingsChanged;
                    _settingsForm.LanguageChanged -= OnLanguageChanged;
                    _settingsForm.Dispose();
                }
                _clockTimer.Dispose();
                _taskbarGuardTimer.Dispose();
                _taskbarOverlayWatcher.Dispose();
                _outsideClickMenuCloser.Dispose();
                _notifyIcon.Dispose();
                if (_applicationIcon != null)
                    _applicationIcon.Dispose();
                _menu.Dispose();
                _titleFont.Dispose();
                _badgeFont.Dispose();
                _labelFont.Dispose();
                _valueFont.Dispose();
                _statusFont.Dispose();
                _detailFont.Dispose();
                _capsuleFont.Dispose();
            }
            base.Dispose(disposing);
        }

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr window, int message, int parameter, int data);

        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr window);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(
            IntPtr window,
            IntPtr insertAfter,
            int x,
            int y,
            int width,
            int height,
            uint flags);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int RegisterWindowMessage(string message);

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRectangle
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        private enum DockPresentation
        {
            Capsule = 0,
            Preview = 1
        }
    }
}
