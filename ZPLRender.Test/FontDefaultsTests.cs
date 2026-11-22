using MonochromeBitmap;

namespace ZPLRender.Test;

[TestClass]
public sealed class FontDefaultsTests
{
    private static MonoBitmap Render(string zpl)
    {
        ZPL2Bitmap renderer = new();
        MonoBitmap bitmap = renderer.Render(zpl, 200, 120);
        Assert.IsFalse(renderer.AnyErrors, string.Join(',', renderer.Errors));
        return bitmap;
    }

    private static void AssertSame(MonoBitmap expected, MonoBitmap actual)
    {
        bool hasPixels = false;
        for (int y = 0; y < expected.Height; y++)
            for (int x = 0; x < expected.Width; x++)
            {
                Assert.AreEqual(expected[x, y], actual[x, y], $"Pixel {x},{y}");
                hasPixels |= expected.GetPixelBool(x, y);
            }
        Assert.IsTrue(hasPixels);
    }

    [TestMethod]
    [DataRow("1")]
    [DataRow("2")]
    [DataRow("3")]
    [DataRow("4")]
    [DataRow("5")]
    [DataRow("6")]
    [DataRow("7")]
    [DataRow("8")]
    [DataRow("9")]
    public void NumberedFontsFallbackToFontZero(string font)
    {
        AssertSame(Render("^XA^FT10,40^A0N,12^FDABC^FS^XZ"),
            Render($"^XA^FT10,40^A{font}^FDABC^FS^XZ"));
        AssertSame(Render("^XA^FT10,40^A0N,24,16^FDABC^FS^XZ"),
            Render($"^XA^FT10,40^A{font}N,24,16^FDABC^FS^XZ"));
        AssertSame(Render("^XA^CF0,24,16^FT10,40^FDABC^FS^XZ"),
            Render($"^XA^CF{font},24,16^FT10,40^FDABC^FS^XZ"));
    }

    [TestMethod]
    [DataRow("^CF0,24", "^A0N,24")]
    [DataRow("^CF0,,20", "^A0N,0,20")]
    [DataRow("^CF0,24,20", "^A0N,24,20")]
    [DataRow("^CF1", "^A0N,12")]
    [DataRow("^CF", "^AAN,9,5")]
    [DataRow("^CF,18", "^AAN,18")]
    public void DefaultFontMatchesExplicitFont(string defaultCommand, string explicitCommand)
    {
        AssertSame(Render($"^XA^FT10,50{explicitCommand}^FDABC^FS^XZ"),
            Render($"^XA{defaultCommand}^FT10,50^FDABC^FS^XZ"));
    }

    [TestMethod]
    public void EmptyFontWidthScalesProportionally()
    {
        AssertSame(Render("^XA^FT10,50^A0N,24^FDABC^FS^XZ"),
            Render("^XA^FT10,50^A0N,24,^FDABC^FS^XZ"));
        AssertSame(Render("^XA^FT10,50^A0N,0,20^FDABC^FS^XZ"),
            Render("^XA^FT10,50^A0N,,20^FDABC^FS^XZ"));
    }

    [TestMethod]
    public void DefaultBitmapFontIsDrawnAboveTextBaseline()
    {
        MonoBitmap bitmap = Render("^XA^FT10,50^FDA^FS^XZ");
        Assert.IsTrue(Enumerable.Range(0, bitmap.Width).Any(x =>
            Enumerable.Range(41, 9).Any(y => bitmap.GetPixelBool(x, y))));
        Assert.IsFalse(Enumerable.Range(0, bitmap.Width).Any(x =>
            Enumerable.Range(50, 9).Any(y => bitmap.GetPixelBool(x, y))));
    }

    [TestMethod]
    public void BitmapDefaultFontIsMagnified()
    {
        MonoBitmap normal = Render("^XA^CFA,9,5^FT10,60^FDA^FS^XZ");
        MonoBitmap enlarged = Render("^XA^CFA,18,10^FT10,60^FDA^FS^XZ");
        Assert.IsGreaterThan(normal.CountSetBits(), enlarged.CountSetBits());
    }

    [TestMethod]
    public void InvalidDefaultsDoNotReplacePreviousDefaults()
    {
        ZPL2Bitmap renderer = new();
        MonoBitmap bitmap = renderer.Render("^XA^CF0,24,16^CF0,invalid^FT10,50^FDABC^FS^XZ", 200, 120);
        CollectionAssert.Contains(renderer.Errors.ToArray(), "Invalid ^CF command: ^CF0,invalid");
        AssertSame(Render("^XA^FT10,50^A0N,24,16^FDABC^FS^XZ"), bitmap);
    }

    [TestMethod]
    public void DefaultsResumeAfterFieldOverridesAndBarcode()
    {
        AssertSame(
            Render("^XA^FT10,40^A0N,24,16^FDA^FS^FT60,40^A0N,12,8^FDB^FS^FT100,40^A0N,24,16^FDC^FS^XZ"),
            Render("^XA^CF0,24,16^FT10,40^FDA^FS^FT60,40^A0N,12,8^FDB^FS^FT100,40^FDC^FS^XZ"));
        AssertSame(
            Render("^XA^FO5,5^BCN,20,N,N^FD123^FS^FT10,80^A0N,24,16^FDABC^FS^XZ"),
            Render("^XA^CF0,24,16^FO5,5^BCN,20,N,N^FD123^FS^FT10,80^FDABC^FS^XZ"));
    }

    [TestMethod]
    public void DefaultOrientationFollowsFieldOrientation()
    {
        AssertSame(Render("^XA^FT50,50^A0R,24,16^FDAB^FS^XZ"),
            Render("^XA^CF0,24,16^FWR^FT50,50^FDAB^FS^XZ"));
    }

    [TestMethod]
    public void DefaultsPersistAcrossLabelsAndRenderCalls()
    {
        ZPL2Bitmap renderer = new();
        renderer.Render("^XA^CF0,24,16^XZ", 200, 120);
        var actual = renderer.Render("^XA^FT10,50^FDABC^FS^XZ", 200, 120);
        Assert.IsFalse(renderer.AnyErrors, string.Join(',', renderer.Errors));
        AssertSame(Render("^XA^FT10,50^A0N,24,16^FDABC^FS^XZ"), actual);
    }

    [TestMethod]
    [DataRow("^CF0,-1")]
    [DataRow("^CF0,32001")]
    [DataRow("^CF0,abc")]
    [DataRow("^CF00,12")]
    [DataRow("^CF0,12,12,1")]
    public void InvalidDefaultsAreReported(string command)
    {
        ZPL2Bitmap renderer = new();
        renderer.Render($"^XA{command}^XZ", 20, 20);
        CollectionAssert.Contains(renderer.Errors.ToArray(), $"Invalid ^CF command: {command}");
    }

    [TestMethod]
    public void DefaultsUseChangedDelimiterAndPrefix()
    {
        AssertSame(Render("^XA^FT10,50^A0N,24,16^FDABC^FS^XZ"),
            Render("^XA^CD;^FT10;50^CC!!CF0;24;16!FDABC!FS!XZ"));
    }
}
