using System.Collections.Generic;
using ChatGPTUsageFloating.UI;

namespace ChatGPTUsageFloating.Tests
{
    internal static class FloatingDragPolicyTests
    {
        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase("manual unlocked drag waits for release before docking", ManualUnlockedWaitsForRelease));
            tests.Add(new TestCase("native release evaluates docking", NativeReleaseEvaluatesDocking));
        }

        private static void ManualUnlockedWaitsForRelease()
        {
            AssertEx.False(FloatingDragPolicy.ShouldEvaluateDocking(
                FloatingDragPhase.ManualUnlocked,
                FloatingDragCheckpoint.Move));
            AssertEx.True(FloatingDragPolicy.ShouldEvaluateDocking(
                FloatingDragPhase.ManualUnlocked,
                FloatingDragCheckpoint.Release));
        }

        private static void NativeReleaseEvaluatesDocking()
        {
            AssertEx.True(FloatingDragPolicy.ShouldEvaluateDocking(
                FloatingDragPhase.Native,
                FloatingDragCheckpoint.Release));
            AssertEx.False(FloatingDragPolicy.ShouldEvaluateDocking(
                FloatingDragPhase.Idle,
                FloatingDragCheckpoint.Release));
        }
    }
}
