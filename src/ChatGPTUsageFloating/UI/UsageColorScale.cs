using System.Drawing;

namespace ChatGPTUsageFloating.UI
{
    public static class UsageColorScale
    {
        public static readonly Color Healthy = Color.FromArgb(82, 196, 26);
        public static readonly Color Warning = Color.FromArgb(250, 173, 20);
        public static readonly Color Danger = Color.FromArgb(255, 77, 79);

        public static Color ForRemaining(double remainingPercent)
        {
            if (remainingPercent < 20)
                return Danger;

            if (remainingPercent < 50)
                return Warning;

            return Healthy;
        }
    }
}
