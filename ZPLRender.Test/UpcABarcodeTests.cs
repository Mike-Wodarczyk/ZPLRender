namespace ZPLRender.Test
{
    [TestClass]
    public sealed class UpcABarcodeTests
    {
        [TestMethod]
        public void UpcARendersGuardAndDigitPatternsWithComputedCheckDigit()
        {
            ZPL2Bitmap renderer = new();

            var bitmap = renderer.Render("^XA^FO3,4^BUN,6,N,N,Y^FD03600029145^FS^XZ", 250, 30);

            if (!string.IsNullOrEmpty(TestSettings.ImageOutputPath))
            bitmap.SavePng(Path.Combine(TestSettings.ImageOutputPath,@"UpcARendersGuardAndDigitPatternsWithComputedCheckDigit.png"));


            Assert.IsFalse(renderer.AnyErrors, string.Join(',', renderer.Errors));
            Assert.IsFalse(bitmap.GetPixelBool(20, 4));
            Assert.IsTrue(bitmap.GetPixelBool(21, 4));
            Assert.IsFalse(bitmap.GetPixelBool(23, 4));
            Assert.IsTrue(bitmap.GetPixelBool(25, 4));
            Assert.IsTrue(bitmap.GetPixelBool(33, 9));
            Assert.IsFalse(bitmap.GetPixelBool(33, 10));
            Assert.IsTrue(bitmap.GetPixelBool(21, 19));
            Assert.IsFalse(bitmap.GetPixelBool(21, 20));
        }

        [TestMethod]
        public void UpcARejectsInvalidCheckDigitAndRendersZebraDigitsWhenRequested()
        {
            ZPL2Bitmap invalidRenderer = new();
            invalidRenderer.Render("^XA^BUN,6,N,N,Y^FD036000291451^FS^XZ", 210, 30);
            Assert.IsTrue(invalidRenderer.AnyErrors);

            ZPL2Bitmap renderer = new();
            var bitmap = renderer.Render("^XA^FO3,4^BUN,6,Y,N,Y^FD03600029145^FS^XZ", 250, 60);
            ZPL2Bitmap withoutCheckDigitRenderer = new();
            var withoutCheckDigit = withoutCheckDigitRenderer.Render(
                "^XA^FO3,4^BUN,6,Y,N,N^FD03600029145^FS^XZ", 250, 60);

            Assert.IsFalse(renderer.AnyErrors, string.Join(',', renderer.Errors));
            Assert.IsFalse(withoutCheckDigitRenderer.AnyErrors, string.Join(',', withoutCheckDigitRenderer.Errors));
            Assert.IsTrue(bitmap.CountSetBits() > withoutCheckDigit.CountSetBits());
            Assert.IsTrue(Enumerable.Range(22, 31)
                .Any(y => Enumerable.Range(0, bitmap.Width).Any(x => bitmap.GetPixelBool(x, y))));
        }
    }
}
