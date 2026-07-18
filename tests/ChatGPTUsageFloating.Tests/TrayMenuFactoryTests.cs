using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using ChatGPTUsageFloating.Platform;
using ChatGPTUsageFloating.UI;

namespace ChatGPTUsageFloating.Tests
{
    internal static class TrayMenuFactoryTests
    {
        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase(
                "tray menu omits refresh and unused margins",
                OmitsRefreshAndUnusedMargins));
            tests.Add(new TestCase(
                "tray menu applies the active card theme",
                AppliesActiveCardTheme));
            tests.Add(new TestCase(
                "tray submenu arrow follows the active text color",
                SubmenuArrowFollowsTextColor));
        }

        private static void OmitsRefreshAndUnusedMargins()
        {
            var settingsCalls = 0;
            var floatingCalls = 0;
            var taskbarCalls = 0;
            var visibilityCalls = 0;
            var exitCalls = 0;
            TrayMenuItems items;

            using (var menu = TrayMenuFactory.Create(
                delegate { settingsCalls++; },
                delegate { floatingCalls++; },
                delegate { taskbarCalls++; },
                delegate { visibilityCalls++; },
                delegate { exitCalls++; },
                LanguageMode.Chinese,
                out items))
            {
                AssertEx.Equal(5, menu.Items.Count);
                AssertEx.Equal("设置…", menu.Items[0].Text);
                AssertEx.Equal("显示位置", menu.Items[1].Text);
                AssertEx.Equal("隐藏用量显示", menu.Items[2].Text);
                AssertEx.True(menu.Items[3] is ToolStripSeparator);
                AssertEx.Equal("退出", menu.Items[4].Text);
                AssertEx.False(menu.ShowImageMargin);
                AssertEx.False(menu.ShowCheckMargin);

                var displayItem = (ToolStripMenuItem)menu.Items[1];
                AssertEx.Equal(2, displayItem.DropDownItems.Count);
                AssertEx.False(((ToolStripDropDownMenu)displayItem.DropDown).ShowImageMargin);
                AssertEx.False(((ToolStripDropDownMenu)displayItem.DropDown).ShowCheckMargin);

                foreach (ToolStripItem item in menu.Items)
                    AssertEx.False(item.Text == "立即刷新");

                ((ToolStripMenuItem)menu.Items[0]).PerformClick();
                items.FloatingModeItem.PerformClick();
                items.TaskbarModeItem.PerformClick();
                items.VisibilityItem.PerformClick();
                ((ToolStripMenuItem)menu.Items[4]).PerformClick();

                TrayMenuFactory.UpdateState(
                    items,
                    UsageDisplayMode.Taskbar,
                    true,
                    LanguageMode.Chinese);
                AssertEx.Equal("悬浮窗", items.FloatingModeItem.Text);
                AssertEx.Equal("✓ 任务栏", items.TaskbarModeItem.Text);
                TrayMenuFactory.UpdateState(
                    items,
                    UsageDisplayMode.Floating,
                    true,
                    LanguageMode.Chinese);
                AssertEx.Equal("✓ 悬浮窗", items.FloatingModeItem.Text);
                AssertEx.Equal("任务栏", items.TaskbarModeItem.Text);
            }

            AssertEx.Equal(1, settingsCalls);
            AssertEx.Equal(1, floatingCalls);
            AssertEx.Equal(1, taskbarCalls);
            AssertEx.Equal(1, visibilityCalls);
            AssertEx.Equal(1, exitCalls);
        }

        private static void AppliesActiveCardTheme()
        {
            TrayMenuItems items;
            using (var menu = TrayMenuFactory.Create(
                delegate { },
                delegate { },
                delegate { },
                delegate { },
                delegate { },
                LanguageMode.Chinese,
                out items))
            {
                var palette = ThemePalette.For(ResolvedTheme.Dark);
                TrayMenuFactory.ApplyTheme(menu, palette);
                var expectedText = ThemePalette.CompositeText(
                    palette.PrimaryText,
                    palette.Panel);

                AssertEx.Equal(palette.Panel.ToArgb(), menu.BackColor.ToArgb());
                AssertEx.Equal(expectedText.ToArgb(), menu.ForeColor.ToArgb());
                foreach (ToolStripItem item in menu.Items)
                {
                    AssertEx.Equal(palette.Panel.ToArgb(), item.BackColor.ToArgb());
                    AssertEx.Equal(expectedText.ToArgb(), item.ForeColor.ToArgb());
                }
                AssertEx.Equal(palette.Panel.ToArgb(), items.FloatingModeItem.BackColor.ToArgb());
                AssertEx.Equal(expectedText.ToArgb(), items.FloatingModeItem.ForeColor.ToArgb());
                AssertEx.Equal(palette.Panel.ToArgb(), items.TaskbarModeItem.BackColor.ToArgb());
                AssertEx.Equal(expectedText.ToArgb(), items.TaskbarModeItem.ForeColor.ToArgb());
            }
        }

        private static void SubmenuArrowFollowsTextColor()
        {
            TrayMenuItems items;
            using (var menu = TrayMenuFactory.Create(
                delegate { },
                delegate { },
                delegate { },
                delegate { },
                delegate { },
                LanguageMode.Chinese,
                out items))
            using (var bitmap = new Bitmap(20, 20))
            using (var graphics = Graphics.FromImage(bitmap))
            {
                var palette = ThemePalette.For(ResolvedTheme.Dark);
                TrayMenuFactory.ApplyTheme(menu, palette);
                var arrow = new ToolStripArrowRenderEventArgs(
                    graphics,
                    items.DisplayPositionItem,
                    new Rectangle(2, 2, 12, 12),
                    Color.Black,
                    ArrowDirection.Right);

                menu.Renderer.DrawArrow(arrow);

                AssertEx.Equal(items.DisplayPositionItem.ForeColor.ToArgb(), arrow.ArrowColor.ToArgb());
            }
        }
    }
}
