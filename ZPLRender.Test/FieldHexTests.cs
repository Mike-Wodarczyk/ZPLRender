using MonochromeBitmap;

namespace ZPLRender.Test;

[TestClass]
public sealed class FieldHexTests
{
    [TestMethod]
    public void DefaultFieldHexIndicatorDecodesHexBytes()
    {
        var encoded = Render("^XA^FO5,5^A0N,10,6^FH_^FD_41B^FS^XZ");
        var plain = Render("^XA^FO5,5^A0N,10,6^FDAB^FS^XZ");

        AssertSame(plain, encoded);
    }

    [TestMethod]
    public void CustomIndicatorDecodesOnceForTheNextField()
    {
        var encoded = Render("^XA^FO5,5^A0N,10,6^FH#^FD#41^FS^FO20,5^FD_41^FS^XZ");
        var plain = Render("^XA^FO5,5^A0N,10,6^FDA^FS^FO20,5^FD_41^FS^XZ");

        AssertSame(plain, encoded);
    }

    private static MonoBitmap Render(string zpl) => new ZPL2Bitmap().Render(zpl, 80, 30);

    private static void AssertSame(MonoBitmap expected, MonoBitmap actual)
    {
        for (int y = 0; y < expected.Height; y++)
        {
            for (int x = 0; x < expected.Width; x++)
            {
                Assert.AreEqual(expected[x, y], actual[x, y], $"Pixel {x},{y}");
            }
        }
    }
}
