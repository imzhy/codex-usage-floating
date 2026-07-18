using System.Collections.Generic;
using System.Drawing;
using ChatGPTUsageFloating.UI;

namespace ChatGPTUsageFloating.Tests
{
    internal static class MenuOutsideClickPolicyTests
    {
        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase("menu click inside root or submenu stays open", ClickInsideAnyMenuStaysOpen));
            tests.Add(new TestCase("menu click outside all open menus closes", ClickOutsideAllMenusCloses));
        }

        private static void ClickInsideAnyMenuStaysOpen()
        {
            var bounds = new[]
            {
                new Rectangle(100, 100, 160, 200),
                new Rectangle(260, 120, 120, 100)
            };

            AssertEx.False(MenuOutsideClickPolicy.ShouldClose(new Point(120, 140), bounds));
            AssertEx.False(MenuOutsideClickPolicy.ShouldClose(new Point(300, 150), bounds));
        }

        private static void ClickOutsideAllMenusCloses()
        {
            var bounds = new[]
            {
                new Rectangle(100, 100, 160, 200),
                Rectangle.Empty
            };

            AssertEx.True(MenuOutsideClickPolicy.ShouldClose(new Point(50, 50), bounds));
            AssertEx.True(MenuOutsideClickPolicy.ShouldClose(
                new Point(50, 50),
                new Rectangle[0]));
        }
    }
}
