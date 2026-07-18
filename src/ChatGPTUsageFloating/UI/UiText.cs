using System.Globalization;
using ChatGPTUsageFloating.Platform;

namespace ChatGPTUsageFloating.UI
{
    public sealed class UiText
    {
        private static readonly UiText Chinese = new UiText(false);
        private static readonly UiText English = new UiText(true);

        private readonly bool _english;

        private UiText(bool english)
        {
            _english = english;
        }

        public static UiText For(LanguageMode languageMode)
        {
            return languageMode == LanguageMode.English ? English : Chinese;
        }

        public string UsageWindowTitle { get { return Pick("ChatGPT 用量", "ChatGPT Usage"); } }
        public string SettingsWindowTitle { get { return Pick("ChatGPT 用量设置", "ChatGPT Usage Settings"); } }
        public string SettingsHeading { get { return Pick("悬浮窗设置", "Floating Widget Settings"); } }
        public string SettingsSubtitle { get { return Pick("调整后立即生效", "Changes apply immediately"); } }
        public string OpacityLabel { get { return Pick("透明度", "Opacity"); } }
        public string StartupLabel { get { return Pick("开机自动启动", "Start with Windows"); } }
        public string PlanLabel { get { return Pick("套餐显示", "Plan label"); } }
        public string ThemeLabel { get { return Pick("主题", "Theme"); } }
        public string LanguageLabel { get { return Pick("语言", "Language"); } }
        public string PlanAutoChoice { get { return Pick("自动（识别 Plus / Pro）", "Auto (detect Plus / Pro)"); } }
        public string ThemeAutoChoice { get { return Pick("自动（跟随 Windows）", "Auto (follow Windows)"); } }
        public string ThemeDarkChoice { get { return Pick("深色", "Dark"); } }
        public string ThemeLightChoice { get { return Pick("浅色", "Light"); } }
        public string ChineseChoice { get { return "中文"; } }
        public string EnglishChoice { get { return "English"; } }
        public string SettingsNote
        {
            get
            {
                return Pick(
                    "ChatGPT 仅返回 Pro；请选择 5x/20x。",
                    "ChatGPT reports Pro only; choose 5x or 20x.");
            }
        }
        public string CloseButton { get { return Pick("关闭", "Close"); } }

        public string SettingsMenu { get { return Pick("设置…", "Settings…"); } }
        public string DisplayPositionMenu { get { return Pick("显示位置", "Display position"); } }
        public string FloatingWindowMenu { get { return Pick("悬浮窗", "Floating window"); } }
        public string TaskbarMenu { get { return Pick("任务栏", "Taskbar"); } }
        public string HideUsageDisplayMenu { get { return Pick("隐藏用量显示", "Hide usage display"); } }
        public string ShowUsageDisplayMenu { get { return Pick("显示用量显示", "Show usage display"); } }
        public string ExitMenu { get { return Pick("退出", "Exit"); } }

        public string WaitingValue { get { return Pick("等待数据", "Waiting"); } }
        public string WaitingDetail { get { return Pick("正在连接 ChatGPT", "Connecting…"); } }
        public string WaitingSource { get { return Pick("等待连接", "Connecting"); } }
        public string NotSignedInValue { get { return Pick("未登录", "Sign in"); } }
        public string NotSignedInDetail { get { return Pick("请登录 ChatGPT", "Sign in to ChatGPT"); } }
        public string NotSignedInCompact { get { return Pick("登录", "Sign in"); } }
        public string NotSignedInVerticalCompact { get { return Pick("登录", "Login"); } }
        public string NetworkErrorValue { get { return Pick("网络失败", "Network"); } }
        public string NetworkErrorDetail { get { return Pick("请检查网络", "Check network"); } }
        public string NetworkErrorCompact { get { return Pick("网络", "Network"); } }
        public string NetworkErrorVerticalCompact { get { return Pick("网络", "Net"); } }
        public string UnavailableValue { get { return Pick("无法获取", "No data"); } }
        public string UnavailableDetail { get { return Pick("ChatGPT 用量不可用", "Usage unavailable"); } }
        public string UnavailableCompact { get { return Pick("失败", "Failed"); } }
        public string UnavailableVerticalCompact { get { return Pick("失败", "Fail"); } }
        public string OnlineSource { get { return Pick("在线", "Online"); } }
        public string UnlimitedValue { get { return Pick("无限制", "Unlimited"); } }
        public string WeeklyNoDataValue { get { return Pick("暂无数据", "No data"); } }
        public string WeeklyWaitingDetail { get { return Pick("等待周额度", "Awaiting 7D limit"); } }
        public string ResetWaitingDetail { get { return Pick("已重置 · 等待", "Reset · waiting"); } }
        public string ResetSoonDetail { get { return Pick("即将重置", "Reset soon"); } }

        public string FormatHoursMinutesCountdown(int hours, int minutes)
        {
            return _english
                ? string.Format(CultureInfo.InvariantCulture, "Resets in {0}h {1}m", hours, minutes)
                : string.Format(CultureInfo.InvariantCulture, "{0}时{1}分后重置", hours, minutes);
        }

        public string FormatDaysHoursCountdown(int days, int hours)
        {
            return _english
                ? string.Format(CultureInfo.InvariantCulture, "Resets in {0}d {1}h", days, hours)
                : string.Format(CultureInfo.InvariantCulture, "{0}天{1}时后重置", days, hours);
        }

        private string Pick(string chinese, string english)
        {
            return _english ? english : chinese;
        }
    }
}
