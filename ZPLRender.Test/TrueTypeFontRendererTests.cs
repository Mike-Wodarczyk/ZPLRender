using MonochromeBitmap;
using System.Runtime.Versioning;
using ZPLRender;

namespace ZPLRender.Test;

[TestClass]
public sealed class TrueTypeFontRendererTests
{
    [TestMethod]
    [SupportedOSPlatform("windows")]
    public void RenderRejectsNonPositiveFontSize()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => TrueTypeFontRenderer.Render("A", "missing.ttf", 0));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [SupportedOSPlatform("windows")]
    public void RenderProducesMonochromeBitmapFromTrueTypeFont()
    {
        string fontFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Fonts),
            "arial.ttf");

        MonoBitmap bitmap = TrueTypeFontRenderer.Render("Hello", fontFilePath, 12);

        Assert.IsTrue(bitmap.Width > 0);
        Assert.IsTrue(bitmap.Height > 0);
        Assert.IsTrue(bitmap.CountSetBits() > 0);
    }
}
