namespace ZPLRender.Test
{
    [TestClass]
    public sealed class QRCodeTests
    {
        [TestMethod]
        public void QRCodeDrawsFinderPatternsAndScalesModules()
        {
            ZPL2Bitmap renderer = new();

            var bitmap = renderer.Render("^XA^FO1,2^BQN,2,2^FDMA,HELLO WORLD^FS^XZ", 50, 50);

            Assert.IsFalse(renderer.AnyErrors, string.Join(',', renderer.Errors));
            Assert.IsTrue(bitmap.GetPixelBool(1, 2));
            Assert.IsFalse(bitmap.GetPixelBool(3, 4));
            Assert.IsTrue(bitmap.GetPixelBool(7, 8));
            Assert.IsTrue(bitmap.GetPixelBool(41, 2));
            Assert.IsTrue(bitmap.GetPixelBool(1, 42));
            Assert.IsFalse(bitmap.GetPixelBool(43, 2));
        }

        [TestMethod]
        public void QRCodeSupportsAutomaticByteModeAndRotatedOrientation()
        {
            ZPL2Bitmap normalRenderer = new();
            ZPL2Bitmap rotatedRenderer = new();
            const string data = "^FDMA,lower-case qr payload^FS";

            var normal = normalRenderer.Render($"^XA^BQN,2,1^FO0,0{data}^XZ", 30, 30);
            var rotated = rotatedRenderer.Render($"^XA^BQR,2,1^FO0,0{data}^XZ", 30, 30);

            Assert.IsFalse(normalRenderer.AnyErrors, string.Join(',', normalRenderer.Errors));
            Assert.IsFalse(rotatedRenderer.AnyErrors, string.Join(',', rotatedRenderer.Errors));
            for (int y = 0; y < 25; y++)
            {
                for (int x = 0; x < 25; x++)
                {
                    Assert.AreEqual(normal.GetPixelBool(x, y), rotated.GetPixelBool(24 - y, x));
                }
            }
        }

        [TestMethod]
        public void QRCodeSelectsALargerSymbolForLongData()
        {
            ZPL2Bitmap renderer = new();

            var bitmap = renderer.Render($"^XA^BQN,2,1^FDMA,{new string('a', 200)}^FS^XZ", 60, 60);

            Assert.IsFalse(renderer.AnyErrors, string.Join(',', renderer.Errors));
            Assert.IsTrue(bitmap.GetPixelBool(56, 0));
            Assert.IsTrue(bitmap.GetPixelBool(0, 56));
            Assert.IsFalse(bitmap.GetPixelBool(57, 0));
        }

        [TestMethod]
        public void QRCodeRejectsUnsupportedModelAndMalformedFieldData()
        {
            ZPL2Bitmap commandRenderer = new();
            commandRenderer.Render("^XA^BQN,1,3^FDMA,A^FS^XZ", 30, 30);
            Assert.IsTrue(commandRenderer.AnyErrors);
            CollectionAssert.Contains(commandRenderer.Errors.ToArray(), "Invalid ^BQ command: ^BQN,1,3");

            ZPL2Bitmap dataRenderer = new();
            dataRenderer.Render("^XA^BQN,2,3^FDhello^FS^XZ", 30, 30);
            Assert.IsTrue(dataRenderer.AnyErrors);
            CollectionAssert.Contains(dataRenderer.Errors.ToArray(),
                "Invalid ^FD barcode data: QR data must start with an error-correction level and mode, such as MA,.");
        }
    }
}
