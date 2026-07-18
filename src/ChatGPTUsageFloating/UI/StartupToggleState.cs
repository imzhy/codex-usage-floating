namespace ChatGPTUsageFloating.UI
{
    public static class StartupToggleState
    {
        public static bool ResolveAfterAttempt(
            bool currentChecked,
            bool desiredChecked,
            bool operationSucceeded)
        {
            return operationSucceeded ? desiredChecked : currentChecked;
        }
    }
}
