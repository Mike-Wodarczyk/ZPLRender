namespace ZPLRender.Test
{
    [TestClass]
    public sealed class EAN13BarcodeTests
    {
        [TestMethod]
        public void EAN13RendersExpectedGuardAndDigitPatterns()
        {
            ZPL2Bitmap renderer = new();

            var bitmap = renderer.Render("^XA^FO3,4^BEN,6,N,N^FD4006381333931^FS^XZ", 240, 30);

            Assert.IsFalse(renderer.AnyErrors, string.Join(',', renderer.Errors));
            Assert.IsTrue(bitmap.GetPixelBool(21, 4));
            Assert.IsFalse(bitmap.GetPixelBool(23, 4));
            Assert.IsFalse(bitmap.GetPixelBool(27, 4));
            Assert.IsTrue(bitmap.GetPixelBool(33, 4));
            Assert.IsFalse(bitmap.GetPixelBool(111, 4));
            Assert.IsTrue(bitmap.GetPixelBool(113, 4));
            Assert.IsTrue(bitmap.GetPixelBool(117, 4));
            Assert.IsFalse(bitmap.GetPixelBool(21, 20));
        }

        [TestMethod]
        public void EAN13PrintsInterpretationAndSupportsRotatedOrientation()
        {
            ZPL2Bitmap renderer = new();
            ZPL2Bitmap rotatedRenderer = new();

            var bitmap = renderer.Render("^XA^FO3,4^BEN,6,Y,Y^FD400638133393^FS^XZ", 240, 60);
            ZPL2Bitmap noInterpretationRenderer = new();
            var withoutInterpretation = noInterpretationRenderer.Render(
                "^XA^FO3,4^BEN,6,N,N^FD4006381333931^FS^XZ", 240, 60);
            var rotated = rotatedRenderer.Render("^XA^FO3,4^BER,6,N,N^FD4006381333931^FS^XZ", 40, 240);

            Assert.IsFalse(renderer.AnyErrors, string.Join(',', renderer.Errors));
            Assert.IsFalse(noInterpretationRenderer.AnyErrors, string.Join(',', noInterpretationRenderer.Errors));
            Assert.IsFalse(rotatedRenderer.AnyErrors, string.Join(',', rotatedRenderer.Errors));
            Assert.IsTrue(bitmap.CountSetBits() > withoutInterpretation.CountSetBits());
            Assert.IsTrue(rotated.GetPixelBool(3, 22));
            Assert.IsFalse(rotated.GetPixelBool(3, 24));
        }

        [TestMethod]
        public void EAN13RejectsInvalidDataAndCommandOptions()
        {
            ZPL2Bitmap renderer = new();

            renderer.Render("^XA^BEN,6,N,N^FD4006381333932^FS^XZ", 240, 30);
            Assert.IsTrue(renderer.AnyErrors);
            CollectionAssert.Contains(renderer.Errors.ToArray(),
                "Invalid ^FD barcode data: The EAN-13 check digit is invalid. (Parameter 'data')");

            renderer.Render("^XA^BEQ,6,N,N^FD4006381333931^FS^XZ", 240, 30);
            Assert.IsTrue(renderer.AnyErrors);
            CollectionAssert.Contains(renderer.Errors.ToArray(), "Invalid ^BE command: ^BEQ,6,N,N");
        }
    }
}
