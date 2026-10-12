using MonochromeBitmap;
using System.Reflection;

namespace ZPLRender.Test
{
    [TestClass]
    [OSCondition(OperatingSystems.Windows)]
    public sealed class ZplCommandsTest
    {
        [TestMethod]
        public void SimpleRectangle()
        {
            ZPL2Bitmap zpl2Bitmap = new();

            string zpl = @"^XA
            ^FO50,50
            ^GB100,100,10
            ^FS
            ^XZ";

            MonoBitmap bitmap = zpl2Bitmap.Render(zpl, 500, 500);
            //bitmap.Save("SimpleRectangle.png", System.Drawing.Imaging.ImageFormat.Png);

            Assert.IsFalse(zpl2Bitmap.AnyErrors, string.Join(',', zpl2Bitmap.Errors));

            MonoBitmap example = new(500, 500);

            for (int x = 50; x < 150; x++)
            {
                for (int y = 50; y < 60; y++)
                {
                    example.SetPixel(x, y);
                }
            }

            for (int y = 50; y < 150; y++)
            {
                for (int x = 50; x < 60; x++)
                {
                    example.SetPixel(x, y);
                }
            }

            for (int x = 140; x < 150; x++)
            {
                for (int y = 50; y < 150; y++)
                {
                    example.SetPixel(x, y);
                }
            }

            for (int y = 140; y < 150; y++)
            {
                for (int x = 50; x < 150; x++)
                {
                    example.SetPixel(x, y);
                }
            }

            CompareBitmaps("SimpleRectangle",bitmap, example);


        }

        private static void CompareBitmaps(string testName, MonoBitmap bitmap, MonoBitmap example)
        {
            bitmap.Save(@$"c:\temp\{testName}_bitmap.bmp");
            bitmap.SavePng(@$"c:\temp\{testName}_bitmap.png");

            // compare 2 bitmaps
            if (bitmap.Width != example.Width || bitmap.Height != example.Height)
                Assert.Fail($"{testName} Bitmaps are not equal in size. Expected: {example.Width}x{example.Height}, Actual: {bitmap.Width}x{bitmap.Height}");

            MonoBitmap bitmapClone = bitmap.Clone();
            bitmapClone.Xor(example);

            if (bitmapClone.CountSetBits() != 0)
            {
                bitmapClone.Save(@$"c:\temp\{testName}_xor.bmp");

                MonoBitmap bme = bitmap.Clone();
                bme.Subtract(example);
                bme.Save(@$"c:\temp\{testName}_bitmap-example.bmp");

                MonoBitmap emb = example.Clone();
                emb.Subtract(bitmap);
                emb.Save(@$"c:\temp\{testName}_example-bitmap.bmp");

                Assert.Fail($"{testName} Bitmaps are not equal");
            }
        }

        [TestMethod]
        public void SimpleImage()
        {
            ZPL2Bitmap zpl2Bitmap = new();

                  
            Stream? s = Assembly.GetExecutingAssembly().GetManifestResourceStream("ZPLRender.Test.smiley.bmp");
            if ( s == null) Assert.Fail("Embedded resource 'smiley.bmp' not found. Ensure it is added to the project as an embedded resource.");

            MonoBitmap smiley = MonoBitmap.ReadBmpFromStream(s);
            smiley.Invert();
            smiley.Save(@"c:\temp\smiley.bmp"); 
            string zplGraphic = ZebraConverter.ToZplInlineGraphic(smiley);
            
            string zpl = @$"^XA
            ^FO50,50
            {zplGraphic}
            ^FS
            ^XZ";

            MonoBitmap bitmap = zpl2Bitmap.Render(zpl,500,500);

            Assert.IsFalse(zpl2Bitmap.AnyErrors, string.Join(',', zpl2Bitmap.Errors));

            MonoBitmap example = new(500, 500);
            example.Add(smiley, 50, 50);

            CompareBitmaps("SimpleImage", bitmap, example);

        }


        [TestMethod]
        public void Simple0Text()
        {
            ZPL2Bitmap zpl2Bitmap = new();
          
            string zpl = @$"^XA
            ^FO5,10
            ^A0N,9,5
            ^FDABBAC^FS
            ^FO5,50
            ^A0N,18,10
            ^FDABBAC^FS
            ^XZ";

            MonoBitmap bitmap = zpl2Bitmap.Render(zpl, 100, 80);

            Assert.IsFalse(zpl2Bitmap.AnyErrors, string.Join(',', zpl2Bitmap.Errors));

            MonoBitmap example = MonoBitmap.ReadBmpFromStream(
                Assembly.GetExecutingAssembly().GetManifestResourceStream("ZPLRender.Test.Simple0Text_bitmap.bmp")!);

            CompareBitmaps("Simple0Text", bitmap, example);

        }
    }
}
