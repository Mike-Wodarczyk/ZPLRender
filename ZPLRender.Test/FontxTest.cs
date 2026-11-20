using MonochromeBitmap;
using System.Reflection;

namespace ZPLRender.Test
{
    [TestClass]
    public class FontxTest
    {
        private const int Size = 1200;

        [DataRow("0")]
        [DataRow("B")]
        [DataRow("D")]
        [DataRow("E")]
        [DataRow("F")]
        [DataRow("G")]
        [DataRow("H")]
        [DataRow("P")]
        [DataRow("Q")]
        [DataRow("R")]
        [DataRow("S")]
        [DataRow("T")]
        [DataRow("U")]
        [DataRow("V")]
        [TestMethod]
        public void RenderFont(string fontChar)
        {
           
            // The + is 21 dots wide/tall and centered on 200,200.
            string zpl = $@"
^XA

^FO10,10
^A{fontChar},48
^FB800,5,10
^FDA B C D E F G H I J K L M N O P Q R S T U V W X Y Z^FS

^FO10,300
^A{fontChar},48
^FB800,5,10
^FDa b c d e f g h i j k l m n o p q r s t u v w x y z^FS

^FO10,600
^A{fontChar},48
^FB800,5,10
^FD0 1 2 3 4 5 6 7 8 9 ! @ # $ % & * ( ) {{ }} [ ] : "" ; ' < > , . ? / | - + _ = ^FS

^FO10,1000
^A{fontChar},48
^FB800,5,10
^FH
^FD_5E^FS

^XZ";

            ZPL2Bitmap zpl2Bitmap = new();
            MonoBitmap bitmap = zpl2Bitmap.Render(zpl, Size, Size);

            if (!string.IsNullOrEmpty(TestSettings.ImageOutputPath))
                bitmap.SavePng(Path.Combine(TestSettings.ImageOutputPath, $"Font_{fontChar}.png"));

            if (zpl2Bitmap.AnyErrors)
                Assert.Fail(string.Join(',', zpl2Bitmap.Errors));

        }
    }
}
