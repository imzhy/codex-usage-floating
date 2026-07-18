using System.Collections.Generic;
using System.Drawing;

namespace ChatGPTUsageFloating.UI
{
    public static class MenuOutsideClickPolicy
    {
        public static bool ShouldClose(
            Point screenPoint,
            IEnumerable<Rectangle> openMenuBounds)
        {
            if (openMenuBounds == null)
                return true;

            foreach (var bounds in openMenuBounds)
            {
                if (!bounds.IsEmpty && bounds.Contains(screenPoint))
                    return false;
            }
            return true;
        }
    }
}
