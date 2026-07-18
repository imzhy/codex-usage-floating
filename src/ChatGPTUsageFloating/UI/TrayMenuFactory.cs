using System;
using System.Windows.Forms;
using ChatGPTUsageFloating.Platform;

namespace ChatGPTUsageFloating.UI
{
    public sealed class TrayMenuItems
    {
        internal TrayMenuItems(
            ToolStripMenuItem visibilityItem,
            ToolStripMenuItem floatingModeItem,
            ToolStripMenuItem taskbarModeItem)
        {
            VisibilityItem = visibilityItem;
            FloatingModeItem = floatingModeItem;
            TaskbarModeItem = taskbarModeItem;
        }

        public ToolStripMenuItem VisibilityItem { get; private set; }

        public ToolStripMenuItem FloatingModeItem { get; private set; }

        public ToolStripMenuItem TaskbarModeItem { get; private set; }
    }

    public static class TrayMenuFactory
    {
        public static ContextMenuStrip Create(
            Action showSettings,
            Action toggleVisibility,
            Action exit,
            out ToolStripMenuItem visibilityItem)
        {
            TrayMenuItems items;
            var menu = Create(
                showSettings,
                delegate { },
                delegate { },
                toggleVisibility,
                exit,
                out items);
            visibilityItem = items.VisibilityItem;
            return menu;
        }

        public static ContextMenuStrip Create(
            Action showSettings,
            Action showFloatingMode,
            Action showTaskbarMode,
            Action toggleVisibility,
            Action exit,
            out TrayMenuItems items)
        {
            var settingsItem = new ToolStripMenuItem("设置…");
            settingsItem.Click += delegate { showSettings(); };

            var floatingModeItem = new ToolStripMenuItem("悬浮窗");
            floatingModeItem.Click += delegate { showFloatingMode(); };
            var taskbarModeItem = new ToolStripMenuItem("任务栏");
            taskbarModeItem.Click += delegate { showTaskbarMode(); };
            var displayModeItem = new ToolStripMenuItem("显示位置");
            displayModeItem.DropDownItems.Add(floatingModeItem);
            displayModeItem.DropDownItems.Add(taskbarModeItem);
            var displayModeMenu = (ToolStripDropDownMenu)displayModeItem.DropDown;
            displayModeMenu.ShowImageMargin = false;
            displayModeMenu.ShowCheckMargin = false;

            var visibilityItem = new ToolStripMenuItem("隐藏用量显示");
            visibilityItem.Click += delegate { toggleVisibility(); };

            var exitItem = new ToolStripMenuItem("退出");
            exitItem.Click += delegate { exit(); };

            var menu = new ContextMenuStrip
            {
                ShowImageMargin = false,
                ShowCheckMargin = false
            };
            menu.Items.Add(settingsItem);
            menu.Items.Add(displayModeItem);
            menu.Items.Add(visibilityItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(exitItem);
            items = new TrayMenuItems(
                visibilityItem,
                floatingModeItem,
                taskbarModeItem);
            return menu;
        }

        public static void UpdateDisplayMode(
            TrayMenuItems items,
            UsageDisplayMode displayMode)
        {
            items.FloatingModeItem.Text = displayMode == UsageDisplayMode.Floating
                ? "✓ 悬浮窗"
                : "悬浮窗";
            items.TaskbarModeItem.Text = displayMode == UsageDisplayMode.Taskbar
                ? "✓ 任务栏"
                : "任务栏";
        }

        public static void ApplyTheme(ContextMenuStrip menu, ThemePalette palette)
        {
            menu.BackColor = palette.Panel;
            menu.ForeColor = ThemePalette.CompositeText(
                palette.PrimaryText,
                palette.Panel);
            ApplyItemsTheme(menu.Items, menu.ForeColor, palette.Panel);
        }

        private static void ApplyItemsTheme(
            ToolStripItemCollection items,
            System.Drawing.Color text,
            System.Drawing.Color background)
        {
            foreach (ToolStripItem item in items)
            {
                item.BackColor = background;
                item.ForeColor = text;
                var dropDownItem = item as ToolStripDropDownItem;
                if (dropDownItem == null || !dropDownItem.HasDropDownItems)
                    continue;

                dropDownItem.DropDown.BackColor = background;
                dropDownItem.DropDown.ForeColor = text;
                ApplyItemsTheme(dropDownItem.DropDownItems, text, background);
            }
        }
    }
}
