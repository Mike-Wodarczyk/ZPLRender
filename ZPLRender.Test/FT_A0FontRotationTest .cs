using MonochromeBitmap;
using System.Reflection;

namespace ZPLRender.Test
{
    [TestClass]
    public class FT_A0FontRotationTest
    {
        private const int Size = 500;

        [TestMethod]
        public void FontRotation_Normal() => RenderRotation('N');

        [TestMethod]
        public void FontRotation_Rotated90() => RenderRotation('R');

        [TestMethod]
        public void FontRotation_Inverted180() => RenderRotation('I');

        [TestMethod]
        public void FontRotation_Bottom270() => RenderRotation('B');

        private static void RenderRotation(char orientation)
        {

            // The + is 21 dots wide/tall and centered on 200,200.
            string zpl = $@"^XA
^FO190,200^GB21,1,1^FS
^FO200,190^GB1,21,1^FS
^FT200,200^A0{orientation},30^FDABC^FS
^XZ";

            ZPL2Bitmap zpl2Bitmap = new();
            MonoBitmap bitmap = zpl2Bitmap.Render(zpl, Size, Size);

            if (!string.IsNullOrEmpty(TestSettings.ImageOutputPath))
                bitmap.SavePng(Path.Combine(TestSettings.ImageOutputPath, $"FT_A0FontRotation_{orientation}.png"));

            if (zpl2Bitmap.AnyErrors)
                Assert.Fail(string.Join(',', zpl2Bitmap.Errors));

            Assert.IsTrue(bitmap.GetPixelBool(200, 200), "Origin marker + should be drawn at 200,200.");
        }
    }
}
