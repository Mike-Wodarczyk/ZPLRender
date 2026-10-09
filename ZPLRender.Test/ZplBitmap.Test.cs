using System.Drawing;

namespace ZPLRender.Test
{
    [TestClass]
    public sealed class ZplCommandsTest
    {
        [TestMethod]
        public void SimpleRectangle()
        {
            ZPL2Bitmap zpl2Bitmap = new ZPL2Bitmap();

            string zpl = @"^XA
            ^FO50,50
            ^GB100,100,10
            ^FS
            ^XZ";

            using Bitmap bitmap = zpl2Bitmap.Render(zpl);
            //bitmap.Save("SimpleRectangle.png", System.Drawing.Imaging.ImageFormat.Png);

            Bitmap example = new(200, 200);

            for(int x = 50; x < 150; x++)
            {
                for (int y = 50; y < 60; y++)
                {
                        example.SetPixel(x, y, Color.Black);
                }
            }

            for (int y = 50; y < 150; y++)
            {
                for (int x = 50; x < 60; x++)
                {
                    example.SetPixel(x, y, Color.Black);
                }
            }

            for (int x = 50; x < 60; x++)
            {
                for (int y = 150; y < 160; y++)
                {
                    example.SetPixel(x, y, Color.Black);
                }
            }

            for (int y = 50; y < 60; y++)
            {
                for (int x = 150; x < 160; x++)
                {
                    example.SetPixel(x, y, Color.Black);
                }
            }

            // compare 2 bitmaps
            for (int x = 0; x < bitmap.Width; x++)
                for (int y = 0; y < bitmap.Height; y++)
                    if (bitmap.GetPixel(x,y) != example.GetPixel(x, y))
                        Assert.Fail($"Bitmaps are not equal at pixel ({x},{y})");
        }
    }
}
