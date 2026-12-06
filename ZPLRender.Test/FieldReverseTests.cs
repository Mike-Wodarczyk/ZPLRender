using MonochromeBitmap;

namespace ZPLRender.Test;

[TestClass]
public sealed class FieldReverseTests
{
    private static MonoBitmap Render(string zpl) => new ZPL2Bitmap().Render(zpl, 812, 1218);

    [TestMethod]
    public void ReverseGraphicBoxFlipsExistingBits()
    {
        var bmp = Render("^XA^FO0,0^GB20,20,20^FS^FO10,10^FR^GB20,20,20^FS^XZ");

        var manual = MonoBitmap.ReadBmpFromFile(@"CompareImages\ReverseGraphicBoxFlipsExistingBits.bmp");      
        if (!string.IsNullOrEmpty(TestSettings.ImageOutputPath))
        {
            bmp.SavePng(Path.Combine(TestSettings.ImageOutputPath, "ReverseGraphicBoxFlipsExistingBits_bmp.png"));
            manual.SavePng(Path.Combine(TestSettings.ImageOutputPath, "ReverseGraphicBoxFlipsExistingBits_manual.png"));
        }
        TestHelpers.AssertSame(manual, bmp);

        Assert.IsTrue(bmp[5, 5]);
        Assert.IsFalse(bmp[15, 15]);
        Assert.IsTrue(bmp[25, 25]);
        Assert.IsFalse(bmp[5, 25]);
    }

    [TestMethod]
    public void ReverseIsClearedByFieldSeparator()
    {
        var bmp = Render("^XA^FO0,0^GB20,20,20^FS^FO10,10^FR^GB5,5,5^FS^FO10,10^GB20,20,20^FS^XZ");
        Assert.IsTrue(bmp[15, 15]);
    }
    
    [TestMethod]
    public void ReverseTextFlipsExistingBits()
    {
        var plain = Render("^XA^FO5,5^A0N,20,12^FDAB^FS^XZ");
        var reversed = Render("^XA^FO0,0^GB60,40,40^FS^FO5,5^FR^A0N,20,12^FDAB^FS^XZ");
        for (int y = 0; y < 40; y++)
            for (int x = 0; x < 60; x++)
                Assert.AreEqual(!plain[x, y], reversed[x, y], $"Pixel {x},{y}");
    }
}
