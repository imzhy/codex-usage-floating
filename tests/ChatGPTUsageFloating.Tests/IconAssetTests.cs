using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;

namespace ChatGPTUsageFloating.Tests
{
    internal static class IconAssetTests
    {
        private const long MaximumIconBytes = 20000;

        public static void Register(ICollection<TestCase> tests)
        {
            tests.Add(new TestCase("application icon contains one 64px frame", ContainsOne64PixelFrame));
            tests.Add(new TestCase("application icon is at most twenty kilobytes", IsAtMostTwentyKilobytes));
            tests.Add(new TestCase("application icon alpha touches every outer edge", AlphaTouchesEveryOuterEdge));
        }

        private static void ContainsOne64PixelFrame()
        {
            using (var stream = File.OpenRead(AssetPath()))
            using (var reader = new BinaryReader(stream))
            {
                AssertEx.Equal((ushort)0, reader.ReadUInt16(), "ICO reserved field must be zero.");
                AssertEx.Equal((ushort)1, reader.ReadUInt16(), "ICO type must be icon.");
                AssertEx.Equal((ushort)1, reader.ReadUInt16(), "ICO must contain exactly one frame.");

                var width = DecodeDirectoryDimension(reader.ReadByte());
                var height = DecodeDirectoryDimension(reader.ReadByte());
                AssertEx.Equal(64, width);
                AssertEx.Equal(64, height);
            }
        }

        private static void IsAtMostTwentyKilobytes()
        {
            var length = new FileInfo(AssetPath()).Length;
            AssertEx.True(
                length <= MaximumIconBytes,
                string.Format("Expected icon size <= {0} bytes, got {1} bytes.", MaximumIconBytes, length));
        }

        private static void AlphaTouchesEveryOuterEdge()
        {
            using (var icon = new Icon(AssetPath(), new Size(64, 64)))
            using (var bitmap = icon.ToBitmap())
            {
                AssertEx.Equal(new Size(64, 64), bitmap.Size);

                var minX = bitmap.Width;
                var minY = bitmap.Height;
                var maxX = -1;
                var maxY = -1;
                for (var y = 0; y < bitmap.Height; y++)
                {
                    for (var x = 0; x < bitmap.Width; x++)
                    {
                        if (bitmap.GetPixel(x, y).A == 0)
                            continue;

                        minX = Math.Min(minX, x);
                        minY = Math.Min(minY, y);
                        maxX = Math.Max(maxX, x);
                        maxY = Math.Max(maxY, y);
                    }
                }

                AssertEx.Equal(0, minX, "Visible icon pixels must touch the left edge.");
                AssertEx.Equal(0, minY, "Visible icon pixels must touch the top edge.");
                AssertEx.Equal(63, maxX, "Visible icon pixels must touch the right edge.");
                AssertEx.Equal(63, maxY, "Visible icon pixels must touch the bottom edge.");
            }
        }

        private static int DecodeDirectoryDimension(byte value)
        {
            return value == 0 ? 256 : value;
        }

        private static string AssetPath()
        {
            return Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "TestAssets",
                "AppIconStatic.ico");
        }
    }
}
