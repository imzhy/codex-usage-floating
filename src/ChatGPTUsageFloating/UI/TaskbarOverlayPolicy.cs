namespace ChatGPTUsageFloating.UI
{
    public static class TaskbarOverlayPolicy
    {
        public const uint EventSystemForeground = 0x0003;
        public const uint EventObjectShow = 0x8002;
        public const uint EventObjectReorder = 0x8004;
        public const uint EventObjectLocationChange = 0x800B;
        public const int ObjectIdWindow = 0;
        public const int ChildIdSelf = 0;

        public static bool ShouldRefresh(
            bool taskbarWidgetActive,
            uint eventType,
            int objectId,
            int childId,
            bool eventTargetsTaskbar)
        {
            if (!taskbarWidgetActive)
                return false;
            if (eventType == EventSystemForeground)
                return true;
            if (eventType == EventObjectLocationChange)
                return eventTargetsTaskbar;
            if (eventType != EventObjectShow && eventType != EventObjectReorder)
                return false;
            return objectId == ObjectIdWindow && childId == ChildIdSelf;
        }
    }
}
