using MonochromeBitmap;

namespace ZPLRender.Test;

[TestClass]
public sealed class GraphicPrimitiveTests
{
    [TestMethod]
    public void CircleDrawsOutlineAtFieldOrigin()
    {
        MonoBitmap bitmap = new ZPL2Bitmap().Render("^XA^FO2,3^GC7,1^FS^XZ", 15, 15);

        Assert.IsTrue(bitmap.GetPixelBool(5, 3));
        Assert.IsFalse(bitmap.GetPixelBool(5, 6));
    }

    [TestMethod]
    public void EllipseDrawsOutlineAndSupportsWhiteColor()
    {
        MonoBitmap bitmap = new ZPL2Bitmap().Render(
            "^XA^FO0,0^GB8,4,4^FS^FO0,0^GE8,4,1,W^FS^XZ", 10, 10);

        Assert.IsTrue(bitmap.GetPixelBool(0, 0));
        Assert.IsTrue(bitmap.GetPixelBool(4, 2));
        Assert.IsFalse(bitmap.GetPixelBool(4, 0));
    }

    [TestMethod]
    public void DiagonalDrawsThroughItsBoundingBox()
    {
        MonoBitmap bitmap = new ZPL2Bitmap().Render("^XA^FO1,2^GD6,6,1^FS^XZ", 10, 10);

        Assert.IsTrue(bitmap.GetPixelBool(1, 2));
        Assert.IsTrue(bitmap.GetPixelBool(6, 7));
        Assert.IsFalse(bitmap.GetPixelBool(6, 2));
    }

    [TestMethod]
    public void GraphicPrimitivesRespectFieldOrientationAndReverse()
    {
        MonoBitmap rotated = new ZPL2Bitmap().Render("^XA^FWR^FO2,2^GE6,4,1^FS^XZ", 12, 12);
        MonoBitmap expected = new ZPL2Bitmap().Render("^XA^FO2,2^GE4,6,1^FS^XZ", 12, 12);
        AssertSame(expected, rotated);

        MonoBitmap reversed = new ZPL2Bitmap().Render(
            "^XA^FO0,0^GB8,8,8^FS^FO1,1^FR^GC6,1^FS^XZ", 10, 10);
        Assert.IsFalse(reversed.GetPixelBool(4, 1));
        Assert.IsTrue(reversed.GetPixelBool(4, 4));
    }

    [TestMethod]
    [DataRow("^GC0")]
    [DataRow("^GE4,0,1")]
    [DataRow("^GD4,4,1,X")]
    public void InvalidGraphicParametersAreReported(string command)
    {
        ZPL2Bitmap renderer = new();

        renderer.Render($"^XA{command}^XZ", 10, 10);

        Assert.IsTrue(renderer.AnyErrors);
    }

    private static void AssertSame(MonoBitmap expected, MonoBitmap actual)
    {
        for (int y = 0; y < expected.Height; y++)
        {
            for (int x = 0; x < expected.Width; x++)
            {
                Assert.AreEqual(expected.GetPixelBool(x, y), actual.GetPixelBool(x, y), $"Pixel ({x},{y})");
            }
        }
    }
}
