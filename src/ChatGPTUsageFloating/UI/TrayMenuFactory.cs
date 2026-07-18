using System;
using System.Windows.Forms;
using ChatGPTUsageFloating.Platform;

namespace ChatGPTUsageFloating.UI
{
    internal sealed class TrayMenuRenderer : ToolStripProfessionalRenderer
    {
        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            if (e.Item != null)
                e.ArrowColor = e.Item.ForeColor;

            base.OnRenderArrow(e);
        }
    }

    public sealed class TrayMenuItems
    {
        internal TrayMenuItems(
            ToolStripMenuItem settingsItem,
            ToolStripMenuItem displayPositionItem,
            ToolStripMenuItem visibilityItem,
            ToolStripMenuItem floatingModeItem,
            ToolStripMenuItem taskbarModeItem,
            ToolStripMenuItem exitItem)
        {
            SettingsItem = settingsItem;
            DisplayPositionItem = displayPositionItem;
            VisibilityItem = visibilityItem;
            FloatingModeItem = floatingModeItem;
            TaskbarModeItem = taskbarModeItem;
            ExitItem = exitItem;
        }

        public ToolStripMenuItem SettingsItem { get; private set; }

        public ToolStripMenuItem DisplayPositionItem { get; private set; }

        public ToolStripMenuItem VisibilityItem { get; private set; }

        public ToolStripMenuItem FloatingModeItem { get; private set; }

        public ToolStripMenuItem TaskbarModeItem { get; private set; }

        public ToolStripMenuItem ExitItem { get; private set; }
    }

    public static class TrayMenuFactory
    {
        public static ContextMenuStrip Create(
            Action showSettings,
            Action showFloatingMode,
            Action showTaskbarMode,
            Action toggleVisibility,
            Action exit,
            LanguageMode languageMode,
            out TrayMenuItems items)
        {
            var text = UiText.For(languageMode);
            var settingsItem = new ToolStripMenuItem(text.SettingsMenu);
            settingsItem.Click += delegate { showSettings(); };

            var floatingModeItem = new ToolStripMenuItem(text.FloatingWindowMenu);
            floatingModeItem.Click += delegate { showFloatingMode(); };
            var taskbarModeItem = new ToolStripMenuItem(text.TaskbarMenu);
            taskbarModeItem.Click += delegate { showTaskbarMode(); };
            var displayModeItem = new ToolStripMenuItem(text.DisplayPositionMenu);
            displayModeItem.DropDownItems.Add(floatingModeItem);
            displayModeItem.DropDownItems.Add(taskbarModeItem);
            var displayModeMenu = (ToolStripDropDownMenu)displayModeItem.DropDown;
            displayModeMenu.ShowImageMargin = false;
            displayModeMenu.ShowCheckMargin = false;

            var visibilityItem = new ToolStripMenuItem(text.HideUsageDisplayMenu);
            visibilityItem.Click += delegate { toggleVisibility(); };

            var exitItem = new ToolStripMenuItem(text.ExitMenu);
            exitItem.Click += delegate { exit(); };

            var menu = new ContextMenuStrip
            {
                ShowImageMargin = false,
                ShowCheckMargin = false,
                Renderer = new TrayMenuRenderer()
            };
            menu.Items.Add(settingsItem);
            menu.Items.Add(displayModeItem);
            menu.Items.Add(visibilityItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(exitItem);
            items = new TrayMenuItems(
                settingsItem,
                displayModeItem,
                visibilityItem,
                floatingModeItem,
                taskbarModeItem,
                exitItem);
            return menu;
        }

        public static void UpdateState(
            TrayMenuItems items,
            UsageDisplayMode displayMode,
            bool visible,
            LanguageMode languageMode)
        {
            var text = UiText.For(languageMode);
            items.SettingsItem.Text = text.SettingsMenu;
            items.DisplayPositionItem.Text = text.DisplayPositionMenu;
            items.FloatingModeItem.Text = displayMode == UsageDisplayMode.Floating
                ? "✓ " + text.FloatingWindowMenu
                : text.FloatingWindowMenu;
            items.TaskbarModeItem.Text = displayMode == UsageDisplayMode.Taskbar
                ? "✓ " + text.TaskbarMenu
                : text.TaskbarMenu;
            items.VisibilityItem.Text = visible
                ? text.HideUsageDisplayMenu
                : text.ShowUsageDisplayMenu;
            items.ExitItem.Text = text.ExitMenu;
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
