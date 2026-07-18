using ChatGPTUsageFloating.Platform;

namespace ChatGPTUsageFloating.UI
{
    public static class UsageDisplayModePolicy
    {
        public static UsageDisplayMode ResolveRequestedMode(
            UsageDisplayMode fallbackMode,
            UsageDisplayMode requestedMode,
            bool taskbarPlacementAvailable)
        {
            if (requestedMode == UsageDisplayMode.Taskbar &&
                !taskbarPlacementAvailable)
            {
                return fallbackMode;
            }

            return requestedMode;
        }

        public static bool ShouldShowWithoutActivation(
            UsageDisplayMode displayMode)
        {
            return displayMode == UsageDisplayMode.Taskbar;
        }
    }
}
