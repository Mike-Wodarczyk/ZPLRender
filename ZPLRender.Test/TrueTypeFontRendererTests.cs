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

        Assert.IsGreaterThan(0, bitmap.Width);
        Assert.IsGreaterThan(0, bitmap.Height);
        Assert.IsGreaterThan(0, bitmap.CountSetBits());

        MonoBitmap larger = TrueTypeFontRenderer.Render("Hello", fontFilePath!, 24);
        Assert.IsGreaterThan(bitmap.Width, larger.Width);
        Assert.IsGreaterThan(bitmap.Height, larger.Height);

        MonoBitmap multiline = TrueTypeFontRenderer.Render("Hello\nHello", fontFilePath!, 12);
        Assert.IsGreaterThan(bitmap.Height, multiline.Height);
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
        Assert.IsGreaterThan(0, roundedGlyph.CountSetBits());
        Assert.IsFalse(roundedGlyph.GetPixelBool(roundedGlyph.Width / 2, roundedGlyph.Height / 2));

        MonoBitmap plainGlyph = TrueTypeFontRenderer.Render("e", fontFilePath!, 24);
        MonoBitmap accentedGlyph = TrueTypeFontRenderer.Render("é", fontFilePath!, 24);
        Assert.IsGreaterThan(plainGlyph.CountSetBits(), accentedGlyph.CountSetBits());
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

    [TestMethod]
    public void ZeroWidthFieldBlockPreservesUnblockedRendering()
    {
        string font = GetRequiredFontPath();
        AssertBitmapsEqual(
            TrueTypeFontRenderer.Render("AB\nCD", font, 12),
            TrueTypeFontRenderer.Render("AB\nCD", font, 12, new FieldBlock(0, 1, 0, 'L', 0)));
    }

    [TestMethod]
    public void InvalidFieldBlockIsRejected()
    {
        string font = GetRequiredFontPath();
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            TrueTypeFontRenderer.Render("AB", font, 12, new FieldBlock(20, 0, 0, 'L', 0)));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            TrueTypeFontRenderer.Render("AB", font, 12, new FieldBlock(20, 1, 0, 'X', 0)));
    }

    [TestMethod]
    public void FieldBlockWrapsWordsAndHonorsExplicitBreaksAndMaxLines()
    {
        string font = GetRequiredFontPath();
        int width = TrueTypeFontRenderer.Render("AB CD", font, 12).Width;
        FieldBlock block = new(width, 2, 0, 'L', 0);

        MonoBitmap wrapped = TrueTypeFontRenderer.Render("AB CD EF GH", font, 12, block);
        MonoBitmap explicitLines = TrueTypeFontRenderer.Render("AB CD\\&EF GH\\&ignored", font, 12, block);
        AssertBitmapsEqual(explicitLines, wrapped);
        AssertBitmapsEqual(explicitLines, TrueTypeFontRenderer.Render("AB CD\nEF GH", font, 12, block));
    }

    [TestMethod]
    public void FieldBlockSplitsLongWordsWithoutSplittingUnicodeScalars()
    {
        string font = GetRequiredFontPath();
        int width = TrueTypeFontRenderer.Render("AB", font, 12).Width;
        FieldBlock block = new(width, 4, 0, 'L', 0);
        AssertBitmapsEqual(
            TrueTypeFontRenderer.Render("AB\\&CD", font, 12, block),
            TrueTypeFontRenderer.Render("ABCD", font, 12, block));

        FieldBlock narrow = new(1, 2, 0, 'L', 0);
        AssertBitmapsEqual(
            TrueTypeFontRenderer.Render("😀\\&A", font, 12, narrow),
            TrueTypeFontRenderer.Render("😀A", font, 12, narrow));
    }

    [TestMethod]
    public void FieldBlockAlignsAndIndentsLines()
    {
        string font = GetRequiredFontPath();
        FieldBlock leftBlock = new(120, 2, 0, 'L', 0);
        MonoBitmap left = TrueTypeFontRenderer.Render("AB\\&CD", font, 12, leftBlock);
        MonoBitmap right = TrueTypeFontRenderer.Render("AB\\&CD", font, 12, leftBlock with { Justification = 'R' });
        MonoBitmap center = TrueTypeFontRenderer.Render("AB\\&CD", font, 12, leftBlock with { Justification = 'C' });
        MonoBitmap indented = TrueTypeFontRenderer.Render("AB\\&CD", font, 12, leftBlock with { HangingIndent = 15 });
        int secondLine = TrueTypeFontRenderer.Render("AB", font, 12, leftBlock with { MaxLines = 1 }).Height - 1;

        Assert.IsLessThan(FirstSetX(center, 0, secondLine), FirstSetX(left, 0, secondLine));
        Assert.IsLessThan(FirstSetX(right, 0, secondLine), FirstSetX(center, 0, secondLine));
        Assert.AreEqual(FirstSetX(left, 0, secondLine), FirstSetX(indented, 0, secondLine));
        Assert.AreEqual(FirstSetX(left, secondLine, left.Height) + 15,
            FirstSetX(indented, secondLine, indented.Height));
    }

    [TestMethod]
    public void FieldBlockAppliesLineSpacingAndJustifiesOnlyWrappedLines()
    {
        string font = GetRequiredFontPath();
        int width = TrueTypeFontRenderer.Render("AB CD", font, 12).Width + 4;
        FieldBlock block = new(width, 2, 0, 'L', 0);
        MonoBitmap left = TrueTypeFontRenderer.Render("AB CD EF", font, 12, block);
        MonoBitmap justified = TrueTypeFontRenderer.Render("AB CD EF", font, 12, block with { Justification = 'J' });
        MonoBitmap spaced = TrueTypeFontRenderer.Render("AB CD EF", font, 12, block with { LineSpacing = 5 });
        int secondLine = TrueTypeFontRenderer.Render("AB CD", font, 12, block with { MaxLines = 1 }).Height - 1;

        Assert.AreEqual(left.Height + 5, spaced.Height);
        Assert.Contains(y =>
            Enumerable.Range(0, left.Width).Any(x => left[x, y] != justified[x, y]), Enumerable.Range(0, secondLine));
        for (int y = secondLine; y < left.Height; y++)
            for (int x = 0; x < left.Width; x++)
            {
                Assert.AreEqual(left[x, y], justified[x, y], $"Final line pixel {x},{y}");
                Assert.AreEqual(left[x, y], spaced[x, y + 5], $"Spaced line pixel {x},{y}");
            }
    }

    [TestMethod]
    public void FieldBlockIsAppliedToDownloadedTrueTypeFieldData()
    {
        string font = GetRequiredFontPath();
        byte[] bytes = File.ReadAllBytes(font);
        FieldBlock block = new(80, 2, 3, 'R', 5);
        string zpl = $"^XA~DUF.TTF,{bytes.Length},{Convert.ToHexString(bytes)}^FO10,10^A@N,12,0,F.TTF^FB80,2,3,R,5^FDAB\\&CD^FS^XZ";
        ZPL2Bitmap renderer = new();
        MonoBitmap actual = renderer.Render(zpl, 120, 100);
        Assert.IsFalse(renderer.AnyErrors, string.Join(", ", renderer.Errors));

        MonoBitmap expected = new(120, 100);
        expected.Add(TrueTypeFontRenderer.RenderFromFontBytes("AB\\&CD", bytes, 12, block), 10, 10);
        Assert.IsGreaterThan(0, expected.CountSetBits());
        AssertBitmapsEqual(expected, actual);
    }

    [TestMethod]
    public void FontIdentifierMapsToDownloadedTrueTypeFont()
    {
        string font = GetRequiredFontPath();
        byte[] bytes = File.ReadAllBytes(font);
        string download = $"~DUF.TTF,{bytes.Length},{Convert.ToHexString(bytes)}";
        ZPL2Bitmap renderer = new();

        MonoBitmap mapped = renderer.Render(
            $"^XA{download}^CWF,F.TTF^FO10,10^AFN,12,0^FDAB^FS^XZ",
            120, 100);
        MonoBitmap explicitFont = new ZPL2Bitmap().Render(
            $"^XA{download}^FO10,10^A@N,12,0,F.TTF^FDAB^FS^XZ",
            120, 100);

        Assert.IsFalse(renderer.AnyErrors, string.Join(", ", renderer.Errors));
        AssertBitmapsEqual(explicitFont, mapped);
    }

    private static int FirstSetX(MonoBitmap bitmap, int startY, int endY)
    {
        for (int x = 0; x < bitmap.Width; x++)
            for (int y = startY; y < endY; y++)
                if (bitmap[x, y]) return x;
        Assert.Fail("Expected rendered pixels.");
        return -1;
    }

    private static void AssertBitmapsEqual(MonoBitmap expected, MonoBitmap actual)
    {
        Assert.AreEqual(expected.Width, actual.Width);
        Assert.AreEqual(expected.Height, actual.Height);
        for (int y = 0; y < expected.Height; y++)
            for (int x = 0; x < expected.Width; x++)
                Assert.AreEqual(expected[x, y], actual[x, y], $"Pixel {x},{y}");
    }

    private static string GetRequiredFontPath() => GetAvailableFontPath()
        ?? throw new AssertInconclusiveException("No test TrueType font is installed.");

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
