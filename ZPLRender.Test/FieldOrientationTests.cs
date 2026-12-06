using MonochromeBitmap;

namespace ZPLRender.Test;

[TestClass]
public sealed class FieldOrientationTests
{
    private static MonoBitmap Render(string zpl, int w = 120, int h = 80) => new ZPL2Bitmap().Render(zpl, w, h);

    private static void AssertSame(MonoBitmap expected, MonoBitmap actual)
    {
        for (int y = 0; y < expected.Height; y++)
            for (int x = 0; x < expected.Width; x++)
                Assert.AreEqual(expected[x, y], actual[x, y], $"Pixel {x},{y}");
    }

    [TestMethod]
    public void FieldOrientationSetsDefaultTextOrientationUntilChanged()
    {
        var fieldDefaults = Render("^XA^FWR^FO5,5^A0,10,6^FDAB^FS^FWN^FO40,5^A0,10,6^FDAB^FS^XZ");
        var explicitOrientations = Render("^XA^FO5,5^A0R,10,6^FDAB^FS^FO40,5^A0N,10,6^FDAB^FS^XZ");

        if (!string.IsNullOrEmpty(TestSettings.ImageOutputPath))
        {
            fieldDefaults.SavePng(System.IO.Path.Combine(TestSettings.ImageOutputPath,   nameof(FieldOrientationSetsDefaultTextOrientationUntilChanged) + "_FieldDefault.png"));
            explicitOrientations.SavePng(System.IO.Path.Combine(TestSettings.ImageOutputPath,  nameof(FieldOrientationSetsDefaultTextOrientationUntilChanged) + "_ExplicitOrientation.png"));
        }

        AssertSame(explicitOrientations, fieldDefaults);
    }

    [TestMethod]
    public void ExplicitFieldOrientationOverridesFieldDefault()
    {
        var fieldDefault = Render("^XA^FWR^FO5,5^A0N,10,6^FDAB^FS^XZ");
        var explicitNormal = Render("^XA^FO5,5^A0N,10,6^FDAB^FS^XZ");

        AssertSame(explicitNormal, fieldDefault);
    }

    [TestMethod]
    public void FieldOrientationIsDefaultForBarcodeCommands()
    {
        var fieldDefault = Render("^XA^FWB^FO5,5^BC,,N,N^FD123^FS^XZ");
        var explicitOrientation = Render("^XA^FO5,5^BCB,10,N,N^FD123^FS^XZ");

        AssertSame(explicitOrientation, fieldDefault);
    }

    [TestMethod]
    public void FieldOrientationRotatesGraphicFields()
    {
        var fieldDefault = Render("^XA^FWB^FO5,5^GB20,10,2^FS^XZ");
        var explicitOrientation = Render("^XA^FO5,5^GB10,20,2^FS^XZ");

        if (!string.IsNullOrEmpty(TestSettings.ImageOutputPath))
        {
            fieldDefault.SavePng(System.IO.Path.Combine(TestSettings.ImageOutputPath, "FieldOrientationRotatesGraphicFields_FieldDefault.png"));
            explicitOrientation.SavePng(System.IO.Path.Combine(TestSettings.ImageOutputPath, "FieldOrientationRotatesGraphicFields_ExplicitOrientation.png"));
        }

        AssertSame(explicitOrientation, fieldDefault);
    }

    [TestMethod]
    public void FieldOrientationIgnoredByInlineGraphics()
    {
        var result = Render("^XA^FWB^FO25,25^GFA,2,1,2,80F0^FS^XZ",50,50);
        // 80F0 hex = bits 1000 0000 1111 0000
        // FWB is ignored, so the 1 bit is at (25,22) and the F bits start at at (33,25) and go to the right
        MonoBitmap expected = new(50, 50);
        expected.SetPixel(25, 25);
        expected.SetPixel(33, 25);
        expected.SetPixel(34, 25);
        expected.SetPixel(35, 25);
        expected.SetPixel(36, 25);

     
        TestHelpers.AssertSame(result, expected,  "FieldOrientationIgnoredByInlineGraphics");
    }

    [TestMethod]
    public void InvalidFieldOrientationIsReported()
    {
        ZPL2Bitmap renderer = new();

        renderer.Render("^XA^FWX^XZ", 20, 20);

        Assert.IsTrue(renderer.AnyErrors);
    }
}
