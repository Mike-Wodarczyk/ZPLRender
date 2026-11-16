using MonochromeBitmap;
using System.Reflection;

namespace ZPLRender.Test
{
    [TestClass]
    public class FontRotationFieldBlockTest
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
            string con000Location = Assembly.GetExecutingAssembly().GetManifestResourceNames().FirstOrDefault(rn => rn.Contains("CON000.FNT", StringComparison.CurrentCultureIgnoreCase))
                ?? throw new InvalidDataException("Embedded resource CON000.FNT not found");
            using Stream strCon000 = Assembly.GetExecutingAssembly().GetManifestResourceStream(con000Location)
                ?? throw new InvalidDataException($"Embedded resource {con000Location} could not be opened");
            string con000cmd = FontFileToZebraCommand.LoadFontFileCommand("CON000.FNT", strCon000);

            // The + is 21 dots wide/tall and centered on 200,200.
            string zpl = $@"^XA
{con000cmd}
^FO190,200^GB21,1,1^FS
^FO200,190^GB1,21,1^FS
^FO200,200
^FB100,1,0,L,0
^A@{orientation},30,0,CON000.FNT^FDABC^FS
^XZ";

            ZPL2Bitmap zpl2Bitmap = new();
            MonoBitmap bitmap = zpl2Bitmap.Render(zpl, Size, Size);

            if (!string.IsNullOrEmpty(TestSettings.ImageOutputPath))
                bitmap.SavePng(Path.Combine(TestSettings.ImageOutputPath, $"FontRotationFieldBlock_{orientation}.png"));

            if (zpl2Bitmap.AnyErrors)
                Assert.Fail(string.Join(',', zpl2Bitmap.Errors));

            Assert.IsTrue(bitmap.GetPixelBool(200, 200), "Origin marker + should be drawn at 200,200.");
        }
    }
}
