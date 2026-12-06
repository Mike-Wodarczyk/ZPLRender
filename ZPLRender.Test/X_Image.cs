using MonochromeBitmap;
using System;
using System.Collections.Generic;
using System.Text;

namespace ZPLRender.Test
{
    [TestClass]
    public class X_Image
    {

        [TestMethod]
        public void Draw_X()
        {
            MonoBitmap bmp = new MonoBitmap(100, 100);
            for(int i = 0; i < 100; i++)
            {
                bmp.SetPixel(i, i);
                bmp.SetPixel(99 - i, i);
            }
            bmp.Save("X.bmp");
            bmp.SavePng(@"C:\temp\X.png");
        }


        [TestMethod]
        public void ZebraDraw_X()
        {
            MonoBitmap bmp = new MonoBitmap(100, 100);
            for (int i = 0; i < 100; i++)
            {
                bmp.SetPixel(i, i);
                bmp.SetPixel(99 - i, i);
            }
            string cmd = ZebraConverter.ToZplInlineGraphic(bmp);

            string zpl = $"^XA^FO5,5{cmd}^XZ";

            ZPL2Bitmap zpl2Bitmap = new();
            MonoBitmap bitmap = zpl2Bitmap.Render(zpl, 110, 110);

            bitmap.SavePng(@"C:\temp\ZebraX.png");  

        }




    }
}
