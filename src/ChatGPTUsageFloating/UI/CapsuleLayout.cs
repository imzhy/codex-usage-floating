using System.Collections.ObjectModel;
using ChatGPTUsageFloating.Platform;

namespace ChatGPTUsageFloating.UI
{
    public enum CapsuleContentFlow
    {
        Horizontal = 0,
        Vertical = 1
    }

    public static class CapsuleLayout
    {
        private static readonly ReadOnlyCollection<string> Labels =
            new ReadOnlyCollection<string>(new[] { "5H", "7D" });

        public static ReadOnlyCollection<string> MetricLabels
        {
            get { return Labels; }
        }

        public static CapsuleContentFlow GetContentFlow(DockEdge edge)
        {
            return edge == DockEdge.Left || edge == DockEdge.Right
                ? CapsuleContentFlow.Vertical
                : CapsuleContentFlow.Horizontal;
        }

    }
}
