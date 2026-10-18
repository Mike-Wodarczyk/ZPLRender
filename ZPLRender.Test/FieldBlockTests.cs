using MonochromeBitmap;

namespace ZPLRender.Test
{
    [TestClass]
    public sealed class FieldBlockTests
    {
        private static MonoBitmap Render(string zpl) => new ZPL2Bitmap().Render(zpl, 120, 80);

        private static void AssertSame(MonoBitmap a, MonoBitmap b)
        {
            for (int y = 0; y < a.Height; y++)
                for (int x = 0; x < a.Width; x++)
                    Assert.AreEqual(a[x, y], b[x, y], $"Pixel {x},{y}");
        }

        [TestMethod]
        public void FieldBlockWrapsTextAtWordBoundaries()
        {
            // width 60 with 7 dot steps => 8 chars per line; line height 10 + 2 spacing
            var block = Render("^XA^FO5,5^A0N,10,6^FB60,3,2,L^FDAB CD EFGH IJ^FS^XZ");
            var manual = Render("^XA^FO5,5^A0N,10,6^FDAB CD^FS^FO5,17^A0N,10,6^FDEFGH IJ^FS^XZ");
            AssertSame(manual, block);
        }

        [TestMethod]
        public void FieldBlockExplicitLineBreakAndMaxLines()
        {
            var block = Render("^XA^FO5,5^A0N,10,6^FB100,2,0^FDAB\\&CD\\&EF^FS^XZ");
            var manual = Render("^XA^FO5,5^A0N,10,6^FDAB^FS^FO5,15^A0N,10,6^FDCD^FS^XZ");
            AssertSame(manual, block);
        }

        [TestMethod]
        public void FieldBlockRightJustifies()
        {
            var block = Render("^XA^FO5,5^A0N,10,6^FB70,1,0,R^FDAB^FS^XZ");
            var manual = Render("^XA^FO61,5^A0N,10,6^FDAB^FS^XZ");
            AssertSame(manual, block);
        }

        [TestMethod]
        public void InvalidFieldBlockIsReported()
        {
            ZPL2Bitmap renderer = new();
            renderer.Render("^XA^FB10,0^XZ", 10, 10);
            Assert.IsTrue(renderer.AnyErrors);
        }
    }
}
