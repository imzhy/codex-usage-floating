namespace ChatGPTUsageFloating.UI
{
    public static class UiDispatchGuard
    {
        public static bool CanQueue(bool isDisposed, bool isDisposing, bool isHandleCreated)
        {
            return !isDisposed && !isDisposing && isHandleCreated;
        }
    }
}
