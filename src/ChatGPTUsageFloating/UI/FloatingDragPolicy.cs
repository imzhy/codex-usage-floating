namespace ChatGPTUsageFloating.UI
{
    public enum FloatingDragPhase
    {
        Idle = 0,
        Native = 1,
        ManualUnlocked = 2
    }

    public enum FloatingDragCheckpoint
    {
        Move = 0,
        Release = 1
    }

    public static class FloatingDragPolicy
    {
        public static bool ShouldEvaluateDocking(
            FloatingDragPhase phase,
            FloatingDragCheckpoint checkpoint)
        {
            return checkpoint == FloatingDragCheckpoint.Release &&
                   (phase == FloatingDragPhase.Native ||
                    phase == FloatingDragPhase.ManualUnlocked);
        }
    }
}
