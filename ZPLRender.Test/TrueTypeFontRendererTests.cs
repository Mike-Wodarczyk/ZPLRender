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

    [TestMethod]
    public void RenderPreservesCountersAndCompositeGlyphs()
    {
        string? fontFilePath = GetAvailableFontPath();
        if (fontFilePath is null)
        {
            Assert.Inconclusive("No test TrueType font is installed.");
        }

        MonoBitmap roundedGlyph = TrueTypeFontRenderer.Render("O", fontFilePath!, 24);
        Assert.IsTrue(roundedGlyph.CountSetBits() > 0);
        Assert.IsFalse(roundedGlyph.GetPixelBool(roundedGlyph.Width / 2, roundedGlyph.Height / 2));

        MonoBitmap plainGlyph = TrueTypeFontRenderer.Render("e", fontFilePath!, 24);
        MonoBitmap accentedGlyph = TrueTypeFontRenderer.Render("é", fontFilePath!, 24);
        Assert.IsTrue(accentedGlyph.CountSetBits() > plainGlyph.CountSetBits());
    }

    [TestMethod]
    public void RenderRejectsInvalidFontData()
    {
        string fontFilePath = Path.GetTempFileName();
        try
        {
            File.WriteAllBytes(fontFilePath, [0, 1, 2, 3]);
            Assert.Throws<InvalidDataException>(
                () => TrueTypeFontRenderer.Render("A", fontFilePath, 12));
        }
        finally
        {
            File.Delete(fontFilePath);
        }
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
