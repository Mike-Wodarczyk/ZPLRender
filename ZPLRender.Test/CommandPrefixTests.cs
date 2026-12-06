namespace ZPLRender.Test;

[TestClass]
public sealed class CommandPrefixTests
{
    [TestMethod]
    public void CommandPrefixCanBeChangedAndRestored()
    {
        ZPL2Bitmap renderer = new();

        var bitmap = renderer.Render(
            "^CC! !FO2,2 !GB3,3,1 !FS ~CC^ ^FO6,6 ^GB2,2,1 ^FS ^XZ",
            10,
            10);

        if (!string.IsNullOrEmpty(TestSettings.ImageOutputPath))
            bitmap.SavePng(Path.Combine(TestSettings.ImageOutputPath, @"CommandPrefixCanBeChangedAndRestored.png"));

        Assert.IsFalse(renderer.AnyErrors, string.Join(',', renderer.Errors));
        Assert.IsTrue(bitmap.GetPixelBool(2, 2));
        Assert.IsTrue(bitmap.GetPixelBool(6, 6));
    }

    [TestMethod]
    public void ControlPrefixCanBeChangedAndRestored()
    {
        ZPL2Bitmap renderer = new();

        var bitmap = renderer.Render(
            "^CT` `CT~ ^FO4,4 ^GB2,2,1 ^FS ^XZ",
            10,
            10);

        Assert.IsFalse(renderer.AnyErrors, string.Join(',', renderer.Errors));
        Assert.IsTrue(bitmap.GetPixelBool(4, 4));
    }
}
