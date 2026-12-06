using Microsoft.VisualStudio.TestPlatform.Utilities;
using System.Reflection;

namespace MonochromeBitmap.Test
{
    [TestClass]
    public sealed class ImageRotationTests
    {
        [TestMethod]
        public void LoadImageAndSaveToFile()
        {
            Stream? s = Assembly.GetExecutingAssembly().GetManifestResourceStream("MonochromeBitmap.Test.smiley.bmp");
            if (s == null) Assert.Fail("Embedded resource 'smiley.bmp' not found. Ensure it is added to the project as an embedded resource.");

            MonoBitmap smiley = MonoBitmap.ReadBmpFromStream(s);
            smiley.SavePng( TestSettings.ImageOutputPath +  @"\smiley_normal.png");
        }

        [TestMethod]
        public void LoadImageRotate90AndSaveToFile()
        {
            Stream? s = Assembly.GetExecutingAssembly().GetManifestResourceStream("MonochromeBitmap.Test.smiley.bmp");
            if (s == null) Assert.Fail("Embedded resource 'smiley.bmp' not found. Ensure it is added to the project as an embedded resource.");

            MonoBitmap smiley = MonoBitmap.ReadBmpFromStream(s);
            smiley = smiley.Rotate(90);
            smiley.SavePng(TestSettings.ImageOutputPath + @"\smiley_90.png");
        }


        [TestMethod]
        public void LoadImageRotate180AndSaveToFile()
        {
            Stream? s = Assembly.GetExecutingAssembly().GetManifestResourceStream("MonochromeBitmap.Test.smiley.bmp");
            if (s == null) Assert.Fail("Embedded resource 'smiley.bmp' not found. Ensure it is added to the project as an embedded resource.");

            MonoBitmap smiley = MonoBitmap.ReadBmpFromStream(s);
            smiley = smiley.Rotate(180);
            smiley.SavePng(TestSettings.ImageOutputPath + @"\smiley_180.png");
        }


        [TestMethod]
        public void LoadImageRotate270AndSaveToFile()
        {
            Stream? s = Assembly.GetExecutingAssembly().GetManifestResourceStream("MonochromeBitmap.Test.smiley.bmp");
            if (s == null) Assert.Fail("Embedded resource 'smiley.bmp' not found. Ensure it is added to the project as an embedded resource.");

            MonoBitmap smiley = MonoBitmap.ReadBmpFromStream(s);
            smiley = smiley.Rotate(270);
            smiley.SavePng(TestSettings.ImageOutputPath + @"\smiley_270.png");
        }
    }
}
