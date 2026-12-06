using MonochromeBitmap;

namespace ZPLRender.Test
{
    [TestClass]
    public sealed class UpcABarcodeTests
    {
        [TestMethod]
        public void UpcARendersGuardAndDigitPatternsWithComputedCheckDigit()
        {
            ZPL2Bitmap renderer = new();

            var bitmap = renderer.Render("^XA^FO3,4^BUN,80,N,N,Y^FD03600029145^FS^XZ", 812, 1218);

            MonoBitmap reference = MonoBitmap.ReadBmpFromFile(@"CompareImages\UpcARendersGuardAndDigitPatternsWithComputedCheckDigit.bmp");
            TestHelpers.AssertSame(bitmap, reference, "UpcARendersGuardAndDigitPatternsWithComputedCheckDigit");
        }

        [TestMethod]
        public void UpcARejectsInvalidCheckDigitAndRendersZebraDigitsWhenRequested()
        {
            ZPL2Bitmap invalidRenderer = new();
            invalidRenderer.Render("^XA^BUN,60,N,N,Y^FD036000291451^FS^XZ", 210, 130);
            Assert.IsTrue(invalidRenderer.AnyErrors);

            ZPL2Bitmap renderer = new();
            var bitmap = renderer.Render("^XA^FO3,4^BUN,60,Y,N,Y^FD03600029145^FS^XZ", 250, 160);
            ZPL2Bitmap withoutCheckDigitRenderer = new();
            var withoutCheckDigit = withoutCheckDigitRenderer.Render(
                "^XA^FO3,4^BUN,6,Y,N,N^FD03600029145^FS^XZ", 250, 60);


            if (!string.IsNullOrEmpty(TestSettings.ImageOutputPath))
                bitmap.SavePng(Path.Combine(TestSettings.ImageOutputPath, @"UpcARejectsInvalidCheckDigitAndRendersZebraDigitsWhenRequested.png"));


            Assert.IsFalse(renderer.AnyErrors, string.Join(',', renderer.Errors));
            Assert.IsFalse(withoutCheckDigitRenderer.AnyErrors, string.Join(',', withoutCheckDigitRenderer.Errors));
            Assert.IsGreaterThan(withoutCheckDigit.CountSetBits(), bitmap.CountSetBits());
            Assert.Contains(y => Enumerable.Range(0, bitmap.Width).Any(x => bitmap.GetPixelBool(x, y)), Enumerable.Range(22, 31));
        }



        [TestMethod]
        public void UpcARotateBRendersZebraDigitsWhenRequested()
        {

            ZPL2Bitmap renderer = new();
            var bitmap = renderer.Render("^XA^FO150,250^BUB,60,Y,N,Y^FD03600029145^FO150,250^GB60,250,2^FS^XZ", 500, 500);

            if (!string.IsNullOrEmpty(TestSettings.ImageOutputPath))
                bitmap.SavePng(Path.Combine(TestSettings.ImageOutputPath, @"UpcARotateBRendersZebraDigitsWhenRequested.png"));


        }
    }
}
