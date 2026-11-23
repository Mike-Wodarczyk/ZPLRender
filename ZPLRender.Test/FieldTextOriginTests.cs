using MonochromeBitmap;

namespace ZPLRender.Test;

[TestClass]
public sealed class FieldTextOriginTests
{
    [TestMethod]
    [DataRow('N', 0, -7)]
    [DataRow('R', -7, 0)]
    [DataRow('I', 0, -7)]
    [DataRow('B', 7, 0)]
    public void FieldTextOriginUsesFontBaselineForEachOrientation(char orientation, int offsetX, int offsetY)
    {
        MonoBitmap fieldOrigin = Render($"^XA^FO40,40^A0{orientation},10,6^FDA^FS^XZ");
        MonoBitmap textOrigin = Render($"^XA^FT40,40^A0{orientation},10,6^FDA^FS^XZ");

        AssertTranslated(fieldOrigin, textOrigin, orientation, offsetX, offsetY);
    }

    [TestMethod]
    public void FieldOriginResetsTextOriginToTopAfterFieldTextOrigin()
    {
        MonoBitmap afterFieldTextOrigin = Render("^XA^FT150,150^A0N,10,6^FDA^FS^FO40,40^A0N,10,6^FDA^FS^XZ");
        MonoBitmap fieldOrigin = Render("^XA^FO40,40^A0N,10,6^FDA^FS^XZ");

        AssertTranslated(fieldOrigin, afterFieldTextOrigin, 'N', 0, 0);
    }

    private static void AssertTranslated(MonoBitmap source, MonoBitmap target, char orientation, int offsetX, int offsetY)
    {
        for (int y = 0; y < target.Height; y++)
        {
            for (int x = 0; x < target.Width; x++)
            {
                int sourceX = x - offsetX;
                int sourceY = y - offsetY;
                bool expected = sourceX >= 0 && sourceX < source.Width &&
                    sourceY >= 0 && sourceY < source.Height && source[sourceX, sourceY];
                Assert.AreEqual(expected, target[x, y], $"Pixel {x},{y} for orientation {orientation}");
            }
        }
    }

    private static MonoBitmap Render(string zpl) => new ZPL2Bitmap().Render(zpl, 100, 100);
}
