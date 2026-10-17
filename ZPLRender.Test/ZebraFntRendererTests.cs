using MonochromeBitmap;
using ZPLRender;

namespace ZPLRender.Test;

[TestClass]
public sealed class ZebraFntRendererTests
{
    private const string Fnt = "~DBR:T.FNT,N,4,4,3,3,2,(c)#0041.4.4.0.0.5.F090F090#0042.2.2.0.1.3.C0C0";

    [TestMethod]
    public void RendersGlyphsWithSpacing()
    {
        MonoBitmap b = ZebraFntRenderer.RenderFromContent("AB", Fnt);
        Assert.AreEqual(4, b.Height);
        Assert.AreEqual(8, b.Width);
        Assert.IsTrue(b.GetPixelBool(0, 0));
        Assert.IsFalse(b.GetPixelBool(1, 1));
        Assert.IsTrue(b.GetPixelBool(5, 1));
        Assert.AreEqual(16, b.CountSetBits());
    }

    [TestMethod]
    public void ExtraSpacingWidensBitmap()
    {
        Assert.AreEqual(10, ZebraFntRenderer.RenderFromContent("AB", Fnt, 2).Width);
    }

    [TestMethod]
    public void MissingCharacterThrows()
    {
        Assert.Throws<ArgumentException>(() => ZebraFntRenderer.RenderFromContent("Z", Fnt));
    }
}
