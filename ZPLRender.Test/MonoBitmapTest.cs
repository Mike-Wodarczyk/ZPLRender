using MonochromeBitmap;

namespace ZPLRender.Test;

[TestClass]
public sealed class MonoBitmapTest
{
    [TestMethod]
    public void MirrorFlipsPixelsHorizontallyInPlace()
    {
        MonoBitmap bitmap = new(5, 2);
        bitmap.SetPixel(0, 0);
        bitmap.SetPixel(3, 0);
        bitmap.SetPixel(2, 1);

        bitmap.Mirror();

        Assert.IsTrue(bitmap.GetPixelBool(4, 0));
        Assert.IsTrue(bitmap.GetPixelBool(1, 0));
        Assert.IsTrue(bitmap.GetPixelBool(2, 1));
        Assert.AreEqual(3, bitmap.CountSetBits());

        for (int y = 0; y < bitmap.Height; y++)
        {
            for (int x = 0; x < bitmap.Width; x++)
            {
                bool expected = (y == 0 && (x == 1 || x == 4)) || (y == 1 && x == 2);
                Assert.AreEqual(expected, bitmap.GetPixelBool(x, y), $"Unexpected pixel at ({x}, {y}).");
            }
        }
    }
}
