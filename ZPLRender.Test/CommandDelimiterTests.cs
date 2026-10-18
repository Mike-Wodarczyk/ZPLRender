namespace ZPLRender.Test;

[TestClass]
public sealed class CommandDelimiterTests
{
    [TestMethod]
    public void DelimiterCanBeChangedAndRestored()
    {
        ZPL2Bitmap renderer = new();

        var bitmap = renderer.Render(
            "^XA^CD;^FO2;2^GB3;3;1^FS^CD,^FO6,6^GB2,2,1^FS^XZ",
            10,
            10);

        Assert.IsFalse(renderer.AnyErrors, string.Join(',', renderer.Errors));
        Assert.IsTrue(bitmap.GetPixelBool(2, 2));
        Assert.IsTrue(bitmap.GetPixelBool(6, 6));
    }
}
