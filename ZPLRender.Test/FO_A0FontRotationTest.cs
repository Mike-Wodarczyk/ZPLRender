using MonochromeBitmap;
using System.Reflection;

namespace ZPLRender.Test
{
    [TestClass]
    public class FO_A0FontRotationTest
    {
        private const int Size = 500;

        [TestMethod]
        [DataRow('N')]
        [DataRow('R')]
        [DataRow('I')]
        [DataRow('B')]
        public void RenderRotation(char orientation)
        {
      
            // The + is 21 dots wide/tall and centered on 200,200.
            string zpl = $@"^XA
^FO200,200^A0{orientation},30^FDABC^FS
^FO190,200^GB21,1,1^FS
^FO200,190^GB1,21,1^FS
^XZ";

            ZPL2Bitmap zpl2Bitmap = new();
            MonoBitmap bitmap = zpl2Bitmap.Render(zpl, Size, Size);

            if (!string.IsNullOrEmpty(TestSettings.ImageOutputPath))
                bitmap.SavePng(Path.Combine(TestSettings.ImageOutputPath, $"FO_A0FontRotation_{orientation}.png"));

            if (zpl2Bitmap.AnyErrors)
                Assert.Fail(string.Join(',', zpl2Bitmap.Errors));

            Assert.IsTrue(bitmap.GetPixelBool(200, 200), "Origin marker + should be drawn at 200,200.");
        }
    }
}
