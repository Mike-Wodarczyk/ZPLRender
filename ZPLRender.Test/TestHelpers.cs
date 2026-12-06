using MonochromeBitmap;

namespace ZPLRender.Test
{
    internal static class TestHelpers
    {

        public static void AssertSame(MonoBitmap a, MonoBitmap b, string filenamePrefix = "AssertSame")
        {
            if (!string.IsNullOrEmpty(TestSettings.ImageOutputPath))
            {
                a.SavePng(Path.Combine(TestSettings.ImageOutputPath, $"{filenamePrefix}_rendered.png"));
                b.SavePng(Path.Combine(TestSettings.ImageOutputPath, $"{filenamePrefix}_reference.png"));
                MonoBitmap c = a.Clone();
                c.Xor(b);
                c.SavePng(Path.Combine(TestSettings.ImageOutputPath, $"{filenamePrefix}_diff.png"));
            }

            for (int y = 0; y < a.Height; y++)
                for (int x = 0; x < a.Width; x++)
                    Assert.AreEqual(a[x, y], b[x, y], $"Pixel {x},{y} " + filenamePrefix);
        }
    }
}