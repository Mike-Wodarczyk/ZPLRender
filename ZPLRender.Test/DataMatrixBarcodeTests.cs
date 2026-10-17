namespace ZPLRender.Test
{
    [TestClass]
    public sealed class DataMatrixBarcodeTests
    {
        [TestMethod]
        public void DataMatrixRendersEcc200FinderAndTimingPatterns()
        {
            ZPL2Bitmap renderer = new();

            var bitmap = renderer.Render("^XA^FO2,3^BXN,1,200^FDA^FS^XZ", 20, 20);

            Assert.IsFalse(renderer.AnyErrors, string.Join(',', renderer.Errors));
            for (int y = 3; y < 13; y++)
            {
                Assert.IsTrue(bitmap.GetPixelBool(2, y));
            }
            for (int x = 2; x < 12; x++)
            {
                Assert.IsTrue(bitmap.GetPixelBool(x, 12));
                Assert.AreEqual(x % 2 == 0, bitmap.GetPixelBool(x, 3));
            }
            Assert.IsFalse(bitmap.GetPixelBool(12, 3));
        }

        [TestMethod]
        public void DataMatrixSupportsModuleScalingAndRotatedOrientations()
        {
            ZPL2Bitmap normalRenderer = new();
            ZPL2Bitmap rotatedRenderer = new();

            var normal = normalRenderer.Render("^XA^FO2,3^BXN,2,200^FDA^FS^XZ", 30, 30);
            var rotated = rotatedRenderer.Render("^XA^FO2,3^BXR,2,200^FDA^FS^XZ", 30, 30);

            Assert.IsFalse(normalRenderer.AnyErrors, string.Join(',', normalRenderer.Errors));
            Assert.IsFalse(rotatedRenderer.AnyErrors, string.Join(',', rotatedRenderer.Errors));
            for (int y = 0; y < 20; y++)
            {
                for (int x = 0; x < 20; x++)
                {
                    Assert.AreEqual(normal.GetPixelBool(2 + x, 3 + y),
                        rotated.GetPixelBool(2 + 19 - y, 3 + x));
                }
            }
        }

        [TestMethod]
        public void DataMatrixAutomaticallySelectsLargerSymbolWhenNeeded()
        {
            ZPL2Bitmap renderer = new();

            var shortData = renderer.Render("^XA^BXN,1,200^FDA^FS^XZ", 20, 20);
            var longerData = renderer.Render("^XA^BXN,1,200^FDABCDE^FS^XZ", 20, 20);

            Assert.IsFalse(renderer.AnyErrors, string.Join(',', renderer.Errors));
            Assert.IsTrue(shortData.GetPixelBool(0, 9));
            Assert.IsFalse(shortData.GetPixelBool(0, 10));
            Assert.IsTrue(longerData.GetPixelBool(0, 11));
        }

        [TestMethod]
        public void DataMatrixSupportsRectangularAndInterleavedSymbols()
        {
            ZPL2Bitmap renderer = new();

            var rectangular = renderer.Render("^XA^BXN,1,200,18,8^FDA^FS^XZ", 20, 10);
            Assert.IsFalse(renderer.AnyErrors, string.Join(',', renderer.Errors));
            Assert.IsTrue(rectangular.GetPixelBool(17, 7));
            Assert.IsFalse(rectangular.GetPixelBool(0, 8));

            var interleaved = renderer.Render($"^XA^BXN,1,200^FD{new string('A', 205)}^FS^XZ", 65, 65);
            Assert.IsFalse(renderer.AnyErrors, string.Join(',', renderer.Errors));
            Assert.IsTrue(interleaved.GetPixelBool(0, 63));
            Assert.IsFalse(interleaved.GetPixelBool(0, 64));
        }

        [TestMethod]
        public void DataMatrixReportsUnsupportedQualityAndUnencodableData()
        {
            ZPL2Bitmap renderer = new();

            renderer.Render("^XA^BXN,1,140^FDA^FS^XZ", 20, 20);
            Assert.IsTrue(renderer.AnyErrors);
            CollectionAssert.Contains(renderer.Errors.ToArray(), "Invalid ^BX command: ^BXN,1,140");

            renderer.Render("^XA^BXN,1,200,10,10^FDABCDE^FS^XZ", 20, 20);
            Assert.IsTrue(renderer.AnyErrors);
            CollectionAssert.Contains(renderer.Errors.ToArray(),
                "Invalid ^FD barcode data: Data does not fit the requested Data Matrix symbol size.");

            renderer.Render("^XA^BXN,1,200^FD\u0100^FS^XZ", 20, 20);
            Assert.IsTrue(renderer.AnyErrors);
            CollectionAssert.Contains(renderer.Errors.ToArray(),
                "Invalid ^FD barcode data: Data Matrix supports only Latin-1 characters.");
        }
    }
}
