namespace ZPLRender.Test
{
    [TestClass]
    public sealed class Interleaved2of5BarcodeTests
    {
        [TestMethod]
        public void Interleaved2of5DrawsInterleavedBarsUsingByWidths()
        {
            ZPL2Bitmap renderer = new();

            var bitmap = renderer.Render("^XA^FO3,1^BY2,3,6^B2N,4,N,N,N^FD12^FS^XZ", 100, 10);

            Assert.IsFalse(renderer.AnyErrors, string.Join(',', renderer.Errors));
            Assert.IsTrue(bitmap.GetPixelBool(23, 1));
            Assert.IsTrue(bitmap.GetPixelBool(28, 1));
            Assert.IsFalse(bitmap.GetPixelBool(29, 1));
            Assert.IsTrue(bitmap.GetPixelBool(39, 1));
            Assert.IsFalse(bitmap.GetPixelBool(41, 1));
            Assert.IsTrue(bitmap.GetPixelBool(47, 1));
            Assert.IsFalse(bitmap.GetPixelBool(49, 1));
            Assert.IsFalse(bitmap.GetPixelBool(41, 5));
            Assert.IsFalse(bitmap.GetPixelBool(22, 1));
        }

        [TestMethod]
        public void Interleaved2of5AddsCheckDigitSupportsRotationAndInterpretation()
        {
            ZPL2Bitmap renderer = new();
            ZPL2Bitmap noCheckRenderer = new();
            ZPL2Bitmap explicitCheckDigitRenderer = new();
            ZPL2Bitmap rotatedRenderer = new();

            var withCheckDigit = renderer.Render("^XA^FO2,2^B2N,5,N,N,Y^FD123^FS^XZ", 160, 20);
            var withoutCheckDigit = noCheckRenderer.Render("^XA^FO2,2^B2N,5,N,N,N^FD123^FS^XZ", 160, 20);
            var explicitCheckDigit = explicitCheckDigitRenderer.Render(
                "^XA^FO2,2^B2N,5,N,N,N^FD1236^FS^XZ", 160, 20);
            var rotated = rotatedRenderer.Render("^XA^FO2,2^B2R,5,Y,N,N^FD12^FS^XZ", 30, 180);

            Assert.IsFalse(renderer.AnyErrors, string.Join(',', renderer.Errors));
            Assert.IsFalse(noCheckRenderer.AnyErrors, string.Join(',', noCheckRenderer.Errors));
            Assert.IsFalse(explicitCheckDigitRenderer.AnyErrors, string.Join(',', explicitCheckDigitRenderer.Errors));
            Assert.IsFalse(rotatedRenderer.AnyErrors, string.Join(',', rotatedRenderer.Errors));
            var difference = withCheckDigit.Clone();
            difference.Xor(withoutCheckDigit);
            Assert.IsTrue(difference.CountSetBits() > 0);
            difference = withCheckDigit.Clone();
            difference.Xor(explicitCheckDigit);
            Assert.AreEqual(0, difference.CountSetBits());
            Assert.IsTrue(rotated.CountSetBits() > 0);
        }

        [TestMethod]
        public void Interleaved2of5RejectsInvalidDataAndOptions()
        {
            ZPL2Bitmap renderer = new();

            renderer.Render("^XA^B2N,4,N,N,N^FD12A4^FS^XZ", 100, 20);
            Assert.IsTrue(renderer.AnyErrors);
            CollectionAssert.Contains(renderer.Errors.ToArray(),
                "Invalid ^FD barcode data: Interleaved 2 of 5 data must contain digits. (Parameter 'data')");

            renderer.Render("^XA^B2Q,4,N,N,N^FD1234^FS^XZ", 100, 20);
            CollectionAssert.Contains(renderer.Errors.ToArray(), "Invalid ^B2 command: ^B2Q,4,N,N,N");
        }
    }
}
