using MonochromeBitmap;

namespace ZPLRender.Test;

[TestClass]
public sealed class MonoBitmapRotationTest
{
    [TestMethod]
    public void RotateSupports90180And270DegreesClockwise()
    {
        MonoBitmap source = new(3, 2);
        source.SetPixel(0, 0);
        source.SetPixel(2, 0);
        source.SetPixel(1, 1);

        AssertRotation(source.Rotate(90), 2, 3, (1, 0), (1, 2), (0, 1));
        AssertRotation(source.Rotate(180), 3, 2, (2, 1), (0, 1), (1, 0));
        AssertRotation(source.Rotate(270), 2, 3, (0, 2), (0, 0), (1, 1));

        Assert.AreEqual(3, source.Width);
        Assert.AreEqual(2, source.Height);
        Assert.IsTrue(source.GetPixelBool(0, 0));
        Assert.IsTrue(source.GetPixelBool(2, 0));
        Assert.IsTrue(source.GetPixelBool(1, 1));
    }

    [TestMethod]
    public void RotateRejectsUnsupportedDegrees()
    {
        MonoBitmap source = new(1, 1);

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => source.Rotate(0));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => source.Rotate(45));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => source.Rotate(360));
    }

    private static void AssertRotation(MonoBitmap rotated, int width, int height, params (int X, int Y)[] setPixels)
    {
        Assert.AreEqual(width, rotated.Width);
        Assert.AreEqual(height, rotated.Height);
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Assert.AreEqual(setPixels.Contains((x, y)), rotated.GetPixelBool(x, y), $"Unexpected pixel at ({x}, {y}).");
            }
        }
    }
}
