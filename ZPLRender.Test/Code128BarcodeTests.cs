namespace ZPLRender.Test
{
    [TestClass]
    public sealed class Code128BarcodeTests
    {
        [TestMethod]
        public void Code128DrawsExpectedCodeBPatternAndChecksum()
        {
            ZPL2Bitmap renderer = new();

            var bitmap = renderer.Render("^XA^FO5,2^BCN,4^FDA^FS^XZ", 110, 10);

            Assert.IsFalse(renderer.AnyErrors, string.Join(',', renderer.Errors));
            Assert.IsTrue(bitmap.GetPixelBool(5, 2));
            Assert.IsFalse(bitmap.GetPixelBool(9, 2));
            Assert.IsTrue(bitmap.GetPixelBool(11, 2));
            Assert.IsFalse(bitmap.GetPixelBool(13, 2));
            Assert.IsTrue(bitmap.GetPixelBool(17, 2));
            Assert.IsTrue(bitmap.GetPixelBool(96, 2));
            Assert.IsFalse(bitmap.GetPixelBool(97, 2));
            Assert.IsFalse(bitmap.GetPixelBool(5, 6));
        }

        [TestMethod]
        public void Code128UsesCodeCForDigitRunsAndPreservesDataSpaces()
        {
            ZPL2Bitmap renderer = new();

            var digits = renderer.Render("^XA^BCN,2^FD1234^FS^XZ", 120, 2);
            var spaced = renderer.Render("^XA^BCN,2^FDA A^FS^XZ", 140, 2);

            Assert.IsFalse(renderer.AnyErrors, string.Join(',', renderer.Errors));
            Assert.IsTrue(digits.GetPixelBool(113, 0));
            Assert.IsFalse(digits.GetPixelBool(114, 0));
            Assert.IsTrue(spaced.GetPixelBool(135, 0));
            Assert.IsFalse(spaced.GetPixelBool(136, 0));
        }
    }
}
