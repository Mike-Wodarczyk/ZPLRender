using MonochromeBitmap;
using ZPLRender;

namespace ZPLRender.Test;

[TestClass]
public sealed class TrueTypeFontRendererTests
{
    [TestMethod]
    public void RenderRejectsNonPositiveFontSize()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => TrueTypeFontRenderer.Render("A", "missing.ttf", 0));
    }

    [TestMethod]
    public void RenderProducesMonochromeBitmapFromTrueTypeFont()
    {
        string? fontFilePath = GetAvailableFontPath();
        if (fontFilePath is null)
        {
            Assert.Inconclusive("No test TrueType font is installed.");
        }

        MonoBitmap bitmap = TrueTypeFontRenderer.Render("Hello", fontFilePath!, 12);

        Assert.IsTrue(bitmap.Width > 0);
        Assert.IsTrue(bitmap.Height > 0);
        Assert.IsTrue(bitmap.CountSetBits() > 0);

        MonoBitmap larger = TrueTypeFontRenderer.Render("Hello", fontFilePath!, 24);
        Assert.IsTrue(larger.Width > bitmap.Width);
        Assert.IsTrue(larger.Height > bitmap.Height);

        MonoBitmap multiline = TrueTypeFontRenderer.Render("Hello\nHello", fontFilePath!, 12);
        Assert.IsTrue(multiline.Height > bitmap.Height);
    }

    private static string? GetAvailableFontPath()
    {
        string[] candidates =
        [
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arial.ttf"),
            "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
            "/usr/share/fonts/truetype/liberation2/LiberationSans-Regular.ttf",
            "/System/Library/Fonts/Supplemental/Arial.ttf",
            "/Library/Fonts/Arial.ttf"
        ];

        return candidates.FirstOrDefault(File.Exists);
    }
}
