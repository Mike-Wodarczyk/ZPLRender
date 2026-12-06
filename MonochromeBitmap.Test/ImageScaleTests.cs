using Microsoft.Testing.Platform.TestHost;
using System.Reflection;

namespace MonochromeBitmap.Test
{
    [TestClass]
    public sealed class ImageScaleTests
    {
        [TestMethod]
        public void LoadImageScale2xToFile()
        {
            Stream? s = Assembly.GetExecutingAssembly().GetManifestResourceStream("MonochromeBitmap.Test.smiley.bmp");
            if (s == null) Assert.Fail("Embedded resource 'smiley.bmp' not found. Ensure it is added to the project as an embedded resource.");

            MonoBitmap smiley = MonoBitmap.ReadBmpFromStream(s);
            smiley = smiley.Scale(smiley.Width*2, smiley.Height * 2);
            smiley.SavePng(TestSettings.ImageOutputPath + @"\smiley_2x.png");
        }

        [TestMethod]
        public void LoadImageScaleXOnlyAndSaveToFile()
        {
            Stream? s = Assembly.GetExecutingAssembly().GetManifestResourceStream("MonochromeBitmap.Test.smiley.bmp");
            if (s == null) Assert.Fail("Embedded resource 'smiley.bmp' not found. Ensure it is added to the project as an embedded resource.");

            MonoBitmap smiley = MonoBitmap.ReadBmpFromStream(s);
            smiley = smiley.Scale(smiley.Width * 2, smiley.Height);
            smiley.SavePng(TestSettings.ImageOutputPath + @"\smiley_ScaleX.png");
        }


        [TestMethod]
        public void LoadImageScaleYOnlyAndSaveToFile()
        {
            Stream? s = Assembly.GetExecutingAssembly().GetManifestResourceStream("MonochromeBitmap.Test.smiley.bmp");
            if (s == null) Assert.Fail("Embedded resource 'smiley.bmp' not found. Ensure it is added to the project as an embedded resource.");

            MonoBitmap smiley = MonoBitmap.ReadBmpFromStream(s);
            smiley = smiley.Scale(smiley.Width, smiley.Height * 2);
            smiley.SavePng(TestSettings.ImageOutputPath + @"\smiley_ScaleY.png");
        }


    }
}
